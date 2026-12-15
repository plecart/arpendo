"""L'ouverture d'une session à la connexion Google (ADR ``backend-10``, décision 1 ; ADR 09)."""

import uuid
from datetime import datetime
from typing import NamedTuple

from sqlalchemy import Select, delete, insert, select, update
from sqlalchemy.dialects.postgresql import insert as pg_insert
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.db.ids import uuid7
from arpendo_api.domains.compte.models import Account, AuthIdentity, AuthSession
from arpendo_api.domains.compte.tokens import new_refresh_token, refresh_digest

GOOGLE = "google"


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

    await session.execute(
        update(AuthSession)
        .where(AuthSession.account_id == account.id, AuthSession.revoked_at.is_(None))
        .values(revoked_at=now, revoked_reason="replaced")
    )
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
