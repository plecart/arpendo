"""L'annonce de la fin d'une partie, une heure puis dix minutes avant son terme (cadrage §11.3 ;
#252, décisions 5 et 6) : une tâche du worker.
"""

import logging
import uuid
from datetime import UTC, datetime, timedelta

from sqlalchemy import ColumnElement, and_, exists, select
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.journal import GameEvent, record_event
from arpendo_api.core.resources import Resources
from arpendo_api.domains.partie.models import ACTIVE, Game
from arpendo_api.domains.partie.participation import HAS_PLAYERS

_journal = logging.getLogger(__name__)

ENDING_INTERVAL = 5.0
"""Secondes entre deux tours."""

ENDING_MINUTES = (60, 10)
"""Les minutes avant le terme où la fin s'annonce."""

MAX_DELAY = timedelta(minutes=1)
"""Le retard au-delà duquel une annonce serait fausse, après un arrêt du worker : elle ne s'écrit
plus."""


def _is_due(minutes: int, now: datetime) -> ColumnElement[bool]:
    """L'annonce de ce seuil est à écrire. Une partie qui dure au plus ce seuil n'en a pas."""
    threshold = timedelta(minutes=minutes)
    announced = exists().where(
        GameEvent.game_id == Game.id,
        GameEvent.type == "game_ending",
        GameEvent.payload["minutes"].as_integer() == minutes,
    )
    return and_(
        Game.status == ACTIVE,
        Game.ends_at.between(now + threshold - MAX_DELAY, now + threshold),
        Game.ends_at - Game.created_at > threshold,
        HAS_PLAYERS,
        ~announced,
    )


async def announce_ending(
    session: AsyncSession, game_id: uuid.UUID, minutes: int, now: datetime
) -> None:
    """Écrit au journal que cette partie finit dans ce nombre de minutes, une fois par seuil ; sans
    effet si l'annonce n'est pas due. **Ne commet pas** : l'appelant commet.

    Tout ce qui décide se lit après le verrou de la partie, par une instruction postérieure, pour la
    raison que donne ``positions.py``. Le verrou seul tient l'unicité, sans contrainte de la base.
    """
    await session.execute(select(Game.id).where(Game.id == game_id).with_for_update())
    due = select(Game.id).where(Game.id == game_id, _is_due(minutes, now))
    if await session.scalar(due) is not None:
        await record_event(session, game_id, "game_ending", {"minutes": minutes})


async def announce_endings(resources: Resources) -> None:
    """Un tour, à l'heure murale : chaque annonce due, une transaction chacune. Celle qui échoue se
    journalise, comme un tour de worker en échec, et se retente aux tours suivants, dans la
    limite de ``MAX_DELAY``."""
    now = datetime.now(UTC)
    async with resources.sessionmaker() as session:
        due = [
            (game_id, minutes)
            for minutes in ENDING_MINUTES
            for game_id in await session.scalars(select(Game.id).where(_is_due(minutes, now)))
        ]
    for game_id, minutes in due:
        try:
            async with resources.sessionmaker.begin() as session:
                # L'heure se relit : un tour lent peut avoir passé la limite depuis sa lecture.
                await announce_ending(session, game_id, minutes, datetime.now(UTC))
        except Exception:
            _journal.exception("l'annonce de la fin de la partie %s a échoué", game_id)
