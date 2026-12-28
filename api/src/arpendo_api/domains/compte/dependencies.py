"""Le contrat HTTP des sessions (ADR ``backend-09``, décision 4) : la réponse d'une session
refusée — sur une route à jeton d'accès, avec le défi ``Bearer`` d'un 401 —, la dépendance des
routes à jeton d'accès, celle des routes de jeu, et le débit par compte."""

from collections.abc import Awaitable, Callable
from typing import Annotated

from fastapi import Depends, HTTPException, Request, status
from fastapi.security import HTTPAuthorizationCredentials, HTTPBearer

from arpendo_api.core.rate_limit import limit_per_account
from arpendo_api.core.settings import Settings
from arpendo_api.db.session import Session
from arpendo_api.domains.compte.models import Account
from arpendo_api.domains.compte.sessions import SessionRefused, authenticate
from arpendo_api.domains.compte.tokens import (
    AccessClaims,
    InvalidAccessToken,
    verify_access_token,
)

SESSION_REFUSALS: dict[str, tuple[int, str]] = {
    "inconnue": (status.HTTP_401_UNAUTHORIZED, "session_inconnue"),
    "revoquee:replaced": (status.HTTP_401_UNAUTHORIZED, "session_remplacee"),
    "revoquee:logout": (status.HTTP_401_UNAUTHORIZED, "session_fermee"),
    "expiree": (status.HTTP_401_UNAUTHORIZED, "session_expiree"),
    "banni": (status.HTTP_403_FORBIDDEN, "compte_banni"),
}
"""Chaque raison d'un refus de session, et la réponse qui la porte — au rafraîchissement comme
sur une route à jeton d'accès."""


def session_refused(refused: SessionRefused) -> HTTPException:
    """La réponse d'une session refusée : son statut, et son code dans ``detail``."""
    status_code, code = SESSION_REFUSALS[refused.reason]
    return HTTPException(status_code, {"code": code})


_BEARER_CHALLENGE = {"WWW-Authenticate": "Bearer"}
"""Le défi d'un 401 sur une route à jeton d'accès (RFC 6750, §3) : un en-tête de plus, le statut et
le corps inchangés. Le rafraîchissement, dont le jeton voyage dans le corps, n'en porte pas."""


def access_refused(refused: SessionRefused) -> HTTPException:
    """Le refus d'une session sur une route à jeton d'accès : celui du rafraîchissement, et le défi
    ``Bearer`` s'il est un 401."""
    refusal = session_refused(refused)
    if refusal.status_code == status.HTTP_401_UNAUTHORIZED:
        refusal.headers = _BEARER_CHALLENGE
    return refusal


_bearer = HTTPBearer(auto_error=False)
"""L'en-tête ``Authorization: Bearer`` : ``None`` s'il manque, s'il est vide ou d'un autre schéma
(``fastapi/security/http.py``, ``HTTPBearer.__call__``) — un jeton invalide pour la dépendance."""


def _invalid_token() -> HTTPException:
    return HTTPException(
        status.HTTP_401_UNAUTHORIZED, {"code": "jeton_invalide"}, headers=_BEARER_CHALLENGE
    )


async def access_claims(
    request: Request,
    credentials: Annotated[HTTPAuthorizationCredentials | None, Depends(_bearer)],
) -> AccessClaims:
    """Les revendications du jeton d'accès de la requête, sans lire sa session : ``current_account``
    en dépend, et reste le seul contrôle d'accès."""
    settings: Settings = request.app.state.settings
    try:
        if credentials is None:
            raise InvalidAccessToken
        return verify_access_token(
            credentials.credentials, settings.auth_access_token_key.get_secret_value()
        )
    except InvalidAccessToken:
        raise _invalid_token() from None


Claims = Annotated[AccessClaims, Depends(access_claims)]


async def current_account(request: Request, session: Session, claims: Claims) -> Account:
    """Le compte d'une requête à jeton d'accès (ADR ``backend-09``, décisions 1 et 4).

    Le jeton d'abord — en-tête, signature, algorithme, revendications, expiration : ``401
    jeton_invalide`` —, puis sa session et son compte, lus ensemble en une requête : ``401
    session_*``, puis ``403 compte_banni``. Révocation et bannissement prennent donc effet dès la
    requête suivante. Chaque 401 porte le défi ``WWW-Authenticate: Bearer``.
    """
    settings: Settings = request.app.state.settings
    try:
        return await authenticate(
            session, claims, request.app.state.clock(), settings.auth_refresh_idle_seconds
        )
    except InvalidAccessToken:
        raise _invalid_token() from None
    except SessionRefused as refused:
        raise access_refused(refused) from None


CurrentAccount = Annotated[Account, Depends(current_account)]
"""Le paramètre d'une route à jeton d'accès : ``async def route(account: CurrentAccount)``."""


async def player_account(account: CurrentAccount) -> Account:
    """Le compte d'une route de jeu, qui a choisi son pseudo : ``403 pseudo_requis`` sinon (ADR
    ``backend-09``, décision 4)."""
    if account.pseudo is None:
        raise HTTPException(status.HTTP_403_FORBIDDEN, {"code": "pseudo_requis"})
    return account


PlayerAccount = Annotated[Account, Depends(player_account)]
"""Le paramètre d'une route de jeu, à la place de ``CurrentAccount``."""


def rate_limited_account(
    action: str, quota: int, window: int
) -> Callable[[Request, Account], Awaitable[Account]]:
    """La dépendance d'une route à jeton d'accès dont le débit se compte par compte (ADR
    ``backend-09``, décision 4, « Où se comptent les débits ») : le compte, une fois compté sur
    ``action`` par ``limit_per_account`` — au-delà de ``quota`` par ``window`` secondes, ``429``.

    S'emploie à la place de ``CurrentAccount`` ::

        account: Annotated[Account, Depends(rate_limited_account("pseudo", 20, 3600))]
    """

    async def counted(request: Request, account: CurrentAccount) -> Account:
        limit_per_account(request, action, account.id, quota, window)
        return account

    return counted
