"""Lire l'état d'une partie, et ce qui y a changé depuis un curseur (#227, décisions 3 et 5 à 8).

L'appelant ouvre l'instantané (``db/session.py``, ``open_snapshot``) : toutes les requêtes d'une
lecture doivent voir le même moment. Le curseur est une position du journal de la partie ; le verrou
de celle-ci précédant la séquence, rien ne s'y ajoute avant lui (ADR ``backend-03``, « Décision »,
points 3 et 4).
"""

import uuid
from collections.abc import Collection, Sequence
from datetime import datetime
from typing import NamedTuple

from sqlalchemy import exists, func, or_, select
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.journal import GameEvent
from arpendo_api.domains.compte.models import Account
from arpendo_api.domains.flux.activite import Entry, read_entries
from arpendo_api.domains.partie.models import ACTIVE, Game, PlayerGame
from arpendo_api.domains.territoire.models import CaptureEvent, Tile

MAX_CATCH_UP = 5_000
"""Les changements de tuiles qu'une lecture rattrape ; au-delà, l'état est à relire (décision 6)."""


class LastCapture(NamedTuple):
    cell: int
    captured_at: datetime


class PlayerState(NamedTuple):
    """Un joueur présent. ``last_capture`` est la dernière du journal, même volée depuis ; ``None``
    s'il n'a rien pris."""

    player_game_id: uuid.UUID
    pseudo: str
    color_id: int
    pattern_id: str
    tiles: int
    last_capture: LastCapture | None


class GameState(NamedTuple):
    """Les joueurs présents, par ordre d'arrivée, et les cellules de chacun, sans ordre ; un joueur
    sans tuile n'y a pas de clé."""

    cursor: int
    players: list[PlayerState]
    cells: dict[uuid.UUID, Sequence[int]]


class Changes(NamedTuple):
    """Ce qu'un curseur a manqué, en valeurs de maintenant : l'appliquer deux fois ne change rien.

    Attributs :
        owners: chaque cellule touchée et son propriétaire présent, ou ``None``.
        players: les joueurs présents qui ont pris, perdu une tuile, ou sont arrivés.
        departed: les participations touchées et parties.
        present: toutes les participations présentes.
        entries: les nouvelles, la plus récente d'abord.
        ended: la partie est close. Lu sur son statut et non au journal, pour ne pas dépendre du
            curseur.
    """

    cursor: int
    owners: dict[int, uuid.UUID | None]
    players: list[PlayerState]
    departed: set[uuid.UUID]
    present: set[uuid.UUID]
    entries: list[Entry]
    ended: bool


class UnusableCursor(Exception):
    """Rien ne se rattrape depuis ce curseur : l'état complet est à relire (décision 6)."""


async def _last_seq(session: AsyncSession, game_id: uuid.UUID) -> int:
    """Le dernier ``seq`` du journal de cette partie, qui en a toujours un : son créateur y entre à
    sa création. Un maximum par table, qu'un index donne ; sur leur union, PostgreSQL lit les
    captures en entier."""
    captured = select(func.max(CaptureEvent.seq)).where(CaptureEvent.game_id == game_id)
    recorded = select(func.max(GameEvent.seq)).where(GameEvent.game_id == game_id)
    last: int = (
        await session.execute(
            select(func.greatest(captured.scalar_subquery(), recorded.scalar_subquery()))
        )
    ).scalar_one()
    return last


async def _present(session: AsyncSession, game_id: uuid.UUID) -> set[uuid.UUID]:
    """Les participations présentes. La jointure écarte celle dont le compte s'est supprimé au terme
    de la partie : elle reste ``active``, sans pseudo à montrer."""
    present = await session.scalars(
        select(PlayerGame.id)
        .join(Account, Account.id == PlayerGame.account_id)
        .where(PlayerGame.game_id == game_id, PlayerGame.status == ACTIVE)
    )
    return set(present)


async def _players(session: AsyncSession, ids: Collection[uuid.UUID]) -> list[PlayerState]:
    """L'état de ces participations présentes, par ordre d'arrivée.

    La dernière capture se cherche par ``>=`` et un tri sur les deux colonnes, l'égalité filtrée
    ensuite. Écrite ``==``, le planificateur ignore ``capture_event_player_seq`` : il parie sur une
    capture récente et remonte le journal par ``seq``, en entier pour un joueur qui n'a rien pris.
    """
    last = (
        select(CaptureEvent.player_game_id, CaptureEvent.cell, CaptureEvent.captured_at)
        .where(CaptureEvent.player_game_id >= PlayerGame.id)
        .order_by(CaptureEvent.player_game_id, CaptureEvent.seq.desc())
        .limit(1)
        .lateral()
    )
    tiles = select(func.count()).where(Tile.owner_player_game_id == PlayerGame.id).scalar_subquery()
    found = await session.execute(
        select(
            PlayerGame.id,
            Account.pseudo,
            PlayerGame.color_id,
            PlayerGame.pattern_id,
            tiles,
            last.c.cell,
            last.c.captured_at,
        )
        .join(Account, Account.id == PlayerGame.account_id)
        .outerjoin(last, last.c.player_game_id == PlayerGame.id)
        .where(PlayerGame.id.in_(ids))
        .order_by(PlayerGame.id)
    )
    return [
        PlayerState._make([*player, None if cell is None else LastCapture(cell, captured_at)])
        for *player, cell, captured_at in found
    ]


