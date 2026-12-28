"""La route de l'état d'une partie (#227, décisions 1, 3, 4, 10 et 11). Aucune position n'en sort,
ni l'heure d'une autre tuile que la dernière prise de chaque joueur."""

import asyncio
import gzip
import uuid
from datetime import datetime

from fastapi import APIRouter, Request, Response
from pydantic import BaseModel

from arpendo_api.core.rate_limit import MINUTE_SECONDS, limit_per_account
from arpendo_api.db.session import Session, open_snapshot
from arpendo_api.domains.compte.dependencies import PlayerAccount
from arpendo_api.domains.flux.lecture import GameState, PlayerState, read_state
from arpendo_api.domains.partie.participation import present_participation
from arpendo_api.domains.partie.routes import participation_refusals
from arpendo_api.domains.territoire.grid import cell_to_hex
from arpendo_api.domains.territoire.routes import CaptureView
from arpendo_api.domains.territoire.rules import score

router = APIRouter()

STATES_PER_MINUTE = 30
"""Le débit par compte des lectures de l'état (décision 11 de #227)."""

GZIP_LEVEL = 6
"""Le défaut de zlib. Celui de Python, 9, gagne moins de 15 % et prend dix fois plus de temps sur un
état de 100 000 tuiles (mesuré le 28 décembre 2026)."""


class PlayerView(BaseModel):
    """Un joueur présent, sans ses tuiles : ce qu'un changement renvoie de lui."""

    player_game_id: uuid.UUID
    pseudo: str
    color_id: int
    pattern_id: str
    tuiles: int
    score: int
    derniere_capture: CaptureView | None


class PlayerWithCells(PlayerView):
    cells: list[str]


class StateView(BaseModel):
    """L'état complet. ``curseur`` est une chaîne, comme l'``id`` d'un message SSE."""

    curseur: str
    heure_serveur: datetime
    joueurs: list[PlayerWithCells]


def _player_view(player: PlayerState) -> PlayerView:
    last = player.last_capture
    return PlayerView(
        player_game_id=player.player_game_id,
        pseudo=player.pseudo,
        color_id=player.color_id,
        pattern_id=player.pattern_id,
        tuiles=player.tiles,
        score=score(player.tiles),
        derniere_capture=None
        if last is None
        else CaptureView(cell=cell_to_hex(last.cell), captured_at=last.captured_at),
    )


def _body(state: GameState, now: datetime, compressed: bool) -> bytes:
    view = StateView(
        curseur=str(state.cursor),
        heure_serveur=now,
        joueurs=[
            PlayerWithCells(
                **dict(_player_view(player)),
                cells=[cell_to_hex(cell) for cell in state.cells.get(player.player_game_id, ())],
            )
            for player in state.players
        ],
    )
    body = view.model_dump_json().encode()
    return gzip.compress(body, GZIP_LEVEL) if compressed else body


@router.get("/partie/{game_id}/etat")
async def read_game_state(
    game_id: uuid.UUID, request: Request, session: Session, account: PlayerAccount
) -> Response:
    """L'état complet de la partie, pour l'un de ses joueurs, compressé s'il l'accepte.

    La compression est ici et non dans un middleware, qui s'appliquerait à toute l'api. Avec la mise
    en JSON, elle prend des dizaines de millisecondes sur une grande partie : hors de la boucle, une
    fois la connexion rendue.
    """
    limit_per_account(request, "etat", account.id, STATES_PER_MINUTE, MINUTE_SECONDS)
    now = request.app.state.clock()
    await open_snapshot(session)
    with participation_refusals():
        await present_participation(session, account.id, game_id, now)
    state = await read_state(session, game_id)
    await session.close()

    # ponytail: la lecture de `GZipMiddleware` ; `gzip;q=0`, qui le refuse, y vaut une acceptation.
    compressed = "gzip" in request.headers.get("Accept-Encoding", "")
    headers = {"Vary": "Accept-Encoding"} | ({"Content-Encoding": "gzip"} if compressed else {})
    body = await asyncio.to_thread(_body, state, now, compressed)
    return Response(body, media_type="application/json", headers=headers)
