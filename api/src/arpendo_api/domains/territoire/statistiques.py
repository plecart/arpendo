"""Les statistiques d'une partie qui se clôt, tirées du journal des captures (cadrage §12.3 ; #192,
décision 10). L'appelant tient la partie sous verrou, et commet.
"""

import uuid
from datetime import datetime

from sqlalchemy import SQLColumnExpression, extract, func, insert, select, true
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.domains.partie.models import (
    ACTIVE,
    Game,
    GameStatistics,
    PlayerGame,
    PlayerStatistics,
)
from arpendo_api.domains.territoire.models import CaptureEvent

_COUNTS = (
    func.count().label("captures"),
    func.count(CaptureEvent.victim_player_game_id).label("steals"),
    func.count(CaptureEvent.cell.distinct()).label("distinct_tiles"),
)
"""Ce que l'on compte des captures d'une partie comme de celles d'un joueur. Un vol est une capture
qui a une victime."""


async def record_game_statistics(
    session: AsyncSession, game_id: uuid.UUID, ended_at: SQLColumnExpression[datetime | None]
) -> None:
    """La ligne anonyme de la partie, quelle que soit sa fin.

    Args:
        ended_at: l'instant de fin, en expression SQL qui peut lire ``game`` ; jamais ``NULL``,
            que la colonne de la durée refuse.
    """
    players = (
        select(
            func.count().label("players"),
            func.count().filter(PlayerGame.status == ACTIVE).label("players_at_end"),
        )
        .where(PlayerGame.game_id == game_id)
        .subquery()
    )
    captures = select(*_COUNTS).where(CaptureEvent.game_id == game_id).subquery()
    await session.execute(
        insert(GameStatistics).from_select(
            [
                "game_id",
                "duration_seconds",
                "players",
                "players_at_end",
                "captures",
                "steals",
                "distinct_tiles",
            ],
            select(
                Game.id, func.floor(extract("epoch", ended_at - Game.created_at)), players, captures
            )
            .select_from(Game)
            .join(players, true())
            .join(captures, true())
            .where(Game.id == game_id),
        )
    )


async def record_player_statistics(session: AsyncSession, game_id: uuid.UUID) -> None:
    """Une ligne par joueur présent, sauf si son compte est déjà supprimé : rien ne l'effacerait
    plus."""
    taken = (
        select(CaptureEvent.player_game_id, *_COUNTS)
        .where(CaptureEvent.game_id == game_id)
        .group_by(CaptureEvent.player_game_id)
        .subquery()
    )
    suffered = (
        select(CaptureEvent.victim_player_game_id, func.count().label("steals"))
        .where(CaptureEvent.game_id == game_id)
        .group_by(CaptureEvent.victim_player_game_id)
        .subquery()
    )
    await session.execute(
        insert(PlayerStatistics).from_select(
            ["player_game_id", "captures", "steals", "distinct_tiles", "steals_suffered"],
            select(
                PlayerGame.id,
                func.coalesce(taken.c.captures, 0),
                func.coalesce(taken.c.steals, 0),
                func.coalesce(taken.c.distinct_tiles, 0),
                func.coalesce(suffered.c.steals, 0),
            )
            .outerjoin(taken, taken.c.player_game_id == PlayerGame.id)
            .outerjoin(suffered, suffered.c.victim_player_game_id == PlayerGame.id)
            .where(
                PlayerGame.game_id == game_id,
                PlayerGame.status == ACTIVE,
                PlayerGame.account_id.is_not(None),
            ),
        )
    )
