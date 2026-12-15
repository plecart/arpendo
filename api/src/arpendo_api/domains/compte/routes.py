"""Les routes du compte (ADR ``backend-09``, décision 4) : la connexion — le nonce, puis le jeton
Google —, la session — la rafraîchir, la fermer —, et le compte d'un jeton d'accès."""

import math
import uuid
from datetime import datetime

import structlog
from fastapi import APIRouter, HTTPException, Request, status
from pydantic import BaseModel
from starlette.responses import JSONResponse

from arpendo_api.core.rate_limit import limit_per_account, too_many_requests
from arpendo_api.core.settings import Settings
from arpendo_api.db.session import Session
from arpendo_api.domains.compte.dependencies import CurrentAccount, session_refused
from arpendo_api.domains.compte.google import GoogleUnavailable, InvalidIdToken, verify_id_token
from arpendo_api.domains.compte.nonces import NONCE_TTL_SECONDS, NonceStore, NonceStoreFull
from arpendo_api.domains.compte.sessions import (
    AccountBanned,
    SessionRefused,
    close_session,
    open_session,
    refresh_session,
)
from arpendo_api.domains.compte.tokens import issue_access_token

router = APIRouter()

log = structlog.get_logger(__name__)

REFRESHES_PER_TOKEN_LIFETIME = 5
REFRESH_WINDOW_SECONDS = 3600
"""Le débit du rafraîchissement : cinq fois le rythme d'un rafraîchissement par durée de vie d'un
jeton d'accès, par heure et par compte (ADR ``backend-09``, décision 2)."""


class Nonce(BaseModel):
    nonce: str
    expires_in: int


class GoogleSignIn(BaseModel):
    id_token: str


class HeldSession(BaseModel):
    """Le corps du rafraîchissement et de la déconnexion : le jeton qui tient la session."""

    refresh_token: str


class AccountView(BaseModel):
    id: uuid.UUID
    pseudo: str | None


class AccessToken(BaseModel):
    access_token: str
    expires_in: int


class SignedIn(AccessToken):
    refresh_token: str
    account: AccountView


def _access_token(
    settings: Settings, account_id: uuid.UUID, session_id: uuid.UUID, now: datetime
) -> AccessToken:
    """Un jeton d'accès de cette session, et sa durée de vie."""
    ttl = settings.auth_access_token_ttl_seconds
    key = settings.auth_access_token_key.get_secret_value()
    return AccessToken(
        access_token=issue_access_token(key, account_id, session_id, now, ttl), expires_in=ttl
    )


def _refresh_quota(settings: Settings) -> int:
    """5 × 3 600 / ``AUTH_ACCESS_TOKEN_TTL_SECONDS`` : 20 à 15 min, 300 pendant l'essai à jetons
    d'une minute ; arrondi au-dessus, pour qu'aucune durée de vie ne le rende nul."""
    allowed = REFRESHES_PER_TOKEN_LIFETIME * REFRESH_WINDOW_SECONDS
    return math.ceil(allowed / settings.auth_access_token_ttl_seconds)


@router.post("/auth/nonce", response_model=Nonce)
async def issue_nonce(request: Request) -> Nonce | JSONResponse:
    """Émet le nonce que le jeton Google devra porter. Magasin plein : 429, comme le limiteur."""
    nonces: NonceStore = request.app.state.nonces
    try:
        return Nonce(nonce=nonces.issue(), expires_in=NONCE_TTL_SECONDS)
    except NonceStoreFull as full:
        return too_many_requests(full.retry_after)


@router.post("/auth/google")
async def sign_in_with_google(body: GoogleSignIn, request: Request, session: Session) -> SignedIn:
    """Vérifie le jeton d'identité, ouvre la session, et rend ses deux jetons.

    **Une seule erreur pour un jeton refusé**, ``401 id_token_invalide`` : la raison va au journal
    du serveur, jamais le jeton (ADR ``backend-08``, décision 3). Une panne des clés de Google
    n'est pas un jeton refusé : ``503 google_injoignable``, le nonce intact. Un compte ``banned``
    reçoit ``403 compte_banni``, sans session. La première connexion crée le compte, sans pseudo.
    """
    state = request.app.state
    settings: Settings = state.settings
    try:
        sub = await verify_id_token(
            body.id_token, state.google_keys, settings.google_web_client_id, state.nonces
        )
    except InvalidIdToken as refused:
        log.info("auth.id_token_refuse", raison=refused.reason)
        raise HTTPException(status.HTTP_401_UNAUTHORIZED, {"code": "id_token_invalide"}) from None
    except GoogleUnavailable as outage:
        log.warning("auth.google_injoignable", raison=outage.reason)
        raise HTTPException(
            status.HTTP_503_SERVICE_UNAVAILABLE, {"code": "google_injoignable"}
        ) from None

    now = state.clock()
    try:
        opened = await open_session(session, sub, now)
    except AccountBanned:
        raise HTTPException(status.HTTP_403_FORBIDDEN, {"code": "compte_banni"}) from None
    await session.commit()

    access = _access_token(settings, opened.account_id, opened.session_id, now)
    return SignedIn(
        **access.model_dump(),
        refresh_token=opened.refresh_token,
        account=AccountView(id=opened.account_id, pseudo=opened.pseudo),
    )


@router.post("/auth/refresh")
async def refresh(body: HeldSession, request: Request, session: Session) -> AccessToken:
    """Rafraîchit la session de ce jeton et rend un jeton d'accès neuf.

    Chaque refus écrit la ligne ``auth.refresh_refuse`` — sa raison, la session et le compte quand
    ils sont connus, jamais le jeton (ADR ``backend-09``, décision 6). Le débit par compte se
    compte ici, sur le seul chemin qui émet un jeton : un refus ne l'entame pas, et un 429 ne
    rafraîchit rien — la session n'est pas commise.
    """
    state = request.app.state
    settings: Settings = state.settings
    now = state.clock()
    try:
        held = await refresh_session(
            session, body.refresh_token, now, settings.auth_refresh_idle_seconds
        )
    except SessionRefused as refused:
        log.info(
            "auth.refresh_refuse",
            raison=refused.reason,
            session_id=refused.session_id,
            account_id=refused.account_id,
        )
        raise session_refused(refused) from None
    limit_per_account(
        request, "refresh", held.account_id, _refresh_quota(settings), REFRESH_WINDOW_SECONDS
    )
    await session.commit()
    return _access_token(settings, held.account_id, held.id, now)


@router.post("/auth/logout", status_code=status.HTTP_204_NO_CONTENT)
async def logout(body: HeldSession, request: Request, session: Session) -> None:
    """Ferme la session de ce jeton : 204, toujours, même pour un jeton inconnu (décision 4)."""
    await close_session(session, body.refresh_token, request.app.state.clock())
    await session.commit()


@router.get("/compte")
async def read_account(account: CurrentAccount) -> AccountView:
    """Le compte du jeton d'accès : son identifiant, et son pseudo — ``null`` avant son choix."""
    return AccountView(id=account.id, pseudo=account.pseudo)
