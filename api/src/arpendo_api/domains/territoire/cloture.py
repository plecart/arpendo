"""La clôture d'une partie à son terme (cadrage §4.5 ; ADR ``backend-03``, « Le rejeu du
classement » ; #192, décisions 1 à 5) : une tâche du worker.

Une partie sans joueur présent n'est pas à elle, même au terme atteint : la neutralisation la clôt
(``neutralisation.py``).
"""

import logging
import uuid
from datetime import UTC, datetime

from sqlalchemy import ColumnElement, and_, func, insert, select, update
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.journal import record_event
from arpendo_api.core.resources import Resources
from arpendo_api.core.sentry import capture_alert
from arpendo_api.domains.compte.models import Account
from arpendo_api.domains.partie.models import ACTIVE, ENDED_BY_TIMER, Game, GameResult, PlayerGame
from arpendo_api.domains.partie.participation import HAS_PLAYERS
from arpendo_api.domains.territoire.models import CaptureEvent, Tile
from arpendo_api.domains.territoire.rules import score
from arpendo_api.domains.territoire.statistiques import (
    record_game_statistics,
    record_player_statistics,
)

_journal = logging.getLogger(__name__)

CLOSE_INTERVAL = 5.0
"""Secondes entre deux tours."""


def _is_due(now: datetime) -> ColumnElement[bool]:
    return and_(Game.status == ACTIVE, Game.ends_at <= now, HAS_PLAYERS)


async def _record_results(session: AsyncSession, game_id: uuid.UUID) -> bool:
    """L'instantané de fin, une ligne par participation présente, aux tuiles du journal : celles
    dont elle a fait la dernière capture.

    Le compte se lit sans verrou : une suppression en cours le tient en attendant la partie, et
    retirera le pseudo après la clôture.

    Returns:
        ``True`` si le décompte de ``tile`` ne donne pas le même nombre à chacune.
    """
    last_captures = (
        select(CaptureEvent.player_game_id)
        .distinct(CaptureEvent.cell)
        .where(CaptureEvent.game_id == game_id)
        .order_by(CaptureEvent.cell, CaptureEvent.seq.desc())
        .subquery()
    )
    replayed = (
        select(last_captures.c.player_game_id, func.count().label("tiles"))
        .group_by(last_captures.c.player_game_id)
        .subquery()
    )
    owned = (
        select(Tile.owner_player_game_id, func.count().label("tiles"))
        .where(Tile.game_id == game_id)
        .group_by(Tile.owner_player_game_id)
        .subquery()
    )
    players = (
        await session.execute(
            select(
                PlayerGame.id,
                Account.pseudo,
                PlayerGame.color_id,
                PlayerGame.pattern_id,
                func.coalesce(replayed.c.tiles, 0).label("tiles"),
                func.coalesce(owned.c.tiles, 0).label("owned"),
            )
            .outerjoin(Account, Account.id == PlayerGame.account_id)
            .outerjoin(replayed, replayed.c.player_game_id == PlayerGame.id)
            .outerjoin(owned, owned.c.owner_player_game_id == PlayerGame.id)
            .where(PlayerGame.game_id == game_id, PlayerGame.status == ACTIVE)
        )
    ).all()
    await session.execute(
        insert(GameResult),
        [
            {
                "player_game_id": player.id,
                "pseudo": player.pseudo,
                "color_id": player.color_id,
                "pattern_id": player.pattern_id,
                "tiles": player.tiles,
                "score": score(player.tiles),
            }
            for player in players
        ],
    )
    return any(player.tiles != player.owned for player in players)


async def close_game(session: AsyncSession, game_id: uuid.UUID, now: datetime) -> bool:
    """Clôt cette partie si son terme est atteint et qu'un joueur y est présent : statut, instantané
    de fin, statistiques, ``game_ended``. Sinon, ou si elle est déjà close, sans effet. **Ne commet
    pas** : l'appelant commet.

    Tout ce qui décide se lit après le verrou de la partie, par des instructions postérieures, pour
    la raison que donne ``positions.py``.

    Returns:
        ``True`` si les tuiles divergent du journal, qui l'emporte : à signaler, mais une fois la
        clôture commise.
    """
    await session.execute(select(Game.id).where(Game.id == game_id).with_for_update())
    closed = await session.scalar(
        update(Game)
        .where(Game.id == game_id, _is_due(now))
        .values(status=ENDED_BY_TIMER)
        .returning(Game.id)
    )
    if closed is None:
        return False
    diverged = await _record_results(session, game_id)
    await record_player_statistics(session, game_id)
    await record_game_statistics(session, game_id, Game.ends_at)
    await record_event(session, game_id, "game_ended", {"status": ENDED_BY_TIMER})
    return diverged


async def close_due_games(resources: Resources) -> None:
    """Un tour, à l'heure murale : chaque partie à clore, une transaction chacune. Celle qui échoue
    se journalise, comme un tour de worker en échec, et sera reprise au tour suivant."""
    now = datetime.now(UTC)
    async with resources.sessionmaker() as session:
        due = (await session.scalars(select(Game.id).where(_is_due(now)))).all()
    for game_id in due:
        try:
            async with resources.sessionmaker.begin() as session:
                diverged = await close_game(session, game_id, now)
        except Exception:
            _journal.exception("la clôture de la partie %s a échoué", game_id)
            continue
        if diverged:
            capture_alert("classement-divergent", f"partie {game_id} : tuiles et journal divergent")
