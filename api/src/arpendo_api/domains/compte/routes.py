"""Les routes du compte (ADR ``backend-09``, décision 4) : la connexion — le nonce, puis le jeton
Google —, la session — la rafraîchir, la fermer —, le compte d'un jeton d'accès, son pseudo — le
choisir, en vérifier la disponibilité —, sa lecture de l'avertissement, et sa suppression, depuis
l'app ou depuis le web."""

import math
import uuid
from datetime import datetime
from typing import Annotated

import structlog
from fastapi import APIRouter, Depends, HTTPException, Request, status
from pydantic import BaseModel
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.rate_limit import (
    HOUR_SECONDS,
    MINUTE_SECONDS,
    RateLimited,
    limit_per_account,
)
from arpendo_api.core.sentry import capture_alert
from arpendo_api.core.settings import Settings
from arpendo_api.db.session import Session
from arpendo_api.domains.compte.avertissement import mark_safety_warning_read
from arpendo_api.domains.compte.dependencies import (
    CurrentAccount,
    PlayerAccount,
    access_refused,
    rate_limited_account,
    session_refused,
)
from arpendo_api.domains.compte.google import GoogleUnavailable, InvalidIdToken, verify_id_token
from arpendo_api.domains.compte.models import Account
from arpendo_api.domains.compte.nonces import NONCE_TTL_SECONDS, NonceStore, NonceStoreFull
from arpendo_api.domains.compte.pseudo import PseudoRefused, check_availability, choose_pseudo
from arpendo_api.domains.compte.sessions import (
    AccountBanned,
    SessionRefused,
    close_session,
    open_session,
    refresh_session,
)
from arpendo_api.domains.compte.suppression import delete_account, delete_google_account
from arpendo_api.domains.compte.tokens import issue_access_token
from arpendo_api.domains.partie.participation import active_game

router = APIRouter()

log = structlog.get_logger(__name__)

REFRESHES_PER_TOKEN_LIFETIME = 5
"""Le débit du rafraîchissement : cinq fois le rythme d'un rafraîchissement par durée de vie d'un
jeton d'accès, par heure et par compte (ADR ``backend-09``, décision 2)."""

PSEUDO_CHOICES_PER_HOUR = 20
AVAILABILITY_CHECKS_PER_MINUTE = 30
"""Les débits par compte du pseudo (ADR ``backend-09``, décision 4) : son choix, et la vérification
de sa disponibilité — 400 ms après la dernière frappe (spec UX §4.1)."""

PSEUDO_REFUSALS = {
    "pseudo_format": status.HTTP_422_UNPROCESSABLE_CONTENT,
    "pseudo_refuse": status.HTTP_422_UNPROCESSABLE_CONTENT,
    "pseudo_deja_choisi": status.HTTP_409_CONFLICT,
    "pseudo_indisponible": status.HTTP_409_CONFLICT,
}
"""Le statut de chaque refus d'un pseudo (ADR ``backend-09``, décision 4)."""

PseudoChooser = Annotated[
    Account, Depends(rate_limited_account("pseudo", PSEUDO_CHOICES_PER_HOUR, HOUR_SECONDS))
]
"""Le compte du jeton d'accès, compté sur le débit du choix de son pseudo."""

PseudoChecker = Annotated[
    Account,
    Depends(rate_limited_account("disponibilite", AVAILABILITY_CHECKS_PER_MINUTE, MINUTE_SECONDS)),
]
"""Le compte du jeton d'accès, compté sur le débit de la vérification de disponibilité."""


class Nonce(BaseModel):
    nonce: str
    expires_in: int


class GoogleIdToken(BaseModel):
    """Le corps de la connexion et de la suppression web : le jeton d'identité signé par Google."""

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


class PseudoChoice(BaseModel):
    pseudo: str


class Availability(BaseModel):
    disponible: bool
    motif: str | None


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
    allowed = REFRESHES_PER_TOKEN_LIFETIME * HOUR_SECONDS
    return math.ceil(allowed / settings.auth_access_token_ttl_seconds)


@router.post("/auth/nonce")
async def issue_nonce(request: Request) -> Nonce:
    """Émet le nonce que le jeton Google devra porter. Magasin plein : le 429 du limiteur."""
    nonces: NonceStore = request.app.state.nonces
    try:
        return Nonce(nonce=nonces.issue(), expires_in=NONCE_TTL_SECONDS)
    except NonceStoreFull as full:
        raise RateLimited(full.retry_after) from None


async def _google_sub(id_token: str, request: Request) -> str:
    """Le ``sub`` d'un jeton d'identité Google vérifié, son nonce consommé (ADR ``backend-08``).

    **Une seule erreur pour un jeton refusé**, ``401 id_token_invalide`` : la raison va au journal
    du serveur, jamais le jeton (décision 3). Une panne des clés de Google n'est pas un jeton
    refusé : ``503 google_injoignable``, le nonce intact.
    """
    state = request.app.state
    settings: Settings = state.settings
    try:
        return await verify_id_token(
            id_token, state.google_keys, settings.google_web_client_id, state.nonces
        )
    except InvalidIdToken as refused:
        log.info("auth.id_token_refuse", raison=refused.reason)
        raise HTTPException(status.HTTP_401_UNAUTHORIZED, {"code": "id_token_invalide"}) from None
    except GoogleUnavailable as outage:
        log.warning("auth.google_injoignable", raison=outage.reason)
        raise HTTPException(
            status.HTTP_503_SERVICE_UNAVAILABLE, {"code": "google_injoignable"}
        ) from None


