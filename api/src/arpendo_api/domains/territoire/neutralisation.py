"""La neutralisation des tuiles d'un joueur parti, puis la clôture d'une partie que tous ses joueurs
ont quittée (cadrage §4.4 et §4.5 ; #227, décisions 7 à 9) : une tâche du worker.

Une participation ``left`` qui possède encore des tuiles suffit à la déclencher, départ ou
suppression du compte. Le travail se relit en base à chaque tour : elle reprend seule après un
arrêt.
"""

import uuid

from sqlalchemy import and_, any_, delete, exists, func, select, union, update
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.journal import record_event
from arpendo_api.core.resources import Resources
from arpendo_api.domains.partie.models import ABANDONED, ACTIVE, LEFT, Game, PlayerGame
from arpendo_api.domains.partie.participation import HAS_PLAYERS
from arpendo_api.domains.territoire.models import Tile
from arpendo_api.domains.territoire.statistiques import record_game_statistics

NEUTRALIZE_INTERVAL = 5.0
"""Secondes entre deux tours."""

BATCH_SIZE = 500
"""Les tuiles d'un lot : le verrou de la partie, que les captures attendent, ne tient que le temps
de l'un d'eux."""

_LEFT_WITH_TILES = and_(
    PlayerGame.status == LEFT, exists().where(Tile.owner_player_game_id == PlayerGame.id)
)

_DESERTED = and_(Game.status == ACTIVE, ~HAS_PLAYERS)
"""Une partie à clore. Sans regarder son terme : vidée de ses joueurs, elle finit ``abandoned``
même s'il passe pendant la neutralisation."""


async def _release_batch(
    session: AsyncSession, game_id: uuid.UUID, player_game_id: uuid.UUID
) -> None:
    """Supprime un lot de tuiles et l'écrit au journal, en une instruction : les cellules ne passent
    pas par Python. Le joueur en possède encore au moins une, lue sous le verrou.

    Le lot se désigne par un tableau, et le joueur par une sous-requête : écrits
    ``cell IN (SELECT …)`` ou en paramètre, PostgreSQL peut lire toute la table à chaque lot.
    """
    owner = select(PlayerGame.id).where(PlayerGame.id == player_game_id).scalar_subquery()
    owned = select(Tile.cell).where(Tile.owner_player_game_id == owner).limit(BATCH_SIZE)
    released = (
        delete(Tile)
        .where(Tile.game_id == game_id, Tile.cell == any_(func.array(owned.scalar_subquery())))
        .returning(Tile.cell)
        .cte("released")
    )
    payload = select(
        func.jsonb_build_object(
            "player_game_id",
            str(player_game_id),
            "count",
            func.count(),
            "cells",
            func.jsonb_agg(func.to_hex(released.c.cell)),
        )
    )
    await record_event(session, game_id, "tiles_neutralized", payload.scalar_subquery())


async def _close_if_deserted(session: AsyncSession, game_id: uuid.UUID) -> None:
    closed = await session.scalar(
        update(Game)
        .where(Game.id == game_id, _DESERTED)
        .values(status=ABANDONED)
        .returning(Game.id)
    )
    if closed is not None:
        last_departure = select(func.max(PlayerGame.left_at)).where(PlayerGame.game_id == game_id)
        # Sans aucune participation, personne n'est parti : elle n'a pas duré.
        ended_at = func.coalesce(last_departure.scalar_subquery(), Game.created_at)
        await record_game_statistics(session, game_id, ended_at)
        await record_event(session, game_id, "game_ended", {"status": ABANDONED})


async def neutralize_next(session: AsyncSession, game_id: uuid.UUID) -> bool:
    """Libère un lot de tuiles d'un joueur parti ou, s'il n'en reste aucun, clôt la partie sans
    joueur. **Ne commet pas** : l'appelant commet.

    Tout ce qui décide se lit après le verrou de la partie, par des instructions postérieures, pour
    la raison que donne ``positions.py``. Lot ou clôture, sous le même verrou : un départ entre deux
    lots passe encore avant la clôture.

    Returns:
        ``True`` si un lot s'est libéré : il peut en rester.
    """
    await session.execute(select(Game.id).where(Game.id == game_id).with_for_update())
    departed = await session.scalar(
        select(PlayerGame.id).where(PlayerGame.game_id == game_id, _LEFT_WITH_TILES).limit(1)
    )
    if departed is None:
        await _close_if_deserted(session, game_id)
        return False
    await _release_batch(session, game_id, departed)
    return True


async def neutralize_departed(resources: Resources) -> None:
    """Un tour : chaque partie qui a des tuiles à libérer ou qu'il faut clore, jusqu'au bout, une
    transaction par étape."""
    pending = union(
        select(PlayerGame.game_id).where(_LEFT_WITH_TILES), select(Game.id).where(_DESERTED)
    )
    async with resources.sessionmaker() as session:
        games = (await session.scalars(pending)).all()
    for game_id in games:
        released = True
        while released:
            async with resources.sessionmaker.begin() as session:
                released = await neutralize_next(session, game_id)
