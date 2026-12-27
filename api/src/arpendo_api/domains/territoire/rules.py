"""Les règles de capture (cadrage §4.1 à §4.3) : dater une position, rejouer un lot, compter les
points.

Module pur : l'horloge, les réglages et l'état de la partie sont des paramètres.
``contrats/regles-de-capture.json`` épingle le rejeu, que le client appliquera aussi, vitesse
exceptée (#231).
"""

import uuid
from collections.abc import Iterable, Mapping, Sequence
from datetime import datetime, timedelta
from typing import NamedTuple

from arpendo_api.domains.territoire.grid import distance_m

_OFFLINE_WINDOW = timedelta(minutes=5, seconds=15)
_MAX_LEAD = timedelta(seconds=2)
"""La fenêtre hors ligne et l'avance tolérée d'une position sur l'arrivée de son lot (étude 04, §2,
« Horodatage »)."""

_MAX_SPEED = 25_000 / 3600
"""Le plafond de vitesse, 25 km/h (cadrage §4.3), en mètres par seconde."""

_SPEED_WINDOW = timedelta(seconds=30)
"""L'écart minimal entre les deux positions d'une vitesse (cadrage §4.3)."""

_TOO_FAST_WINDOW = timedelta(seconds=30)
"""La fin du lot où un excès lève le drapeau « trop rapide » (décision 6 de #226), comptée depuis sa
position la plus tardive, même écartée."""


class Position(NamedTuple):
    """Une position déjà datée à l'heure du serveur ; ``accuracy`` est sa marge d'erreur en
    mètres."""

    at: datetime
    cell: int
    latitude: float
    longitude: float
    accuracy: float
    is_mock: bool


class OwnedTile(NamedTuple):
    owner: uuid.UUID
    owner_active: bool
    captured_at: datetime


class State(NamedTuple):
    """Ce que le rejeu d'un lot lit de la partie.

    Attributs :
        last_steals: l'heure du dernier vol du joueur, par victime.
        trail: ses positions déjà acceptées, en ordre chronologique et sans trou : de la plus
            récente qui a au moins 30 s de plus que la première position du lot — sans elle, la
            vitesse du début du lot ne se mesure pas — jusqu'à la dernière acceptée, sans quoi une
            position antérieure passerait.
    """

    player: uuid.UUID
    tiles: Mapping[int, OwnedTile]
    last_steals: Mapping[uuid.UUID, datetime]
    trail: Sequence[Position]
    steal_cooldown: timedelta
    max_accuracy: float


class Capture(NamedTuple):
    """Une tuile prise ; ``victim`` est ``None`` si elle était neutre ou à un joueur parti."""

    cell: int
    captured_at: datetime
    victim: uuid.UUID | None


class Replay(NamedTuple):
    """Ce que rend un lot : ses captures et ses positions acceptées, en ordre chronologique, et le
    drapeau « trop rapide » : la vitesse seule a privé le joueur d'une tuile, en fin de lot."""

    captures: list[Capture]
    accepted: list[Position]
    too_fast: bool


def score(tiles: int) -> int:
    return 100 * tiles


def corrected_time(
    recorded_at: datetime, sent_at: datetime, received_at: datetime, joined_at: datetime
) -> datetime | None:
    """L'heure du serveur à laquelle la position a été relevée, ou ``None`` si elle ne compte pas :
    hors de la fenêtre hors ligne, ou d'avant l'entrée du joueur dans la partie.

    Seul l'âge vient du téléphone, dont l'horloge peut être fausse. Il se borne avant de dater :
    une date extrême sortirait du calendrier (``OverflowError``).
    """
    age = sent_at - recorded_at
    if not -_MAX_LEAD <= age <= _OFFLINE_WINDOW:
        return None
    at = received_at - age
    return at if at >= joined_at else None


def _is_usable(position: Position, trail: Sequence[Position], max_accuracy: float) -> bool:
    """Une marge d'erreur NaN écarte la position, comme une marge trop grande."""
    return (
        not position.is_mock
        and position.accuracy <= max_accuracy
        and (not trail or position.at >= trail[-1].at)
    )


def _is_too_fast(position: Position, trail: Sequence[Position]) -> bool:
    """La vitesse se mesure depuis la plus récente position assez ancienne ; sans elle, il n'y en a
    pas."""
    for anchor in reversed(trail):
        elapsed = position.at - anchor.at
        if elapsed >= _SPEED_WINDOW:
            distance = distance_m(
                (anchor.latitude, anchor.longitude), (position.latitude, position.longitude)
            )
            return distance / elapsed.total_seconds() > _MAX_SPEED
    return False


def _is_capturable(
    tile: OwnedTile | None,
    at: datetime,
    state: State,
    last_steals: Mapping[uuid.UUID, datetime],
) -> bool:
    if tile is None:
        return True
    if tile.captured_at >= at:
        return False
    if not tile.owner_active:
        return True
    if tile.owner == state.player:
        return False
    last_steal = last_steals.get(tile.owner)
    return last_steal is None or at >= last_steal + state.steal_cooldown


def replay(positions: Iterable[Position], state: State) -> Replay:
    """Rejoue un lot en ordre chronologique, chaque position voyant l'effet des précédentes."""
    tiles = dict(state.tiles)
    last_steals = dict(state.last_steals)
    trail = list(state.trail)
    captures: list[Capture] = []
    accepted: list[Position] = []
    # Les tuiles que la vitesse seule a refusées, et que le lot n'a pas prises depuis.
    losses: dict[int, datetime] = {}

    chronological = sorted(positions, key=lambda position: position.at)
    for position in chronological:
        if not _is_usable(position, trail, state.max_accuracy):
            continue
        too_fast = _is_too_fast(position, trail)
        trail.append(position)
        accepted.append(position)

        tile = tiles.get(position.cell)
        if not _is_capturable(tile, position.at, state, last_steals):
            continue
        if too_fast:
            losses[position.cell] = position.at
            continue

        victim = tile.owner if tile is not None and tile.owner_active else None
        captures.append(Capture(position.cell, position.at, victim))
        tiles[position.cell] = OwnedTile(state.player, True, position.at)
        losses.pop(position.cell, None)
        if victim is not None:
            last_steals[victim] = position.at

    return Replay(
        captures,
        accepted,
        too_fast=any(
            chronological[-1].at - lost_at <= _TOO_FAST_WINDOW for lost_at in losses.values()
        ),
    )