@router.post("/auth/google")
async def sign_in_with_google(body: GoogleIdToken, request: Request, session: Session) -> SignedIn:
    """Vérifie le jeton d'identité (``_google_sub``), ouvre la session, et rend ses deux jetons.

    Un compte ``banned`` reçoit ``403 compte_banni``, sans session. La première connexion crée le
    compte, sans pseudo.
    """
    sub = await _google_sub(body.id_token, request)
    state = request.app.state
    settings: Settings = state.settings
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


async def _report_session_lost_in_game(
    request: Request, session: AsyncSession, refused: SessionRefused, now: datetime
) -> None:
    """Prévient Sentry qu'un joueur en partie perd sa session sans s'être déconnecté (ADR
    ``backend-09``, décision 6) : la raison seule, ni compte, ni session, ni jeton.

    Une fois par heure et par compte : l'alerte échappe à l'échantillonnage, et un jeton refusé
    qu'on rejoue viderait le quota de Sentry.
    """
    if refused.account_id is None or refused.reason == "revoquee:logout":
        return
    account_id = uuid.UUID(refused.account_id)
    if await active_game(session, account_id, now) is None:
        return
    try:
        limit_per_account(request, "session_perdue", account_id, 1, HOUR_SECONDS)
    except RateLimited:
        return
    capture_alert(
        "session-perdue-en-partie",
        f"session perdue en partie : {refused.reason}",
        level="warning",
    )


@router.post("/auth/refresh")
async def refresh(body: HeldSession, request: Request, session: Session) -> AccessToken:
    """Rafraîchit la session de ce jeton et rend un jeton d'accès neuf.

    Chaque refus écrit la ligne ``auth.refresh_refuse`` — sa raison, la session et le compte quand
    ils sont connus, jamais le jeton (ADR ``backend-09``, décision 6) — et
    ``_report_session_lost_in_game`` prévient Sentry si le joueur était en partie. Le débit par
    compte se compte ici, sur le seul chemin qui émet un jeton : un refus ne l'entame pas, et un 429
    ne rafraîchit rien — la session n'est pas commise.
    """
    state = request.app.state
    settings: Settings = state.settings
    now = state.clock()
    try:
        held = await refresh_session(
            session, body.refresh_token, now, settings.auth_refresh_idle_seconds
        )
    except SessionRefused as refused:
        # Avant la ligne de journal : Sentry la joindrait à l'événement, avec le compte et la
        # session qu'elle nomme.
        await _report_session_lost_in_game(request, session, refused, now)
        log.info(
            "auth.refresh_refuse",
            raison=refused.reason,
            session_id=refused.session_id,
            account_id=refused.account_id,
        )
        raise session_refused(refused) from None
    limit_per_account(request, "refresh", held.account_id, _refresh_quota(settings), HOUR_SECONDS)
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


@router.put("/compte/pseudo")
async def choose_account_pseudo(
    body: PseudoChoice, request: Request, session: Session, account: PseudoChooser
) -> PseudoChoice:
    """Pose le pseudo du compte, une fois : le refus ne dit jamais l'entrée du filtre en cause,
    seulement son code (spec UX §4.1). Le compte supprimé entre-temps rend le refus que la
    dépendance aurait rendu une requête plus tard."""
    try:
        await choose_pseudo(session, account.id, body.pseudo, request.app.state.profanities)
    except PseudoRefused as refused:
        raise HTTPException(PSEUDO_REFUSALS[refused.code], {"code": refused.code}) from None
    except SessionRefused as refused:
        raise access_refused(refused) from None
    await session.commit()
    return body


@router.get("/compte/pseudo/disponibilite")
async def check_pseudo_availability(
    pseudo: str, request: Request, session: Session, _: PseudoChecker
) -> Availability:
    """Dit si ce pseudo se choisirait, sans rien réserver : ``motif`` porte le code que rendrait
    ``PUT /v1/compte/pseudo``, ``null`` s'il est disponible."""
    try:
        await check_availability(session, pseudo, request.app.state.profanities)
    except PseudoRefused as refused:
        return Availability(disponible=False, motif=refused.code)
    return Availability(disponible=True, motif=None)


@router.put("/compte/avertissement", status_code=status.HTTP_204_NO_CONTENT)
async def read_safety_warning(request: Request, session: Session, account: PlayerAccount) -> None:
    """Le joueur a lu l'avertissement « Joue prudemment » : la première date reste."""
    try:
        await mark_safety_warning_read(session, account.id, request.app.state.clock())
    except SessionRefused as refused:
        raise access_refused(refused) from None
    await session.commit()


@router.delete("/compte", status_code=status.HTTP_204_NO_CONTENT)
async def delete_own_account(request: Request, session: Session, account: CurrentAccount) -> None:
    """Supprime le compte du jeton d'accès, de l'app (ADR ``backend-10``, décision 6)."""
    await delete_account(session, account.id, request.app.state.clock())
    await session.commit()


@router.post("/compte/suppression-web", status_code=status.HTTP_204_NO_CONTENT)
async def delete_account_from_web(body: GoogleIdToken, request: Request, session: Session) -> None:
    """Supprime le compte du jeton Google, depuis la page web (ADR ``backend-10``, décision 7) :
    le même vérificateur que la connexion, puis le même service que l'app. Elle ignore
    ``banned`` ; aucun compte lié à ce ``sub`` : ``404 aucun_compte``."""
    sub = await _google_sub(body.id_token, request)
    if not await delete_google_account(session, sub, request.app.state.clock()):
        raise HTTPException(status.HTTP_404_NOT_FOUND, {"code": "aucun_compte"})
    await session.commit()
