"""Participer à une partie : lire sa partie active, sa participation à une partie, en créer une, en
rejoindre une par son code, la quitter pour de bon.

L'instant est toujours un paramètre, celui de l'horloge de l'application, et aucune fonction ne
commet : l'appelant commet (``db/session.py``).

Créer, rejoindre et quitter verrouillent le compte, puis la partie, toujours dans cet ordre : c'est
ce qui tient « une partie active par compte » et le plafond de joueurs (décision 5 de #190).

Le départ n'écrit que la sortie du joueur : ses tuiles, puis la clôture d'une partie sans joueur,
sont au worker (``domains/territoire/neutralisation.py``).
"""

import uuid
from collections.abc import Callable
from datetime import datetime, timedelta
from typing import Any, NamedTuple

from sqlalchemy import ColumnElement, Row, and_, exists, func, insert, select, update
from sqlalchemy.dialects.postgresql import insert as pg_insert
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.journal import record_event
from arpendo_api.domains.compte.models import Account
from arpendo_api.domains.compte.sessions import SessionRefused
from arpendo_api.domains.partie.durees import STEAL_COOLDOWN_BY_DURATION
from arpendo_api.domains.partie.invitation import new_code, normalize_code
from arpendo_api.domains.partie.models import (
    ACTIVE,
    LEFT,
    MAX_PLAYERS,
    Game,
    PlayerGame,
)
from arpendo_api.domains.territoire.models import Tile


class ActiveGame(NamedTuple):
    """La partie active d'un joueur : de quoi y entrer sans autre lecture."""

    id: uuid.UUID
    code: str
    ends_at: datetime
    steal_cooldown_seconds: int
    color_id: int
    pattern_id: str


class ParticipationRefused(Exception):
    """Une entrée en partie, une lecture ou un départ, refusés.

    Attributs :
        code: ``deja_dans_une_partie``, ``code_inconnu``, ``partie_terminee``,
            ``partie_complete`` ou ``couleur_prise`` à l'entrée ; ``non_participant`` ou
            ``partie_terminee`` à la lecture et au départ ; ``non_participant`` ou
            ``partie_en_cours`` au résultat.
    """

    def __init__(self, code: str) -> None:
        super().__init__(code)
        self.code = code


_GAME_COLUMNS = (Game.id, Game.code, Game.ends_at, Game.steal_cooldown_seconds)


def is_active(now: datetime | ColumnElement[datetime]) -> ColumnElement[bool]:
    """Une partie dont le terme est atteint est finie, même si rien ne l'a encore close."""
    return and_(Game.status == ACTIVE, Game.ends_at > now)


HAS_PLAYERS = exists().where(PlayerGame.game_id == Game.id, PlayerGame.status == ACTIVE)
"""Quelqu'un est présent dans la partie. C'est ce qui départage ses deux fins : la clôture au terme
(``domains/territoire/cloture.py``) et la neutralisation (décision 2 de #192)."""


async def active_game(
    session: AsyncSession, account_id: uuid.UUID, now: datetime
) -> ActiveGame | None:
    """La partie active du joueur : s'il en a deux, la dernière à finir.

    Il n'en a deux que vu d'un ``now`` lu juste avant le terme de l'une, quand la suivante s'est
    créée entre-temps.
    """
    found = (
        await session.execute(
            select(*_GAME_COLUMNS, PlayerGame.color_id, PlayerGame.pattern_id)
            .join(PlayerGame, PlayerGame.game_id == Game.id)
            .where(PlayerGame.account_id == account_id, PlayerGame.status == ACTIVE, is_active(now))
            .order_by(Game.ends_at.desc())
            .limit(1)
        )
    ).one_or_none()
    return None if found is None else ActiveGame._make(found)


