"""Appliquer un lot de positions à la partie active d'un joueur (ADR ``backend-03``, « Décision »,
points 3 et 4 ; #226).

L'instant et les réglages sont toujours des paramètres, et aucune fonction ne commet : l'appelant
commet (``db/session.py``).

Tout ce qui décide se lit **après** le verrou de la partie, par des instructions postérieures : sous
``READ COMMITTED``, celle qui attend un verrou garde, pour toute autre table, l'instantané d'avant
son attente. Le verrou précède aussi la séquence du journal : les ``seq`` d'une partie suivent
l'ordre des validations.
"""

import uuid
from collections.abc import Mapping, Sequence
from datetime import datetime, timedelta
from typing import Any, NamedTuple

import structlog
from sqlalchemy import Row, and_, bindparam, func, insert, literal_column, select, update
from sqlalchemy.dialects.postgresql import insert as pg_insert
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.sentry import capture_alert
from arpendo_api.domains.partie.models import ACTIVE, MAX_CAPTURES, Game, PlayerGame
from arpendo_api.domains.partie.participation import active_game, is_active
from arpendo_api.domains.territoire.grid import cell_at, cell_to_hex, parent_cells
from arpendo_api.domains.territoire.models import CaptureEvent, PositionBatch, StealLock, Tile
from arpendo_api.domains.territoire.rules import (
    SPEED_WINDOW,
    Capture,
    OwnedTile,
    Position,
    State,
    corrected_time,
    replay,
    score,
)

log = structlog.get_logger(__name__)

MANY_CAPTURES = 150_000
"""Les captures d'une partie qui valent une alerte, loin sous ``MAX_CAPTURES`` (étude 04, §2)."""


class Point(NamedTuple):
    """Une position telle que le téléphone l'envoie, à son horloge ; ``accuracy`` est sa marge
    d'erreur en mètres. Nombres finis, coordonnées dans leurs bornes : à l'appelant de le tenir."""

    recorded_at: datetime
    latitude: float
    longitude: float
    accuracy: float
    is_mock: bool


class Batch(NamedTuple):
    """Un lot de positions. ``sent_at`` est l'heure de cette tentative : un réessai garde ``id`` et
    refait ``sent_at`` (décision 2 de #226)."""

    id: uuid.UUID
    sent_at: datetime
    points: Sequence[Point]


class AppliedBatch(NamedTuple):
    """Ce que rend un lot.

    Attributs :
        outcome: la réponse au joueur, la même à chaque réessai.
        captured_in: la partie, si ce lot y a pris une tuile : ses flux sont à réveiller une fois
            le lot commis.
        many_captures_in: la partie, si ce lot lui fait atteindre ``MANY_CAPTURES`` : à passer à
            ``alert_many_captures`` une fois le lot commis.
    """

    outcome: dict[str, Any]
    captured_in: uuid.UUID | None
    many_captures_in: uuid.UUID | None


class NoActiveGame(Exception):
    """Le joueur n'a aucune partie active : ``aucune_partie_active`` (décision 1 de #226)."""


# Les instructions de tout lot s'écrivent une fois : SQLAlchemy ne refait à chaque lot ni leur
# construction ni leur clé de cache.

_LOCK_GAME = select(Game.id).where(Game.id == bindparam("game_id")).with_for_update()

_PLAYER = (
    select(
        PlayerGame.id,
        PlayerGame.game_id,
        PlayerGame.joined_at,
        Game.capture_count,
        Game.steal_cooldown_seconds,
        select(PositionBatch.outcome)
        .where(
            PositionBatch.player_game_id == PlayerGame.id, PositionBatch.id == bindparam("batch_id")
        )
        .scalar_subquery()
        .label("known_outcome"),
        select(func.count())
        .where(Tile.owner_player_game_id == PlayerGame.id)
        .scalar_subquery()
        .label("tiles"),
    )
    .join(Game, PlayerGame.game_id == Game.id)
    .where(
        Game.id == bindparam("game_id"),
        is_active(bindparam("now")),
        PlayerGame.account_id == bindparam("account_id"),
        PlayerGame.status == ACTIVE,
    )
)