async def read_state(session: AsyncSession, game_id: uuid.UUID) -> GameState:
    """L'état complet. Les tuiles d'un joueur parti n'y sont pas, libérées ou non (décision 7)."""
    present = await _present(session, game_id)
    owned = await session.execute(
        select(Tile.owner_player_game_id, func.array_agg(Tile.cell))
        .where(Tile.owner_player_game_id.in_(present))
        .group_by(Tile.owner_player_game_id)
    )
    return GameState(
        cursor=await _last_seq(session, game_id),
        players=await _players(session, present),
        cells={owner: cells for owner, cells in owned},
    )


async def _check_cursor(session: AsyncSession, game_id: uuid.UUID, cursor: int) -> bool:
    """Refuse un curseur étranger au journal de cette partie, ou trop en retard, sans charger ce
    retard. Rend, du même aller-retour, si la partie est close.

    Raises:
        UnusableCursor
    """
    late_captures = (
        select(CaptureEvent.seq)
        .where(CaptureEvent.game_id == game_id, CaptureEvent.seq > cursor)
        .limit(MAX_CATCH_UP + 1)
        .subquery()
    )
    captured = select(func.count()).select_from(late_captures).scalar_subquery()
    released = (
        select(func.coalesce(func.sum(GameEvent.payload["count"].as_integer()), 0))
        .where(
            GameEvent.game_id == game_id,
            GameEvent.seq > cursor,
            GameEvent.type == "tiles_neutralized",
        )
        .scalar_subquery()
    )
    known = or_(
        exists().where(CaptureEvent.game_id == game_id, CaptureEvent.seq == cursor),
        exists().where(GameEvent.game_id == game_id, GameEvent.seq == cursor),
    )
    ended = select(Game.status != ACTIVE).where(Game.id == game_id).scalar_subquery()
    found, late, is_ended = (await session.execute(select(known, captured + released, ended))).one()
    if not found or late > MAX_CATCH_UP:
        raise UnusableCursor
    return bool(is_ended)


async def read_changes(session: AsyncSession, game_id: uuid.UUID, cursor: int) -> Changes:
    """Ce qui a changé après ce curseur, en valeurs de l'instantané, pas en rejeu.

    Raises:
        UnusableCursor: aucun ``seq`` du journal de cette partie ne vaut ce curseur, ou plus de
            ``MAX_CATCH_UP`` tuiles ont changé depuis.
    """
    ended = await _check_cursor(session, game_id, cursor)
    captures = (
        await session.execute(
            select(
                CaptureEvent.seq,
                CaptureEvent.cell,
                CaptureEvent.player_game_id,
                CaptureEvent.victim_player_game_id,
            ).where(CaptureEvent.game_id == game_id, CaptureEvent.seq > cursor)
        )
    ).all()
    recorded = (
        await session.execute(
            select(GameEvent.seq, GameEvent.payload).where(
                GameEvent.game_id == game_id, GameEvent.seq > cursor
            )
        )
    ).all()
    payloads = [payload for _, payload in recorded]
    cells = {cell for _, cell, _, _ in captures}
    cells |= {int(cell, 16) for payload in payloads for cell in payload.get("cells", ())}
    touched = {player for _, _, *players in captures for player in players if player is not None}
    touched |= {uuid.UUID(p["player_game_id"]) for p in payloads if "player_game_id" in p}

    present = await _present(session, game_id)
    owned = await session.execute(
        select(Tile.cell, Tile.owner_player_game_id).where(
            Tile.game_id == game_id, Tile.cell.in_(cells), Tile.owner_player_game_id.in_(present)
        )
    )
    return Changes(
        cursor=max((cursor, *(seq for seq, *_ in captures), *(seq for seq, _ in recorded))),
        owners=dict.fromkeys(cells) | {cell: owner for cell, owner in owned},
        players=await _players(session, touched & present),
        departed=touched - present,
        present=present,
        entries=await read_entries(session, game_id, cursor) if recorded else [],
        ended=ended,
    )