async def own_participation(
    session: AsyncSession,
    account_id: uuid.UUID,
    game_id: uuid.UUID,
    required: ColumnElement[bool],
    refusal: str,
) -> uuid.UUID:
    """La participation de ce joueur, s'il est présent dans cette partie et qu'elle remplit cette
    condition.

    Raises:
        ParticipationRefused: ``non_participant``, partie inconnue et joueur parti compris, puis
            ``refusal``.
    """
    present = (
        select(PlayerGame.id, required)
        .join(Game, Game.id == PlayerGame.game_id)
        .where(
            PlayerGame.account_id == account_id,
            PlayerGame.game_id == game_id,
            PlayerGame.status == ACTIVE,
        )
    )
    found = (await session.execute(present)).tuples().one_or_none()
    if found is None:
        raise ParticipationRefused("non_participant")
    player_game_id, met = found
    if not met:
        raise ParticipationRefused(refusal)
    return player_game_id


async def present_participation(
    session: AsyncSession, account_id: uuid.UUID, game_id: uuid.UUID, now: datetime
) -> uuid.UUID:
    """La participation de ce joueur, s'il est présent dans cette partie et qu'elle dure encore.

    Raises:
        ParticipationRefused: ``non_participant``, puis ``partie_terminee``.
    """
    return await own_participation(session, account_id, game_id, is_active(now), "partie_terminee")


async def _refuse_second_game(session: AsyncSession, account_id: uuid.UUID, now: datetime) -> None:
    if await active_game(session, account_id, now) is not None:
        raise ParticipationRefused("deja_dans_une_partie")


async def _open_game(
    session: AsyncSession, account_id: uuid.UUID, code: str, now: datetime, *, lock: bool
) -> tuple[Row[Any], list[int]]:
    """La partie de ce code et ses couleurs prises, si ce joueur peut encore y entrer.

    Raises:
        ParticipationRefused: tout refus d'une entrée sauf ``couleur_prise``, dans l'ordre de la
            décision 8 de #190.
    """
    await _refuse_second_game(session, account_id, now)
    wanted = select(*_GAME_COLUMNS, is_active(now).label("active")).where(
        Game.code == normalize_code(code)
    )
    game = (await session.execute(wanted.with_for_update() if lock else wanted)).one_or_none()
    if game is None:
        raise ParticipationRefused("code_inconnu")
    taken = await session.scalars(
        select(PlayerGame.color_id)
        .where(PlayerGame.game_id == game.id, PlayerGame.status == ACTIVE)
        .order_by(PlayerGame.color_id)
    )
    colors = list(taken)
    # Sans joueur, elle est finie avant même que le worker ne la close (décision 2 de #227).
    if not (game.active and colors):
        raise ParticipationRefused("partie_terminee")
    if len(colors) >= MAX_PLAYERS:
        raise ParticipationRefused("partie_complete")
    return game, colors


async def taken_colors(
    session: AsyncSession, account_id: uuid.UUID, code: str, now: datetime
) -> list[int]:
    """Les couleurs prises de la partie de ce code, triées, sans rien réserver.

    Raises:
        ParticipationRefused: les refus de ``join_game``, sauf ``couleur_prise``.
    """
    _, colors = await _open_game(session, account_id, code, now, lock=False)
    return colors


async def _lock_account(session: AsyncSession, account_id: uuid.UUID) -> None:
    """Deux gestes du même compte, entrée ou départ, se suivent.

    Raises:
        SessionRefused: ``inconnue``, si le compte a été supprimé depuis que la requête l'a lu.
    """
    locked = select(Account.id).where(Account.id == account_id).with_for_update()
    if await session.scalar(locked) is None:
        raise SessionRefused("inconnue")


async def _enter(
    session: AsyncSession, account_id: uuid.UUID, game: Row[Any], color_id: int, now: datetime
) -> ActiveGame:
    """Inscrit la participation et son ``player_joined``, que le journal garde sans pseudo ni
    compte."""
    player = (
        await session.execute(
            insert(PlayerGame)
            .values(game_id=game.id, account_id=account_id, color_id=color_id, joined_at=now)
            .returning(PlayerGame.id, PlayerGame.pattern_id)
        )
    ).one()
    await record_event(session, game.id, "player_joined", {"player_game_id": str(player.id)})
    return ActiveGame(
        game.id, game.code, game.ends_at, game.steal_cooldown_seconds, color_id, player.pattern_id
    )


