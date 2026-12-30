"""Les routes de la partie (décision 8 de #190) : lire sa partie active, en créer une, vérifier un
code, rejoindre, quitter ; lire le résultat d'une partie finie, le marquer vu (décision 7 de #192).

Le départ nomme la partie : rejoué après une réponse perdue, il ferait sinon quitter la suivante.
Aucune ne clôt une partie : celle que son dernier joueur a quittée se clôt au worker (cadrage §4.5).
"""

import uuid
from collections.abc import Iterator
from contextlib import contextmanager
from datetime import datetime
from typing import Annotated

from fastapi import APIRouter, HTTPException, Request, status
from pydantic import AfterValidator, BaseModel, Field

from arpendo_api.core.rate_limit import HOUR_SECONDS, limit_per_account, refund_per_account
from arpendo_api.db.session import Session
from arpendo_api.domains.compte.dependencies import PlayerAccount, access_refused
from arpendo_api.domains.compte.sessions import SessionRefused
from arpendo_api.domains.partie.durees import STEAL_COOLDOWN_BY_DURATION
from arpendo_api.domains.partie.models import MAX_PLAYERS
from arpendo_api.domains.partie.participation import (
    ActiveGame,
    ParticipationRefused,
    active_game,
    create_game,
    join_game,
    leave_game,
    taken_colors,
)
from arpendo_api.domains.partie.resultat import mark_result_seen, read_result, unseen_result

router = APIRouter()

UNKNOWN_CODE = "code_inconnu"
"""Le seul refus que le débit compte, et l'action sous laquelle il le compte."""

UNKNOWN_CODES_PER_HOUR = 10
"""Le débit par compte des codes inconnus, commun à la vérification et au rejoint (décision 8 de
#190)."""

PARTICIPATION_REFUSALS = {
    "deja_dans_une_partie": status.HTTP_409_CONFLICT,
    UNKNOWN_CODE: status.HTTP_404_NOT_FOUND,
    "partie_terminee": status.HTTP_409_CONFLICT,
    "partie_complete": status.HTTP_409_CONFLICT,
    "couleur_prise": status.HTTP_409_CONFLICT,
    "non_participant": status.HTTP_403_FORBIDDEN,
    "partie_en_cours": status.HTTP_409_CONFLICT,
}
"""Le statut de chaque refus d'une entrée en partie, d'une lecture, d'un départ ou d'un résultat."""


def _known_duration(seconds: int) -> int:
    if seconds not in STEAL_COOLDOWN_BY_DURATION:
        raise ValueError("durée hors des huit")
    return seconds


ColorId = Annotated[int, Field(strict=True, ge=1, le=MAX_PLAYERS)]


class NewGame(BaseModel):
    duration_seconds: Annotated[int, Field(strict=True), AfterValidator(_known_duration)]
    color_id: ColorId


class Invitation(BaseModel):
    code: str
    color_id: ColorId


class GameView(BaseModel):
    """Une partie, vue par l'un de ses joueurs : sa couleur et son motif en sont."""

    id: uuid.UUID
    code: str
    ends_at: datetime
    steal_cooldown_seconds: int
    color_id: int
    pattern_id: str


class ActiveGameView(BaseModel):
    partie: GameView | None
    avertissement_lu: bool
    resultat_a_voir: uuid.UUID | None


class TakenColors(BaseModel):
    couleurs_prises: list[int]


class ResultLineView(BaseModel):
    """Une ligne du résultat ; ``moi`` marque celle du joueur qui la demande."""

    player_game_id: uuid.UUID
    pseudo: str | None
    color_id: int
    pattern_id: str
    tuiles: int
    score: int
    rang: int
    moi: bool


class ResultView(BaseModel):
    lignes: list[ResultLineView]


def _view(game: ActiveGame) -> GameView:
    return GameView(**game._asdict())


@contextmanager
def participation_refusals() -> Iterator[None]:
    """Rend en réponses les refus des services. Le compte supprimé pendant la requête reçoit celui
    que la dépendance aurait rendu une requête plus tard."""
    try:
        yield
    except ParticipationRefused as refused:
        raise HTTPException(PARTICIPATION_REFUSALS[refused.code], {"code": refused.code}) from None
    except SessionRefused as refused:
        raise access_refused(refused) from None


