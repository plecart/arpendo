"""La lecture de l'avertissement « Joue prudemment » (spec UX §6 ; décision 9 de #190)."""

import uuid
from datetime import datetime

from sqlalchemy import func, update
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.domains.compte.models import Account
from arpendo_api.domains.compte.sessions import SessionRefused


async def mark_safety_warning_read(
    session: AsyncSession, account_id: uuid.UUID, now: datetime
) -> None:
    """Date la lecture à ``now`` si le compte n'en a pas déjà une. L'appelant commet.

    Raises:
        SessionRefused: ``inconnue``, si le compte vient d'être supprimé.
    """
    marked = await session.scalar(
        update(Account)
        .where(Account.id == account_id)
        .values(safety_warning_read_at=func.coalesce(Account.safety_warning_read_at, now))
        .returning(Account.id)
    )
    if marked is None:
        raise SessionRefused("inconnue")