async def create_game(
    session: AsyncSession,
    account_id: uuid.UUID,
    duration_seconds: int,
    color_id: int,
    now: datetime,
    new_code: Callable[[], str] = new_code,
) -> ActiveGame:
    """Crée une partie et y fait entrer son créateur ; un code déjà pris se retire.

    Raises:
        KeyError: si la durée n'est pas l'une des huit.
        ParticipationRefused: ``deja_dans_une_partie``.
        SessionRefused: ``inconnue``, si le compte vient d'être supprimé.
    """
    steal_cooldown_seconds = STEAL_COOLDOWN_BY_DURATION[duration_seconds]
    await _lock_account(session, account_id)
    await _refuse_second_game(session, account_id, now)
    game = None
    while game is None:
        inserted = await session.execute(
            pg_insert(Game)
            .values(
                code=new_code(),
                created_at=now,
                ends_at=now + timedelta(seconds=duration_seconds),
                steal_cooldown_seconds=steal_cooldown_seconds,
            )
            .on_conflict_do_nothing(index_elements=["code"])
            .returning(*_GAME_COLUMNS)
        )
        game = inserted.one_or_none()
    return await _enter(session, account_id, game, color_id, now)


async def join_game(
    session: AsyncSession, account_id: uuid.UUID, code: str, color_id: int, now: datetime
) -> ActiveGame:
    """Fait entrer le joueur dans la partie de ce code, même commencée.

    Raises:
        ParticipationRefused: le premier refus qui s'applique, dans l'ordre de ses codes.
        SessionRefused: ``inconnue``, si le compte vient d'être supprimé.
    """
    await _lock_account(session, account_id)
    game, colors = await _open_game(session, account_id, code, now, lock=True)
    if color_id in colors:
        raise ParticipationRefused("couleur_prise")
    return await _enter(session, account_id, game, color_id, now)


async def leave_game(
    session: AsyncSession, account_id: uuid.UUID, game_id: uuid.UUID, now: datetime
) -> None:
    """Le départ définitif (cadrage §4.4) : la couleur et la place du joueur se libèrent aussitôt,
    ses tuiles après, au worker. ``player_left`` garde leur nombre à cet instant, lu après le verrou
    de la partie pour la raison que donne ``positions.py`` (décision 4 de #252).

    Un joueur déjà parti n'en part pas deux fois : sans effet, même si la partie est close depuis.

    Raises:
        ParticipationRefused: ``non_participant``, partie inconnue comprise, puis
            ``partie_terminee``.
        SessionRefused: ``inconnue``, si le compte vient d'être supprimé.
    """
    await _lock_account(session, account_id)
    own = await session.execute(
        select(PlayerGame.status, PlayerGame.id).where(
            PlayerGame.account_id == account_id, PlayerGame.game_id == game_id
        )
    )
    # Une ligne par passage dans la partie ; une seule, au plus, est active.
    player_id_by_status = {status: player_id for status, player_id in own}
    if not player_id_by_status:
        raise ParticipationRefused("non_participant")
    player_id = player_id_by_status.get(ACTIVE)
    if player_id is None:
        return
    open_game = select(is_active(now)).where(Game.id == game_id).with_for_update()
    if not await session.scalar(open_game):
        raise ParticipationRefused("partie_terminee")
    await session.execute(
        update(PlayerGame).where(PlayerGame.id == player_id).values(status=LEFT, left_at=now)
    )
    tiles = await session.scalar(select(func.count()).where(Tile.owner_player_game_id == player_id))
    await record_event(
        session, game_id, "player_left", {"player_game_id": str(player_id), "tiles": tiles}
    )
