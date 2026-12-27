"""La suppression du compte (ADR ``backend-10``, décisions 5 à 7) : un service, deux entrées — l'app
et la page web."""

import uuid
from contextlib import suppress
from datetime import datetime

from sqlalchemy import delete, select
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.domains.compte.models import GOOGLE, Account, AuthIdentity
from arpendo_api.domains.partie.participation import ParticipationRefused, active_game, leave_game


async def delete_account(session: AsyncSession, account_id: uuid.UUID, now: datetime) -> None:
    """Le service ``supprimer_compte`` de l'ADR ``backend-10``, décision 5 : une transaction, celle
    de l'appelant, qui commet.

    1. Le verrou du compte (``FOR UPDATE``).
    2. Le départ définitif de sa partie active à ``now``. Une partie finie à ``now``, ou close
       pendant qu'on attendait son verrou, ne se quitte plus : la participation y reste ``active``.
    3. ``DELETE FROM account`` : ses identités (le ``sub``) et ses sessions partent en cascade ;
       ``pseudo_claim`` reste — une empreinte sans texte ni compte, qui empêche de reprendre le
       pseudo. Ses participations restent, sans compte : leur clé étrangère vide
       ``player_game.account_id``.

    Les lots de positions et les lignes d'instantané n'ont pas encore de table : leurs étapes de la
    décision 5 se placeront entre le départ et le ``DELETE``.
    """
    await session.execute(select(Account.id).where(Account.id == account_id).with_for_update())
    game = await active_game(session, account_id, now)
    if game is not None:
        with suppress(ParticipationRefused):
            await leave_game(session, account_id, game.id, now)
    await session.execute(delete(Account).where(Account.id == account_id))


async def delete_google_account(session: AsyncSession, sub: str, now: datetime) -> bool:
    """La suppression web : le compte de ce ``sub`` Google, par ``delete_account``, quel que soit
    son statut — elle ignore ``banned`` (ADR ``backend-10``, décision 7).

    Returns:
        ``False`` si aucun compte n'est lié à ce ``sub`` ; rien n'est alors supprimé.
    """
    account_id = await session.scalar(
        select(AuthIdentity.account_id).where(
            AuthIdentity.provider == GOOGLE, AuthIdentity.provider_user_id == sub
        )
    )
    if account_id is None:
        return False
    await delete_account(session, account_id, now)
    return True