@contextmanager
def _counting_unknown_codes(request: Request, account_id: uuid.UUID) -> Iterator[None]:
    """Compte ce passage **avant** de lire le code, et le rend si le code n'était pas inconnu.

    Compté après la lecture, une rafale simultanée passerait la borne. Au-delà, un code connu est
    refusé comme les autres : le servir dirait lequel existe.
    """
    limit_per_account(request, UNKNOWN_CODE, account_id, UNKNOWN_CODES_PER_HOUR, HOUR_SECONDS)
    unknown = False
    try:
        yield
    except ParticipationRefused as refused:
        unknown = refused.code == UNKNOWN_CODE
        raise
    finally:
        if not unknown:
            refund_per_account(request, UNKNOWN_CODE, account_id)


@router.get("/partie")
async def read_active_game(
    request: Request, session: Session, account: PlayerAccount
) -> ActiveGameView:
    """La partie active du joueur — ``null`` s'il n'en a pas —, si son compte a déjà lu
    l'avertissement « Joue prudemment », et la partie finie dont il lui reste le résultat à voir."""
    now = request.app.state.clock()
    game = await active_game(session, account.id, now)
    return ActiveGameView(
        partie=None if game is None else _view(game),
        avertissement_lu=account.safety_warning_read_at is not None,
        resultat_a_voir=await unseen_result(session, account.id, now),
    )


@router.post("/partie", status_code=status.HTTP_201_CREATED)
async def create(
    body: NewGame, request: Request, session: Session, account: PlayerAccount
) -> GameView:
    """Crée une partie, son créateur dedans ; son timer part aussitôt."""
    now = request.app.state.clock()
    with participation_refusals():
        game = await create_game(session, account.id, body.duration_seconds, body.color_id, now)
    await session.commit()
    return _view(game)


@router.get("/invitation")
async def check_code(
    code: str, request: Request, session: Session, account: PlayerAccount
) -> TakenColors:
    """Les couleurs prises de la partie de ce code, sans rien réserver. Elle sert un joueur qui n'y
    est pas encore : le code est sa preuve d'invitation."""
    now = request.app.state.clock()
    with participation_refusals(), _counting_unknown_codes(request, account.id):
        colors = await taken_colors(session, account.id, code, now)
    return TakenColors(couleurs_prises=colors)


@router.post("/invitation")
async def join(
    body: Invitation, request: Request, session: Session, account: PlayerAccount
) -> GameView:
    """Fait entrer le joueur dans la partie de ce code, même commencée."""
    now = request.app.state.clock()
    with participation_refusals(), _counting_unknown_codes(request, account.id):
        game = await join_game(session, account.id, body.code, body.color_id, now)
    await session.commit()
    return _view(game)


@router.put("/partie/{game_id}/depart", status_code=status.HTTP_204_NO_CONTENT)
async def leave(
    game_id: uuid.UUID, request: Request, session: Session, account: PlayerAccount
) -> None:
    """Fait quitter cette partie au joueur, pour de bon."""
    with participation_refusals():
        await leave_game(session, account.id, game_id, request.app.state.clock())
    await session.commit()


@router.get("/partie/{game_id}/resultat")
async def read_game_result(
    game_id: uuid.UUID, session: Session, account: PlayerAccount
) -> ResultView:
    """Le résultat de cette partie close, pour l'un des joueurs présents à sa fin."""
    with participation_refusals():
        lines = await read_result(session, account.id, game_id)
    return ResultView(
        lignes=[
            ResultLineView(
                player_game_id=line.player_game_id,
                pseudo=line.pseudo,
                color_id=line.color_id,
                pattern_id=line.pattern_id,
                tuiles=line.tiles,
                score=line.score,
                rang=line.rank,
                moi=line.mine,
            )
            for line in lines
        ]
    )


@router.put("/partie/{game_id}/resultat/vu", status_code=status.HTTP_204_NO_CONTENT)
async def mark_seen(
    game_id: uuid.UUID, request: Request, session: Session, account: PlayerAccount
) -> None:
    """Marque vu le résultat de cette partie : ``GET /v1/partie`` ne le nomme plus à ce joueur."""
    with participation_refusals():
        await mark_result_seen(session, account.id, game_id, request.app.state.clock())
    await session.commit()
