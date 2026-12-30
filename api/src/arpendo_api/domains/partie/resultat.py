"""Le résultat d'une partie finie : le nommer à chacun de ses joueurs jusqu'à ce qu'il l'ait vu, sur
quelque téléphone que ce soit, le lire, le marquer vu (#192, décisions 7 et 8).

L'instant est toujours un paramètre, et aucune fonction ne commet, comme dans ``participation.py``.
"""

import uuid
from datetime import datetime
from typing import NamedTuple

from sqlalchemy import func, select, update
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.domains.partie.models import ACTIVE, Game, GameResult, PlayerGame
from arpendo_api.domains.partie.participation import own_participation


class ResultLine(NamedTuple):
    """Une ligne de l'instantané de fin ; ``pseudo`` vaut ``None`` si le compte est supprimé. À
    égalité de tuiles, le même ``rank``, et le suivant saute."""

    player_game_id: uuid.UUID
    pseudo: str | None
    color_id: int
    pattern_id: str
    tiles: int
    score: int
    rank: int
    mine: bool


async def unseen_result(
    session: AsyncSession, account_id: uuid.UUID, now: datetime
) -> uuid.UUID | None:
    """La partie du joueur dont il lui reste le résultat à voir, la dernière finie s'il y en a
    plusieurs ; dès son terme, avant même sa clôture."""
    return await session.scalar(
        select(Game.id)
        .join(PlayerGame, PlayerGame.game_id == Game.id)
        .where(
            PlayerGame.account_id == account_id,
            PlayerGame.status == ACTIVE,
            PlayerGame.result_seen_at.is_(None),
            Game.ends_at <= now,
        )
        .order_by(Game.ends_at.desc())
        .limit(1)
    )


async def _closed_participation(
    session: AsyncSession, account_id: uuid.UUID, game_id: uuid.UUID
) -> uuid.UUID:
    """La participation de ce joueur, présent à la fin de cette partie, une fois celle-ci close :
    son terme atteint ne suffit pas, l'instantané de fin naît à la clôture.

    Raises:
        ParticipationRefused: ``non_participant``, puis ``partie_en_cours``.
    """
    own = await own_participation(
        session, account_id, game_id, Game.status != ACTIVE, "partie_en_cours"
    )
    return own.id


async def read_result(
    session: AsyncSession, account_id: uuid.UUID, game_id: uuid.UUID
) -> list[ResultLine]:
    """Les lignes de l'instantané de fin, dans l'ordre du classement, stable à égalité.

    Raises:
        ParticipationRefused: ``non_participant``, puis ``partie_en_cours``.
    """
    own_id = await _closed_participation(session, account_id, game_id)
    found = await session.execute(
        select(
            GameResult.player_game_id,
            GameResult.pseudo,
            GameResult.color_id,
            GameResult.pattern_id,
            GameResult.tiles,
            GameResult.score,
            func.rank().over(order_by=GameResult.tiles.desc()),
            GameResult.player_game_id == own_id,
        )
        .join(PlayerGame, PlayerGame.id == GameResult.player_game_id)
        .where(PlayerGame.game_id == game_id)
        .order_by(GameResult.tiles.desc(), GameResult.player_game_id)
    )
    return [ResultLine._make(line) for line in found]


async def mark_result_seen(
    session: AsyncSession, account_id: uuid.UUID, game_id: uuid.UUID, now: datetime
) -> None:
    """Date la première lecture du résultat par ce joueur ; les suivantes ne changent rien.

    Raises:
        ParticipationRefused: ``non_participant``, puis ``partie_en_cours``.
    """
    own_id = await _closed_participation(session, account_id, game_id)
    await session.execute(
        update(PlayerGame)
        .where(PlayerGame.id == own_id, PlayerGame.result_seen_at.is_(None))
        .values(result_seen_at=now)
    )
