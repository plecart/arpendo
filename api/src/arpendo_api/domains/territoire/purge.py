"""La purge des lots de positions (cadrage §12.3) : une tâche horaire du worker."""

from datetime import UTC, datetime, timedelta

from sqlalchemy import delete, select, tuple_
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.resources import Resources
from arpendo_api.domains.territoire.models import PositionBatch

RETENTION = timedelta(hours=72)
"""Ce qu'un lot reste en base, depuis son arrivée."""


async def purge_batches(session: AsyncSession, now: datetime) -> None:
    """Supprime les lots reçus depuis plus de ``RETENTION``. **Ne commet pas** : l'appelant commet.

    Un lot verrouillé est passé : la suppression d'un compte est en train de l'effacer, et
    l'attendre pourrait interbloquer les deux.
    """
    key = tuple_(PositionBatch.player_game_id, PositionBatch.id)
    expired = (
        select(PositionBatch.player_game_id, PositionBatch.id)
        .where(PositionBatch.received_at < now - RETENTION)
        .with_for_update(skip_locked=True)
    )
    await session.execute(delete(PositionBatch).where(key.in_(expired)))


async def purge_old_batches(resources: Resources) -> None:
    """Un tour de purge, à l'heure murale."""
    async with resources.sessionmaker() as session:
        await purge_batches(session, datetime.now(UTC))
        await session.commit()