_TILES = (
    select(
        Tile.cell,
        Tile.owner_player_game_id,
        PlayerGame.status == ACTIVE,
        CaptureEvent.captured_at,
        StealLock.last_steal_at,
    )
    .join(PlayerGame, PlayerGame.id == Tile.owner_player_game_id)
    .join(CaptureEvent, CaptureEvent.seq == Tile.seq)
    .outerjoin(
        StealLock,
        and_(
            StealLock.thief_player_game_id == bindparam("player_id"),
            StealLock.victim_player_game_id == Tile.owner_player_game_id,
        ),
    )
    .where(Tile.game_id == bindparam("game_id"), Tile.cell.in_(bindparam("cells", expanding=True)))
)

_OWN_BATCH = PositionBatch.player_game_id == bindparam("player_id")
_ANCHOR_LIMIT = bindparam("anchor_limit", type_=PositionBatch.accepted_until.type)
_LAST_BEFORE = (
    select(func.max(PositionBatch.accepted_until))
    .where(_OWN_BATCH, PositionBatch.accepted_until <= _ANCHOR_LIMIT)
    .scalar_subquery()
)
_TRAIL = (
    select(PositionBatch.points, PositionBatch.sent_at, PositionBatch.received_at)
    .where(
        _OWN_BATCH,
        PositionBatch.accepted_until.between(
            func.coalesce(_LAST_BEFORE, _ANCHOR_LIMIT), literal_column("'infinity'")
        ),
    )
    .order_by(PositionBatch.accepted_until, PositionBatch.received_at)
)
"""La borne haute n'écarte rien. Sans elle, le planificateur estime à un tiers de la table ce que
retient la borne basse, qu'il ne connaît pas encore : d'un joueur presque seul dans la table, il
peut parcourir tous les lots plutôt que ``position_batch_player_accepted_until``."""

_RECORD_BATCH = insert(PositionBatch)

_DATE_LAST_BATCH = (
    update(PlayerGame)
    .where(PlayerGame.id == bindparam("player_id"))
    .values(last_batch_at=bindparam("received_at"))
)


async def _lock_player(
    session: AsyncSession, account_id: uuid.UUID, batch_id: uuid.UUID, received_at: datetime
) -> Row[Any]:
    """La participation active de ce joueur et ce que le lot lit de sa partie, sous le verrou de
    celle-ci : ses tuiles, et la réponse déjà donnée à ce lot.

    Raises:
        NoActiveGame: s'il n'en a pas, ou n'en a plus une fois le verrou obtenu.
    """
    game = await active_game(session, account_id, received_at)
    if game is None:
        raise NoActiveGame
    await session.execute(_LOCK_GAME, {"game_id": game.id})
    player = (
        await session.execute(
            _PLAYER,
            {
                "game_id": game.id,
                "now": received_at,
                "account_id": account_id,
                "batch_id": batch_id,
            },
        )
    ).one_or_none()
    if player is None:
        raise NoActiveGame
    return player


def _cells(points: Sequence[Point]) -> list[int]:
    return [cell_at(point.latitude, point.longitude) for point in points]


def _dated(
    points: Sequence[Point],
    cells: Sequence[int],
    sent_at: datetime,
    received_at: datetime,
    joined_at: datetime,
) -> list[Position | None]:
    """Chaque position à l'heure du serveur, dans l'ordre reçu ; ``None`` si elle ne compte pas."""
    dates = (corrected_time(point.recorded_at, sent_at, received_at, joined_at) for point in points)
    return [
        None
        if at is None
        else Position(at, cell, point.latitude, point.longitude, point.accuracy, point.is_mock)
        for at, cell, point in zip(dates, cells, points, strict=True)
    ]


def _stored(point: Point, accepted: bool) -> dict[str, Any]:
    """La position telle que ``position_batch.points`` la garde, que ``_accepted_points`` relit."""
    return {
        **point._asdict(),
        "recorded_at": point.recorded_at.isoformat(),
        "accepted": accepted,
    }


