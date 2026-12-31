"""Les routes de l'état d'une partie, de ses nouvelles et du flux de ses changements (#227,
décisions 1, 3, 4, 6, 10 et 11 ; #252, décisions 7 et 8). Aucune position n'en sort, ni l'heure
d'une autre tuile que la dernière prise de chaque joueur."""

import asyncio
import gzip
import re
import uuid
from collections.abc import AsyncIterator
from datetime import UTC, datetime
from typing import Annotated, NamedTuple

from fastapi import APIRouter, Depends, Header, Request, Response
from fastapi.sse import EventSourceResponse, ServerSentEvent
from pydantic import BaseModel

from arpendo_api.core.rate_limit import MINUTE_SECONDS, limit_per_account
from arpendo_api.db.session import Session, open_snapshot
from arpendo_api.domains.compte.dependencies import Claims, PlayerAccount
from arpendo_api.domains.compte.models import Account
from arpendo_api.domains.flux.activite import Entry, read_entries
from arpendo_api.domains.flux.diffusion import Broadcaster, Stream
from arpendo_api.domains.flux.lecture import (
    Changes,
    GameState,
    PlayerState,
    UnusableCursor,
    read_state,
)
from arpendo_api.domains.partie.participation import present_participation
from arpendo_api.domains.partie.routes import participation_refusals
from arpendo_api.domains.territoire.grid import cell_to_hex
from arpendo_api.domains.territoire.routes import CaptureView
from arpendo_api.domains.territoire.rules import score

router = APIRouter()

READS_PER_MINUTE = 30
"""Le débit par compte des lectures de l'état, et celui des lectures de l'activité, comptées à part
(décision 11 de #227, décision 8 de #252)."""

STREAM_OPENINGS = 20
STREAM_WINDOW_SECONDS = 600
"""Le débit par compte des ouvertures de flux (étude 04, §2)."""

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
    """Le corps, à écrire hors de la boucle asyncio. Les cellules s'y trient aussi : 15 ms pour
    100 000 tuiles, et l'agrégat de PostgreSQL les trierait sur disque."""
    view = StateView(
        curseur=str(state.cursor),
        heure_serveur=now,
        joueurs=[
            PlayerWithCells(
                **dict(_player_view(player)),
                cells=list(map(cell_to_hex, sorted(state.cells.get(player.player_game_id, ())))),
            )
            for player in state.players
        ],
    )
    body = view.model_dump_json().encode()
    return gzip.compress(body, GZIP_LEVEL) if compressed else body


async def _open_reading(
    request: Request, session: Session, account: Account, game_id: uuid.UUID, action: str
) -> datetime:
    """Compte cette lecture, puis ouvre l'instantané où elle se fait et y refuse qui n'est pas
    présent dans la partie. Rend l'heure de la lecture."""
    limit_per_account(request, action, account.id, READS_PER_MINUTE, MINUTE_SECONDS)
    now: datetime = request.app.state.clock()
    await open_snapshot(session)
    with participation_refusals():
        await present_participation(session, account.id, game_id, now)
    return now


@router.get("/partie/{game_id}/etat")
async def read_game_state(
    game_id: uuid.UUID, request: Request, session: Session, account: PlayerAccount
) -> Response:
    """L'état complet de la partie, pour l'un de ses joueurs, compressé s'il l'accepte.

    La compression est ici et non dans un middleware, qui s'appliquerait à toute l'api. Avec la mise
    en JSON, elle prend des dizaines de millisecondes sur une grande partie : hors de la boucle, une
    fois la connexion rendue.
    """
    now = await _open_reading(request, session, account, game_id, "etat")
    state = await read_state(session, game_id)
    await session.close()

    # ponytail: la lecture de `GZipMiddleware` ; `gzip;q=0`, qui le refuse, y vaut une acceptation.
    compressed = "gzip" in request.headers.get("Accept-Encoding", "")
    headers = {"Vary": "Accept-Encoding"} | ({"Content-Encoding": "gzip"} if compressed else {})
    body = await asyncio.to_thread(_body, state, now, compressed)
    return Response(body, media_type="application/json", headers=headers)


class EntryPlayerView(BaseModel):
    player_game_id: uuid.UUID
    pseudo: str | None
    color_id: int


class EntryView(BaseModel):
    """Une nouvelle de la partie. ``id`` est sa position dans le journal, en chaîne comme le
    curseur : la recevoir deux fois ne change rien. Une clé sans objet pour son ``type`` vaut
    ``null``."""

    id: str
    type: str
    date: datetime
    joueur: EntryPlayerView | None
    tuiles: int | None
    minutes: int | None


def _entry_view(entry: Entry) -> EntryView:
    return EntryView(
        id=str(entry.seq),
        type=entry.type,
        date=entry.date,
        joueur=None if entry.player is None else EntryPlayerView(**entry.player._asdict()),
        tuiles=entry.tiles,
        minutes=entry.minutes,
    )


class ActivityView(BaseModel):
    """Les nouvelles de la partie, la plus récente d'abord."""

    heure_serveur: datetime
    entrees: list[EntryView]


