"""La route du jeton Mapbox temporaire (#80) : ``GET /v1/map-token``, montée sous ``/v1``.

Le seul module de ``core`` à importer un domaine (``tests/test_frontiere_core.py``) : la route est
authentifiée, et le compte, sa session et son débit vivent dans ``domains/compte`` ; l'issue la
range pourtant au Socle technique, dans ``core``, à côté du cache qu'elle sert
(``core/mapbox.py``).
"""

from datetime import datetime
from typing import Annotated

import structlog
from fastapi import APIRouter, Depends, HTTPException, Request, status
from pydantic import BaseModel

from arpendo_api.core.mapbox import MapboxUnavailable, MapTokenCache
from arpendo_api.core.rate_limit import HOUR_SECONDS
from arpendo_api.domains.compte.dependencies import rate_limited_account
from arpendo_api.domains.compte.models import Account

router = APIRouter()

log = structlog.get_logger(__name__)

MAP_TOKENS_PER_HOUR = 10
"""Le débit par compte de la route, déclaré par elle (ADR ``backend-09``, décision 4, « Où se
comptent les débits ») ; sa valeur, le chiffre de l'étude 04, est une décision de #80 du 20
décembre 2026 : avec le cache, un client normal en demande 1 à 3 par heure."""

MapTokenRequester = Annotated[
    Account, Depends(rate_limited_account("map_token", MAP_TOKENS_PER_HOUR, HOUR_SECONDS))
]
"""Le compte du jeton d'accès, compté sur le débit du jeton Mapbox."""


class MapTokenView(BaseModel):
    token: str
    expires_at: datetime


@router.get("/map-token")
async def read_map_token(request: Request, account: MapTokenRequester) -> MapTokenView:
    """Le jeton Mapbox temporaire courant, et l'expiration que Mapbox lui a donnée.

    Toute erreur de la Tokens API rend ``503 mapbox_injoignable`` : le cache en a écrit la cause au
    journal, et n'a rien gardé. Un jeton servi, du cache compris, écrit le compte au journal : le
    jeton est commun à tous, c'est la seule trace de qui l'a eu (``documents/setup/mapbox.md`` §4).
    """
    cache: MapTokenCache = request.app.state.map_tokens
    try:
        current = await cache.current(request.app.state.clock())
    except MapboxUnavailable:
        raise HTTPException(
            status.HTTP_503_SERVICE_UNAVAILABLE, {"code": "mapbox_injoignable"}
        ) from None
    log.info("mapbox.jeton_servi", account_id=str(account.id))
    return MapTokenView(token=current.token, expires_at=current.expires_at)