def _accepted_points(stored: Sequence[Mapping[str, Any]]) -> list[Point]:
    return [
        Point(
            datetime.fromisoformat(point["recorded_at"]),
            point["latitude"],
            point["longitude"],
            point["accuracy"],
            point["is_mock"],
        )
        for point in stored
        if point["accepted"]
    ]


async def _load_trail(
    session: AsyncSession, player: Row[Any], first_at: datetime
) -> list[Position]:
    """Les positions acceptées des lots précédents, depuis celui qui porte l'ancre de la première
    position du lot (``State.trail``).

    D'un lot au suivant, les positions acceptées d'un joueur ne reculent jamais : le dernier lot
    fini 30 s avant cette position, et ceux d'après, suffisent. Un lot sans position acceptée n'a
    pas d'``accepted_until``, et aucune des deux comparaisons ne le retient.
    """
    batches = await session.execute(
        _TRAIL, {"player_id": player.id, "anchor_limit": first_at - SPEED_WINDOW}
    )
    trail = []
    for stored, sent_at, received_at in batches:
        points = _accepted_points(stored)
        trail += _dated(points, _cells(points), sent_at, received_at, player.joined_at)
    return sorted((p for p in trail if p is not None), key=lambda position: position.at)


async def _load_state(
    session: AsyncSession, player: Row[Any], positions: Sequence[Position], max_accuracy: float
) -> State:
    tiles, last_steals = {}, {}
    cells = {position.cell for position in positions}
    for cell, owner, owner_active, captured_at, last_steal_at in await session.execute(
        _TILES, {"player_id": player.id, "game_id": player.game_id, "cells": list(cells)}
    ):
        tiles[cell] = OwnedTile(owner, owner_active, captured_at)
        if last_steal_at is not None:
            last_steals[owner] = last_steal_at
    first_at = min((position.at for position in positions), default=None)
    return State(
        player=player.id,
        tiles=tiles,
        last_steals=last_steals,
        trail=[] if first_at is None else await _load_trail(session, player, first_at),
        steal_cooldown=timedelta(seconds=player.steal_cooldown_seconds),
        max_accuracy=max_accuracy,
    )


async def _upsert(
    session: AsyncSession,
    model: type[Tile] | type[StealLock],
    rows: Sequence[dict[str, Any]],
    *replaced: str,
) -> None:
    """Insère ces lignes ; une clé déjà prise voit ses colonnes ``replaced`` remplacées."""
    if not rows:
        return
    statement = pg_insert(model).values(rows)
    await session.execute(
        statement.on_conflict_do_update(
            index_elements=list(model.__table__.primary_key),
            set_={name: statement.excluded[name] for name in replaced},
        )
    )


def _under_cap(player: Row[Any], captures: list[Capture]) -> list[Capture]:
    """Les premières captures, jusqu'au plafond de la partie ; celles en trop se journalisent."""
    kept = captures[: MAX_CAPTURES - player.capture_count]
    if refused := len(captures) - len(kept):
        log.warning(
            "captures.plafond_atteint",
            game_id=str(player.game_id),
            player_game_id=str(player.id),
            refusees=refused,
        )
    return kept


async def _record_captures(
    session: AsyncSession, player: Row[Any], captures: Sequence[Capture], batch_id: uuid.UUID
) -> None:
    """Le journal, numéroté dans l'ordre du rejeu, puis ce qui en découle : les tuiles, les verrous
    de vol et le compte de la partie."""
    if not captures:
        return
    seqs = await session.scalars(
        insert(CaptureEvent).returning(CaptureEvent.seq, sort_by_parameter_order=True),
        [
            {
                "game_id": player.game_id,
                "cell": capture.cell,
                "player_game_id": player.id,
                "victim_player_game_id": capture.victim,
                "captured_at": capture.captured_at,
                "batch_id": batch_id,
            }
            for capture in captures
        ],
        # Sans quoi l'ORM coupe l'insertion à chaque passage d'une victime à aucune.
        execution_options={"render_nulls": True},
    )
    tiles = []
    for capture, seq in zip(captures, seqs, strict=True):
        parent_7, parent_5 = parent_cells(capture.cell)
        tiles.append(
            {
                "game_id": player.game_id,
                "cell": capture.cell,
                "parent_cell_7": parent_7,
                "parent_cell_5": parent_5,
                "owner_player_game_id": player.id,
                "seq": seq,
            }
        )
    await _upsert(session, Tile, tiles, "owner_player_game_id", "seq")
    last_steals = {c.victim: c.captured_at for c in captures if c.victim is not None}
    await _upsert(
        session,
        StealLock,
        [
            {
                "thief_player_game_id": player.id,
                "victim_player_game_id": victim,
                "last_steal_at": last_steal_at,
            }
            for victim, last_steal_at in last_steals.items()
        ],
        "last_steal_at",
    )
    await session.execute(
        update(Game)
        .where(Game.id == player.game_id)
        .values(capture_count=Game.capture_count + len(captures))
    )


