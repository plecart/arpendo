"""Les routes de la connexion (ADR ``backend-09``, décision 4) : le nonce, puis le jeton Google."""

import uuid

import structlog
from fastapi import APIRouter, HTTPException, Request, status
from pydantic import BaseModel
from starlette.responses import JSONResponse

from arpendo_api.core.rate_limit import too_many_requests
from arpendo_api.core.settings import Settings
from arpendo_api.db.session import Session
from arpendo_api.domains.compte.google import InvalidIdToken, verify_id_token
from arpendo_api.domains.compte.nonces import NONCE_TTL_SECONDS, NonceStore, NonceStoreFull
from arpendo_api.domains.compte.sessions import AccountBanned, open_session
from arpendo_api.domains.compte.tokens import issue_access_token

router = APIRouter(prefix="/auth")

log = structlog.get_logger(__name__)


class Nonce(BaseModel):
    nonce: str
    expires_in: int


class GoogleSignIn(BaseModel):
    id_token: str


class AccountView(BaseModel):
    id: uuid.UUID
    pseudo: str | None


class SignedIn(BaseModel):
    access_token: str
    expires_in: int
    refresh_token: str
    account: AccountView


@router.post("/nonce", response_model=Nonce)
async def issue_nonce(request: Request) -> Nonce | JSONResponse:
    """Émet le nonce que le jeton Google devra porter. Magasin plein : 429, comme le limiteur."""
    nonces: NonceStore = request.app.state.nonces
    try:
        return Nonce(nonce=nonces.issue(), expires_in=NONCE_TTL_SECONDS)
    except NonceStoreFull as full:
        return too_many_requests(full.retry_after)


@router.post("/google")
async def sign_in_with_google(body: GoogleSignIn, request: Request, session: Session) -> SignedIn:
    """Vérifie le jeton d'identité, ouvre la session, et rend ses deux jetons.

    **Une seule erreur pour un jeton refusé**, ``401 id_token_invalide`` : la raison va au journal
    du serveur, jamais le jeton (ADR ``backend-08``, décision 3). Un compte ``banned`` reçoit
    ``403 compte_banni``, sans session. La première connexion crée le compte, sans pseudo.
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

    now = state.clock()
    try:
        opened = await open_session(session, sub, now)
    except AccountBanned:
        raise HTTPException(status.HTTP_403_FORBIDDEN, {"code": "compte_banni"}) from None
    await session.commit()

    ttl = settings.auth_access_token_ttl_seconds
    access_token = issue_access_token(
        settings.auth_access_token_key.get_secret_value(),
        opened.account_id,
        opened.session_id,
        now,
        ttl,
    )
    return SignedIn(
        access_token=access_token,
        expires_in=ttl,
        refresh_token=opened.refresh_token,
        account=AccountView(id=opened.account_id, pseudo=opened.pseudo),
    )