@router.get("/partie/{game_id}/activite")
async def read_activity(
    game_id: uuid.UUID, request: Request, session: Session, account: PlayerAccount
) -> ActivityView:
    """Toutes les nouvelles de la partie, les mêmes pour chacun de ses joueurs."""
    now = await _open_reading(request, session, account, game_id, "activite")
    entries = await read_entries(session, game_id)
    return ActivityView(heure_serveur=now, entrees=[_entry_view(entry) for entry in entries])


class ChangesView(BaseModel):
    """Un message ``changements``, en valeurs du moment : l'appliquer deux fois ne change rien.

    Attributs :
        cells: chaque tuile touchée, et son propriétaire présent ou ``null``.
        joueurs: les joueurs présents dont l'état a changé, arrivées comprises.
        partis: les participations qui ont quitté la partie.
        entrees: les nouvelles, la plus récente d'abord.
    """

    cells: dict[str, uuid.UUID | None]
    joueurs: list[PlayerView]
    partis: list[uuid.UUID]
    entrees: list[EntryView]


def _changes_event(changes: Changes) -> ServerSentEvent:
    view = ChangesView(
        cells={cell_to_hex(cell): owner for cell, owner in changes.owners.items()},
        joueurs=[_player_view(player) for player in changes.players],
        partis=sorted(changes.departed),
        entrees=[_entry_view(entry) for entry in changes.entries],
    )
    return ServerSentEvent(event="changements", id=str(changes.cursor), data=view)


def _bare_event(event: str) -> ServerSentEvent:
    """Un message sans ``id`` ni contenu. Son ``data`` n'est pas vide : le lecteur du client ne lève
    pas un événement qui n'en a pas."""
    return ServerSentEvent(event=event, data={})


def _parse_cursor(last_event_id: str | None) -> int:
    """Le curseur de ``Last-Event-ID``, un entier décimal ASCII. Au-delà de 64 bits signés,
    ``asyncpg`` lèverait.

    Raises:
        UnusableCursor: absent ou malformé.
    """
    if last_event_id is None or re.fullmatch(r"[0-9]{1,19}", last_event_id) is None:
        raise UnusableCursor
    cursor = int(last_event_id)
    if cursor >= 2**63:
        raise UnusableCursor
    return cursor


async def _counted_player(request: Request, account: PlayerAccount) -> Account:
    limit_per_account(request, "flux", account.id, STREAM_OPENINGS, STREAM_WINDOW_SECONDS)
    return account


class _Admission(NamedTuple):
    """Ce qui borne un flux admis : la participation de son joueur, et l'échéance de son jeton, à
    l'horloge de la boucle."""

    account_id: uuid.UUID
    player_game_id: uuid.UUID
    deadline: float


async def _admit(
    request: Request,
    game_id: uuid.UUID,
    session: Session,
    claims: Claims,
    account: Annotated[Account, Depends(_counted_player)],
) -> _Admission:
    """Admet le flux, ou le refuse : une fois la réponse commencée, il serait trop tard.

    Il finit au plus tard à l'échéance du jeton, qui se lit sur l'horloge murale
    (``verify_access_token``). Le terme de la partie ne le borne pas : le flux attend la clôture,
    que le worker écrit ensuite, pour l'annoncer.
    """
    with participation_refusals():
        player_game_id = await present_participation(
            session, account.id, game_id, request.app.state.clock()
        )
    remaining = claims.expires_at - datetime.now(UTC)
    return _Admission(
        account.id, player_game_id, asyncio.get_running_loop().time() + remaining.total_seconds()
    )


Admission = Annotated[_Admission, Depends(_admit)]


async def _place(
    request: Request, game_id: uuid.UUID, admission: Admission
) -> AsyncIterator[Stream]:
    """La place du flux, prise une fois admis — un refus ne doit finir aucun autre flux — et rendue
    à la fin de la requête quelle qu'elle soit : le générateur de la route, lui, peut rester
    suspendu à son ``yield`` quand le client part."""
    with request.app.state.broadcaster.open_stream(admission.account_id, game_id) as stream:
        yield stream


@router.get("/partie/{game_id}/flux", response_class=EventSourceResponse)
async def stream_changes(
    request: Request,
    admission: Admission,
    stream: Annotated[Stream, Depends(_place, scope="request")],
    last_event_id: Annotated[str | None, Header()] = None,
) -> AsyncIterator[ServerSentEvent]:
    """Pousse ce qui change dans la partie, pour l'un de ses joueurs, depuis ``Last-Event-ID``.

    Un curseur inutilisable rend ``recharger``, sans ``id``, et finit le flux (décision 6) ; la
    clôture de la partie, ``fin``, après ses derniers changements (décision 6 de #192). FastAPI
    ajoute un battement toutes les 15 s (``fastapi/sse.py``, ``_PING_INTERVAL``).
    """
    broadcaster: Broadcaster = request.app.state.broadcaster
    try:
        cursor = _parse_cursor(last_event_id)
        async for changes in broadcaster.follow(stream, cursor, admission.deadline):
            if changes.owners or changes.players or changes.departed or changes.entries:
                yield _changes_event(changes)
            if admission.player_game_id not in changes.present:
                return
            if changes.ended:
                yield _bare_event("fin")
                return
    except UnusableCursor:
        yield _bare_event("recharger")