async def _outcome(
    session: AsyncSession, player: Row[Any], captures: Sequence[Capture], too_fast: bool
) -> dict[str, Any]:
    tiles = player.tiles
    if captures:
        owned = select(func.count()).where(Tile.owner_player_game_id == player.id)
        tiles = await session.scalar(owned)
    return {
        "captures": [
            {"cell": cell_to_hex(capture.cell), "captured_at": capture.captured_at.isoformat()}
            for capture in captures
        ],
        "trop_rapide": too_fast,
        "tuiles": tiles,
        "score": score(tiles),
    }


async def _record_batch(session: AsyncSession, row: dict[str, Any]) -> None:
    """Garde le lot, et date le dernier du joueur."""
    await session.execute(_RECORD_BATCH, row)
    await session.execute(
        _DATE_LAST_BATCH, {"player_id": row["player_game_id"], "received_at": row["received_at"]}
    )


async def apply_batch(
    session: AsyncSession,
    account_id: uuid.UUID,
    batch: Batch,
    received_at: datetime,
    max_accuracy: float,
) -> AppliedBatch:
    """Rejoue ce lot dans la partie active du joueur, ou rend la réponse déjà donnée au même lot.

    Args:
        received_at: l'instant de l'arrivée, à l'horloge de l'application : il date les positions.
        max_accuracy: la marge d'erreur, en mètres, au-delà de laquelle une position ne compte pas.

    Raises:
        NoActiveGame: rien n'est alors écrit.
    """
    cells = _cells(batch.points)
    player = await _lock_player(session, account_id, batch.id, received_at)
    if player.known_outcome is not None:
        return AppliedBatch(player.known_outcome, None, None)

    dated = _dated(batch.points, cells, batch.sent_at, received_at, player.joined_at)
    positions = [position for position in dated if position is not None]
    replayed = replay(positions, await _load_state(session, player, positions, max_accuracy))
    captures = _under_cap(player, replayed.captures)
    await _record_captures(session, player, captures, batch.id)

    outcome = await _outcome(session, player, captures, replayed.too_fast)
    accepted = set(replayed.accepted)
    await _record_batch(
        session,
        {
            "player_game_id": player.id,
            "id": batch.id,
            "sent_at": batch.sent_at,
            "received_at": received_at,
            "accepted_until": replayed.accepted[-1].at if replayed.accepted else None,
            "points": [
                _stored(point, position in accepted)
                for point, position in zip(batch.points, dated, strict=True)
            ],
            "outcome": outcome,
        },
    )
    reached = player.capture_count < MANY_CAPTURES <= player.capture_count + len(captures)
    return AppliedBatch(
        outcome,
        captured_in=player.game_id if captures else None,
        many_captures_in=player.game_id if reached else None,
    )


def alert_many_captures(game_id: uuid.UUID) -> None:
    """Alerte que cette partie vient d'atteindre ``MANY_CAPTURES`` : à appeler après le commit du
    lot, pour qu'un retour arrière ne laisse pas d'alerte fausse."""
    capture_alert(
        "captures-nombreuses", f"partie {game_id} : {MANY_CAPTURES} captures", level="warning"
    )
