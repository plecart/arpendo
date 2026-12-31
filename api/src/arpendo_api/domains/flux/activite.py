"""Les nouvelles d'une partie, tirées du journal et de lui seul (#252, décisions 2 à 4 et 9). La
règle des entrées ne s'écrit qu'ici, pour la liste comme pour le flux.
"""

import uuid
from datetime import datetime
from typing import NamedTuple

from sqlalchemy import Uuid, case, cast, func, select
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.journal import GameEvent
from arpendo_api.domains.compte.models import Account
from arpendo_api.domains.partie.models import PlayerGame

ENTRY_NAMES = {
    "player_joined": "arrivee",
    "player_left": "depart",
    "game_ending": "fin_imminente",
    "game_ended": "fin",
}
"""Les événements du journal qui donnent une entrée, et le nom qu'elle prend. Les autres n'en
donnent pas : ``tiles_neutralized`` porte des tuiles, donc un lieu."""


class EntryPlayer(NamedTuple):
    """Le joueur d'une entrée, même parti ; ``pseudo`` vaut ``None`` si son compte est supprimé."""

    player_game_id: uuid.UUID
    pseudo: str | None
    color_id: int


class Entry(NamedTuple):
    """Une nouvelle de la partie.

    Attributs :
        type: l'un des noms de ``ENTRY_NAMES``.
        player: ``None`` pour une fin, imminente ou non.
        tiles: les tuiles d'un joueur à son départ, ``None`` ailleurs.
        minutes: ce qu'il reste avant la fin imminente, ``None`` ailleurs.
    """

    seq: int
    type: str
    date: datetime
    player: EntryPlayer | None
    tiles: int | None
    minutes: int | None


async def read_entries(session: AsyncSession, game_id: uuid.UUID, after: int = 0) -> list[Entry]:
    """Les entrées écrites après ce ``seq``, la plus récente d'abord. L'appelant ouvre l'instantané.

    L'ordre est celui de ``seq`` : ``created_at`` est l'heure du début de la transaction.
    """
    # L'arrivée du créateur n'est pas une nouvelle (décision 3). C'est la première de la partie, qui
    # en a toujours une : ``create_game`` l'écrit avec elle.
    creation = (
        select(func.min(GameEvent.seq))
        .where(GameEvent.game_id == game_id, GameEvent.type == "player_joined")
        .scalar_subquery()
    )
    # Un départ antérieur à #252 ne porte pas de nombre.
    tiles = case(
        (GameEvent.type == "player_left", func.coalesce(GameEvent.payload["tiles"].as_integer(), 0))
    )
    found = await session.execute(
        select(
            GameEvent.seq,
            GameEvent.type,
            GameEvent.created_at,
            tiles,
            GameEvent.payload["minutes"].as_integer(),
            PlayerGame.id,
            Account.pseudo,
            PlayerGame.color_id,
        )
        .outerjoin(
            PlayerGame, PlayerGame.id == cast(GameEvent.payload["player_game_id"].as_string(), Uuid)
        )
        .outerjoin(Account, Account.id == PlayerGame.account_id)
        .where(
            GameEvent.game_id == game_id,
            GameEvent.seq > after,
            GameEvent.seq != creation,
            GameEvent.type.in_(ENTRY_NAMES),
        )
        .order_by(GameEvent.seq.desc())
    )
    return [
        Entry(
            seq,
            ENTRY_NAMES[type_],
            date,
            None if player[0] is None else EntryPlayer._make(player),
            tiles_left,
            minutes,
        )
        for seq, type_, date, tiles_left, minutes, *player in found
    ]
