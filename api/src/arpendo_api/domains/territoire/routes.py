"""La route des lots de positions (décisions 1 à 3 de #226)."""

import uuid
from datetime import UTC, datetime
from typing import Annotated

from fastapi import APIRouter, Depends, HTTPException, Request, status
from pydantic import AwareDatetime, BaseModel, BeforeValidator, ConfigDict, Field

from arpendo_api.core.rate_limit import MINUTE_SECONDS, limit_per_account
from arpendo_api.db.session import Session
from arpendo_api.domains.compte.dependencies import PlayerAccount
from arpendo_api.domains.compte.models import Account
from arpendo_api.domains.territoire.models import MAX_POINTS
from arpendo_api.domains.territoire.positions import (
    Batch,
    NoActiveGame,
    Point,
    alert_many_captures,
    apply_batch,
)

router = APIRouter()

BATCHES_PER_MINUTE = 30
"""Le débit par compte des lots de positions (étude 04, §2)."""


async def _counted_player(request: Request, account: PlayerAccount) -> Account:
    """Le joueur, son lot compté. FastAPI résout les dépendances après avoir décodé le JSON et avant
    de valider le corps : un lot malformé compte aussi, un JSON illisible non."""
    limit_per_account(request, "positions", account.id, BATCHES_PER_MINUTE, MINUTE_SECONDS)
    return account


BatchSender = Annotated[Account, Depends(_counted_player)]


def _parse_iso(value: object) -> datetime:
    """Une date ISO 8601, en chaîne. Le mode strict de pydantic refuserait toute chaîne, FastAPI
    validant un corps déjà décodé ; son mode souple prendrait un nombre pour une date."""
    if not isinstance(value, str):
        raise ValueError("une date s'écrit en chaîne")
    return datetime.fromisoformat(value)


PhoneTime = Annotated[
    AwareDatetime,
    BeforeValidator(_parse_iso),
    Field(ge=datetime(1970, 1, 1, tzinfo=UTC), lt=datetime(2100, 1, 1, tzinfo=UTC)),
]
"""Une heure à l'horloge du téléphone, qui peut être fausse de plusieurs années. Les bornes, larges,
tiennent l'instant UTC loin des deux bouts du calendrier de Python : au-delà, ``asyncpg`` lève."""


class _Discreet(BaseModel):
    """Une erreur de validation n'y cite pas la valeur refusée : pydantic l'écrirait loin du nom de
    sa coordonnée, où le masquage (``core/redaction.py``) ne la reconnaît pas."""

    model_config = ConfigDict(hide_input_in_errors=True)


class SentPoint(_Discreet):
    """Une position du lot, aux champs de ``Point``."""

    recorded_at: PhoneTime
    latitude: Annotated[float, Field(strict=True, ge=-90, le=90, allow_inf_nan=False)]
    longitude: Annotated[float, Field(strict=True, ge=-180, le=180, allow_inf_nan=False)]
    accuracy: Annotated[float, Field(strict=True, ge=0, allow_inf_nan=False)]
    is_mock: Annotated[bool, Field(strict=True)]


class SentBatch(_Discreet):
    """Le corps d'un lot : les champs de ``Batch``."""

    id: uuid.UUID
    sent_at: PhoneTime
    points: Annotated[list[SentPoint], Field(min_length=1, max_length=MAX_POINTS)]


class CaptureView(BaseModel):
    """Une tuile prise : son index H3 en hexadécimal, et l'heure du passage."""

    cell: str
    captured_at: datetime


class BatchView(BaseModel):
    """Ce qu'un lot a pris, puis les tuiles et les points du joueur après lui."""

    captures: list[CaptureView]
    trop_rapide: bool
    tuiles: int
    score: int


@router.post("/positions")
async def send_batch(
    body: SentBatch, request: Request, session: Session, account: BatchSender
) -> BatchView:
    """Applique un lot de positions à la partie active du joueur. Un réessai du même ``id`` rend la
    même réponse, sans rien rejouer."""
    received_at = request.app.state.clock()
    batch = Batch(body.id, body.sent_at, [Point(**dict(point)) for point in body.points])
    max_accuracy = request.app.state.settings.capture_max_accuracy_meters
    try:
        applied = await apply_batch(session, account.id, batch, received_at, max_accuracy)
    except NoActiveGame:
        raise HTTPException(status.HTTP_409_CONFLICT, {"code": "aucune_partie_active"}) from None
    try:
        await session.commit()
    finally:
        # Même interrompu, le commit a pu aboutir ; un réveil de trop est sans effet.
        if applied.captured_in is not None:
            request.app.state.broadcaster.wake(applied.captured_in)
    if applied.many_captures_in is not None:
        alert_many_captures(applied.many_captures_in)
    return BatchView(**applied.outcome)
