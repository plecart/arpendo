"""Participer à une partie : lire sa partie active, en créer une, en rejoindre une par son code.

L'instant est toujours un paramètre, celui de l'horloge de l'application, et aucune fonction ne
commet : l'appelant commet (``db/session.py``).

Créer et rejoindre verrouillent le compte, puis la partie, toujours dans cet ordre : c'est ce qui
tient « une partie active par compte » et le plafond de joueurs (décision 5 de #190).
"""

import uuid
from collections.abc import Callable
from datetime import datetime, timedelta
from typing import Any, NamedTuple

from sqlalchemy import ColumnElement, Row, and_, insert, select
from sqlalchemy.dialects.postgresql import insert as pg_insert
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.journal import GameEvent
from arpendo_api.domains.compte.models import Account
from arpendo_api.domains.compte.sessions import SessionRefused
from arpendo_api.domains.partie.durees import STEAL_COOLDOWN_BY_DURATION
from arpendo_api.domains.partie.invitation import new_code, normalize_code
from arpendo_api.domains.partie.models import ACTIVE, MAX_PLAYERS, Game, PlayerGame


class ActiveGame(NamedTuple):
    """La partie active d'un joueur : de quoi y entrer sans autre lecture."""

    id: uuid.UUID
    code: str
    ends_at: datetime
    steal_cooldown_seconds: int
    color_id: int
    pattern_id: str


class EntryRefused(Exception):
    """Une entrée en partie refusée.

    Attributs :
        code: ``deja_dans_une_partie``, ``code_inconnu``, ``partie_terminee``,
            ``partie_complete`` ou ``couleur_prise``.
    """

    def __init__(self, code: str) -> None:
        super().__init__(code)
        self.code = code


_GAME_COLUMNS = (Game.id, Game.code, Game.ends_at, Game.steal_cooldown_seconds)


def _is_active(now: datetime) -> ColumnElement[bool]:
    """Une partie dont le terme est atteint est finie, même si rien ne l'a encore close."""
    return and_(Game.status == ACTIVE, Game.ends_at > now)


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
            .where(
                PlayerGame.account_id == account_id, PlayerGame.status == ACTIVE, _is_active(now)
            )
            .order_by(Game.ends_at.desc())
            .limit(1)
        )
    ).one_or_none()
    return None if found is None else ActiveGame._make(found)


async def _refuse_second_game(session: AsyncSession, account_id: uuid.UUID, now: datetime) -> None:
    if await active_game(session, account_id, now) is not None:
        raise EntryRefused("deja_dans_une_partie")


async def _open_game(
    session: AsyncSession, account_id: uuid.UUID, code: str, now: datetime, *, lock: bool
) -> tuple[Row[Any], list[int]]:
    """La partie de ce code et ses couleurs prises, si ce joueur peut encore y entrer.

    Raises:
        EntryRefused: tout refus sauf ``couleur_prise``, dans l'ordre de la décision 8 de #190.
    """
    await _refuse_second_game(session, account_id, now)
    wanted = select(*_GAME_COLUMNS, _is_active(now).label("active")).where(
        Game.code == normalize_code(code)
    )
    game = (await session.execute(wanted.with_for_update() if lock else wanted)).one_or_none()
    if game is None:
        raise EntryRefused("code_inconnu")
    if not game.active:
        raise EntryRefused("partie_terminee")
    taken = await session.scalars(
        select(PlayerGame.color_id)
        .where(PlayerGame.game_id == game.id, PlayerGame.status == ACTIVE)
        .order_by(PlayerGame.color_id)
    )
    colors = list(taken)
    if len(colors) >= MAX_PLAYERS:
        raise EntryRefused("partie_complete")
    return game, colors


async def taken_colors(
    session: AsyncSession, account_id: uuid.UUID, code: str, now: datetime
) -> list[int]:
    """Les couleurs prises de la partie de ce code, triées, sans rien réserver.

    Raises:
        EntryRefused: les refus de ``join_game``, sauf ``couleur_prise``.
    """
    _, colors = await _open_game(session, account_id, code, now, lock=False)
    return colors


async def _lock_account(session: AsyncSession, account_id: uuid.UUID) -> None:
    """Deux entrées en partie du même compte se suivent.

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
    await session.execute(
        insert(GameEvent).values(
            game_id=game.id, type="player_joined", payload={"player_game_id": str(player.id)}
        )
    )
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
        EntryRefused: ``deja_dans_une_partie``.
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
        EntryRefused: le premier refus qui s'applique, dans l'ordre de ses codes.
        SessionRefused: ``inconnue``, si le compte vient d'être supprimé.
    """
    await _lock_account(session, account_id)
    game, colors = await _open_game(session, account_id, code, now, lock=True)
    if color_id in colors:
        raise EntryRefused("couleur_prise")
    return await _enter(session, account_id, game, color_id, now)
