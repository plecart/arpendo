"""La suppression du compte (ADR ``backend-10``, décisions 5 à 7) : un service, deux entrées — l'app
et la page web."""

import uuid

from sqlalchemy import delete, select
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.domains.compte.models import GOOGLE, Account, AuthIdentity


async def delete_account(session: AsyncSession, account_id: uuid.UUID) -> None:
    """Le service ``supprimer_compte`` de l'ADR ``backend-10``, décision 5 : une transaction, celle
    de l'appelant, qui commet.

    1. Le verrou du compte (``FOR UPDATE``).
    2. ``DELETE FROM account`` : ses identités (le ``sub``) et ses sessions partent en cascade ;
       ``pseudo_claim`` reste — une empreinte sans texte ni compte, qui empêche de reprendre le
       pseudo.

    La participation du compte reste : sa clé étrangère vide ``player_game.account_id``. Son départ
    définitif est à #193. Les lots de positions et les lignes d'instantané n'ont pas encore de
    table. Chacune de ces étapes de la décision 5 se place entre le verrou et le ``DELETE``.
    """
    await session.execute(select(Account.id).where(Account.id == account_id).with_for_update())
    await session.execute(delete(Account).where(Account.id == account_id))


async def delete_google_account(session: AsyncSession, sub: str) -> bool:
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
    await delete_account(session, account_id)
    return True
