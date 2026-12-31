"""Les sessions d'un compte (ADR ``backend-09`` ; ADR ``backend-10``, décision 1) : les ouvrir à la
connexion Google, les rafraîchir, les reconnaître depuis un jeton d'accès, les fermer.

L'instant est toujours un paramètre, celui de l'horloge de l'application : aucune fonction ne lit
l'heure elle-même. Aucune ne commet : l'appelant commet (``db/session.py``).
"""

import uuid
from datetime import datetime, timedelta
from typing import NamedTuple

from sqlalchemy import ColumnElement, Select, bindparam, delete, insert, select, update
from sqlalchemy.dialects.postgresql import insert as pg_insert
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.db.ids import uuid7
from arpendo_api.domains.compte.models import GOOGLE, Account, AuthIdentity, AuthSession
from arpendo_api.domains.compte.tokens import (
    AccessClaims,
    InvalidAccessToken,
    new_refresh_token,
    refresh_digest,
)


class AccountBanned(Exception):
    """Le compte est ``banned`` : aucune session ne s'ouvre (cadrage §12.6)."""


class OpenedSession(NamedTuple):
    """Une session neuve, et le seul exemplaire de son jeton de rafraîchissement.

    Attributs :
        account_id: le compte, créé ou retrouvé.
        pseudo: son pseudo, ``None`` tant qu'il n'est pas choisi.
        session_id: la session — la revendication ``sid`` du jeton d'accès.
        refresh_token: le jeton, que la base ne connaît que par son empreinte.
    """

    account_id: uuid.UUID
    pseudo: str | None
    session_id: uuid.UUID
    refresh_token: str


def _locked_account(sub: str) -> Select[tuple[Account]]:
    """Le compte de ce ``sub`` Google, verrouillé ``FOR UPDATE`` : deux connexions se suivent."""
    return (
        select(Account)
        .join(AuthIdentity, AuthIdentity.account_id == Account.id)
        .where(AuthIdentity.provider == GOOGLE, AuthIdentity.provider_user_id == sub)
        .with_for_update(of=Account)
    )


async def _create_account(session: AsyncSession, sub: str) -> None:
    """Crée le compte de ce ``sub``, sans pseudo, avec son identité — sauf s'il vient de naître.

    Deux premières connexions du même ``sub`` ne voient ni l'une ni l'autre de compte à
    verrouiller. La seconde attend sur la clé de son identité que la première commette, puis
    n'insère rien (``ON CONFLICT DO NOTHING``) : elle retire alors le compte qu'elle venait de
    créer, que rien ne désigne, et retrouvera celui de la première.
    """
    account_id = uuid7()
    await session.execute(insert(Account).values(id=account_id))
    linked = await session.scalar(
        pg_insert(AuthIdentity)
        .values(provider=GOOGLE, provider_user_id=sub, account_id=account_id)
        .on_conflict_do_nothing(index_elements=["provider", "provider_user_id"])
        .returning(AuthIdentity.account_id)
    )
    if linked is None:
        await session.execute(delete(Account).where(Account.id == account_id))


async def open_session(session: AsyncSession, sub: str, now: datetime) -> OpenedSession:
    """Ouvre la session d'un joueur Google : son compte trouvé ou créé, l'ancienne remplacée.

    Une session vivante par compte (ADR ``backend-09``, décision 2) : toute session non révoquée
    passe à ``replaced``, puis la nouvelle s'insère, ouverte et rafraîchie à ``now``. **N'écrit
    rien de définitif** : l'appelant commet (``db/session.py``).

    Args:
        session: la session de base de la requête.
        sub: l'identifiant du joueur chez Google, déjà vérifié.
        now: l'instant de l'horloge de l'application.

    Raises:
        AccountBanned: si le compte est ``banned`` — rien n'est alors révoqué ni créé.
    """
    account = await session.scalar(_locked_account(sub))
    if account is None:
        await _create_account(session, sub)
        account = (await session.scalars(_locked_account(sub))).one()
    if account.status == "banned":
        raise AccountBanned

    await revoke(session, AuthSession.account_id == account.id, now, "replaced")
    refresh_token = new_refresh_token()
    session_id = uuid7()
    await session.execute(
        insert(AuthSession).values(
            id=session_id,
            account_id=account.id,
            refresh_digest=refresh_digest(refresh_token),
            created_at=now,
            last_refreshed_at=now,
        )
    )
    return OpenedSession(account.id, account.pseudo, session_id, refresh_token)


class SessionRefused(Exception):
    """Une session qui ne sert plus, sous la raison de la ligne ``auth.refresh_refuse`` (ADR
    ``backend-09``, décision 6).

    Attributs :
        reason: ``inconnue``, ``revoquee:logout``, ``revoquee:replaced``, ``expiree`` ou
            ``banni``.
        session_id: la session, telle que le journal l'écrit — ``None`` si aucune n'a été lue.
        account_id: son compte, de même.
    """

    def __init__(self, reason: str, auth_session: AuthSession | None = None) -> None:
        super().__init__(reason)
        self.reason = reason
        self.session_id = str(auth_session.id) if auth_session else None
        self.account_id = str(auth_session.account_id) if auth_session else None


# Écrites une fois : l'authentification sert chaque requête, et SQLAlchemy ne refait alors ni leur
# construction ni leur clé de cache.
_WITH_ACCOUNT = select(AuthSession, Account).join(Account, AuthSession.account_id == Account.id)
_BY_ID = _WITH_ACCOUNT.where(AuthSession.id == bindparam("key"))
_BY_DIGEST = _WITH_ACCOUNT.where(AuthSession.refresh_digest == bindparam("key"))


async def _live_session(
    session: AsyncSession,
    which: Select[tuple[AuthSession, Account]],
    key: uuid.UUID | bytes,
    now: datetime,
    idle_seconds: int,
) -> tuple[AuthSession, Account]:
    """La session désignée et son compte, lus en une requête ; refusée si elle ne vit plus.

    Dans l'ordre de l'ADR ``backend-09`` (décision 1) : la session existe, n'est pas révoquée,
    n'est pas inactive depuis **plus de** ``idle_seconds`` — l'échéance elle-même passe.

    Raises:
        SessionRefused: ``inconnue``, ``revoquee:<raison>`` ou ``expiree``.
    """
    found = (await session.execute(which, {"key": key})).one_or_none()
    if found is None:
        raise SessionRefused("inconnue")
    auth_session, account = found
    if auth_session.revoked_reason is not None:
        raise SessionRefused(f"revoquee:{auth_session.revoked_reason}", auth_session)
    if now - auth_session.last_refreshed_at > timedelta(seconds=idle_seconds):
        raise SessionRefused("expiree", auth_session)
    return auth_session, account


def _refuse_banned(auth_session: AuthSession, account: Account) -> None:
    """``banned`` arrête tout dès la requête suivante (ADR ``backend-09``, décision 1)."""
    if account.status == "banned":
        raise SessionRefused("banni", auth_session)


async def refresh_session(
    session: AsyncSession, refresh_token: str, now: datetime, idle_seconds: int
) -> AuthSession:
    """La session de ce jeton de rafraîchissement, rafraîchie à ``now`` : l'échéance glisse.

    L'échéance s'écrit par un ``UPDATE`` qui dit si la session est encore là : supprimée depuis sa
    lecture — son compte supprimé, en cascade —, elle est ``inconnue``, et non une 500 au commit.

    Raises:
        SessionRefused: pour toute raison de la ligne ``auth.refresh_refuse``.
    """
    digest = refresh_digest(refresh_token)
    auth_session, account = await _live_session(session, _BY_DIGEST, digest, now, idle_seconds)
    _refuse_banned(auth_session, account)
    refreshed = await session.scalar(
        update(AuthSession)
        .where(AuthSession.id == auth_session.id)
        .values(last_refreshed_at=now)
        .returning(AuthSession.id)
    )
    if refreshed is None:
        raise SessionRefused("inconnue", auth_session)
    return auth_session


async def authenticate(
    session: AsyncSession, claims: AccessClaims, now: datetime, idle_seconds: int
) -> Account:
    """Le compte d'un jeton d'accès valide, une fois sa session reconnue vivante.

    Raises:
        SessionRefused: comme au rafraîchissement.
        InvalidAccessToken: si le ``sub`` du jeton n'est pas le compte de sa session.
    """
    auth_session, account = await _live_session(
        session, _BY_ID, claims.session_id, now, idle_seconds
    )
    if account.id != claims.account_id:
        raise InvalidAccessToken
    _refuse_banned(auth_session, account)
    return account


async def revoke(
    session: AsyncSession, which: ColumnElement[bool], now: datetime, reason: str
) -> int:
    """Révoque à ``now``, sous ``reason``, les sessions **vivantes** que ``which`` désigne.

    Une session déjà révoquée garde sa raison : une déconnexion ne transforme pas un remplacement.

    Returns:
        Le nombre de sessions révoquées.
    """
    revoked = await session.scalars(
        update(AuthSession)
        .where(which, AuthSession.revoked_at.is_(None))
        .values(revoked_at=now, revoked_reason=reason)
        .returning(AuthSession.id)
    )
    return len(revoked.all())


async def close_session(session: AsyncSession, refresh_token: str, now: datetime) -> None:
    """Ferme la session de ce jeton — ``logout`` —, sans rien dire si elle n'existe pas."""
    await revoke(
        session, AuthSession.refresh_digest == refresh_digest(refresh_token), now, "logout"
    )
