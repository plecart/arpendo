"""Limitation du débit : une table de dimensions, un compteur par clé, un refus au-delà."""

import uuid
from collections.abc import Callable
from typing import NamedTuple

from fastapi import Request, status
from starlette.responses import JSONResponse
from starlette.types import ASGIApp, Receive, Scope, Send

from arpendo_api.core.errors import error_response
from arpendo_api.core.fixed_window import FixedWindowCounter
from arpendo_api.core.settings import Settings

MINUTE_SECONDS = 60
HOUR_SECONDS = 3600
"""Une minute et une heure, en secondes : les fenêtres des débits par compte."""


class Dimension(NamedTuple):
    """Un axe de limitation : de qui on compte les requêtes, combien, et sur quelle durée.

    Les deux bornes sont des **fonctions des réglages** plutôt que des entiers : la table est
    construite à l'import, les réglages n'existent qu'à la construction de l'application, et
    recopier une valeur au démarrage ferait diverger la table de la configuration réelle.

    Attributs :
        key: ce qui identifie l'appelant sur cet axe, tiré de la requête. ``None`` signifie que
            l'axe ne s'applique pas à cette requête — elle passe alors sans être comptée, ce qui
            est le cas de l'axe ``sign_in`` hors des routes de connexion.
        quota: le nombre de requêtes autorisées par fenêtre.
        window: la durée de la fenêtre, en secondes.
    """

    key: Callable[[Request], str | None]
    quota: Callable[[Settings], int]
    window: Callable[[Settings], int]


def _client_ip(request: Request) -> str | None:
    """L'adresse du pair telle que le serveur la voit — jamais un en-tête lu ici.

    Quand un proxy de confiance est déclaré (``FORWARDED_ALLOW_IPS``), c'est le
    ``ProxyHeadersMiddleware`` d'uvicorn qui a déjà remplacé cette adresse par celle que porte
    ``X-Forwarded-For``. Il est actif par défaut, et lui seul décide à qui l'on croit : analyser
    l'en-tête ici dupliquerait cette décision, avec le risque qu'un jour les deux divergent.

    Rend ``None`` quand le serveur n'expose pas de pair, ce qu'un transport de test ou une socket
    Unix peuvent faire : la requête n'est alors comptée sur aucune adresse.
    """
    return request.client.host if request.client else None


SIGN_IN_PATHS = frozenset({"/v1/auth/nonce", "/v1/auth/google", "/v1/compte/suppression-web"})
"""Les routes anonymes qui présentent un jeton Google, ou en préparent un — la connexion et la
suppression web —, limitées par adresse **et par route**."""

SIGN_IN_QUOTA = 20
SIGN_IN_WINDOW_SECONDS = 60
"""« 20/min par IP » sur chacune de ces routes (ADR ``backend-09``, décision 4) : des constantes de
l'ADR, pas des réglages — rien ne les fait varier d'un environnement à l'autre."""


def _sign_in_route(request: Request) -> str | None:
    """L'adresse et la route, sur une route de connexion ; ``None`` partout ailleurs."""
    ip = _client_ip(request)
    if ip is None or request.url.path not in SIGN_IN_PATHS:
        return None
    return f"{request.url.path}:{ip}"


DIMENSIONS: dict[str, Dimension] = {
    "ip": Dimension(
        key=_client_ip,
        quota=lambda settings: settings.rate_limit_ip_requests,
        window=lambda settings: settings.rate_limit_ip_window_seconds,
    ),
    "sign_in": Dimension(
        key=_sign_in_route,
        quota=lambda _: SIGN_IN_QUOTA,
        window=lambda _: SIGN_IN_WINDOW_SECONDS,
    ),
}
"""Les axes sur lesquels une requête est comptée, sous le nom qui préfixe leur clé de compteur.

**Ajouter un axe, c'est ajouter une entrée ici** — le middleware ne les connaît pas et ne change
pas. Une limite par route s'écrit par une fonction de clé qui rend ``None`` ailleurs : c'est
``sign_in``. Les débits « par compte » ne vivent pas ici : ils se posent après l'authentification,
par ``limit_per_account`` (ADR ``backend-09``, décision 4, « Où se comptent les débits »).
"""


def _first_exceeded(request: Request) -> int | None:
    """Compte la requête sur chaque axe et rend le délai du **premier** dépassé.

    Le parcours s'arrête au premier refus : les axes suivants ne sont pas comptés, puisque la
    requête ne sera pas servie de toute façon. Un axe dont la clé est ``None`` ne s'applique pas
    à cette requête et la laisse passer sans compteur. Chaque axe compte sous
    ``<dimension>:<clé>`` — ``ip:203.0.113.7`` —, si bien que deux axes ne se mêlent jamais.

    Args:
        request: la requête en cours, d'où chaque axe tire sa clé, et dont l'application porte
            le compteur et les réglages.

    Returns:
        Les secondes à attendre si un axe est dépassé, ``None`` si la requête passe sur tous.
    """
    counter: FixedWindowCounter = request.app.state.rate_counter
    settings: Settings = request.app.state.settings

    for name, dimension in DIMENSIONS.items():
        key = dimension.key(request)
        if key is None:
            continue
        delay = counter.hit(f"{name}:{key}", dimension.quota(settings), dimension.window(settings))
        if delay is not None:
            return delay
    return None


def _too_many_requests(delay: int) -> JSONResponse:
    """La réponse **429** de toute l'api, le délai dans ``Retry-After``.

    Le corps a la forme d'erreur de l'ADR ``backend-09`` (décision 4), ``{"detail": {"code":
    "trop_de_requetes"}}``, pour qu'un client n'ait pas deux formats d'erreur à connaître selon
    qui le refuse : le limiteur, ou ``RateLimited`` derrière lui.
    """
    return error_response(
        status.HTTP_429_TOO_MANY_REQUESTS, "trop_de_requetes", {"Retry-After": str(delay)}
    )


class RateLimited(Exception):
    """Un 429 derrière le middleware : un débit par compte dépassé, dans une route ou une
    dépendance de route, ou une ressource pleine — le magasin de nonces.

    ``create_app`` le rend par ``rate_limited`` : une dépendance ne peut que lever, et la réponse
    reste celle de ``_too_many_requests``.
    """

    def __init__(self, retry_after: int) -> None:
        super().__init__(retry_after)
        self.retry_after = retry_after


async def rate_limited(_: Request, refused: RateLimited) -> JSONResponse:
    """Le gestionnaire de ``RateLimited`` : le 429 de toute l'api."""
    return _too_many_requests(refused.retry_after)


def _account_key(action: str, account_id: uuid.UUID) -> str:
    return f"account:{action}:{account_id}"


def limit_per_account(
    request: Request, action: str, account_id: uuid.UUID, quota: int, window: int
) -> None:
    """Compte un passage de ce compte sur cette action ; au-delà du quota, lève ``RateLimited``.

    Les débits « par compte » de l'ADR ``backend-09`` (décision 4, « Où se comptent les débits ») :
    appelée une fois le compte connu — par une dépendance de route après l'authentification, ou par
    la route : le rafraîchissement, qui ne le connaît qu'après avoir lu la session, les codes de
    partie, dont les seuls inconnus comptent (``refund_per_account``), l'état et l'activité d'une
    partie. Sur le compteur de l'application, sous ``account:<action>:<compte>`` : deux actions ne
    se mêlent pas, ni avec les axes du middleware.

    Args:
        request: la requête, dont l'application porte le compteur.
        action: ce qui est compté — ``refresh``, ``pseudo``, ``disponibilite``, ``map_token``,
            ``code_inconnu``, ``session_perdue``, ``positions``, ``etat``, ``activite``, ``flux``.
        account_id: le compte.
        quota: le nombre de passages autorisés par fenêtre.
        window: la durée de la fenêtre, en secondes.

    Raises:
        RateLimited: au-delà du quota, avec les secondes jusqu'à la clôture de la fenêtre.
    """
    counter: FixedWindowCounter = request.app.state.rate_counter
    delay = counter.hit(_account_key(action, account_id), quota, window)
    if delay is not None:
        raise RateLimited(delay)


def refund_per_account(request: Request, action: str, account_id: uuid.UUID) -> None:
    """Rend à ce compte un passage que ``limit_per_account`` a accepté sur cette action : pour un
    débit qui ne compte que certaines issues, connues après coup."""
    counter: FixedWindowCounter = request.app.state.rate_counter
    counter.refund(_account_key(action, account_id))


class RateLimitMiddleware:
    """Compte chaque requête sur tous les axes de ``DIMENSIONS``, et refuse au premier dépassé.

    Middleware ASGI **pur**, et non un ``BaseHTTPMiddleware`` : ce dernier tamponne la réponse
    entière avant de la transmettre, ce qui retiendrait indéfiniment le flux SSE dont l'écran Jeu
    se sert. Il ne détient aucun état : le compteur et les réglages sont ceux de l'application
    traversée, donc deux applications de test ne partagent jamais un compteur.

    La classe ne porte que la plomberie ASGI — filtrer, demander, transmettre ou refuser. La
    politique est dans ``_first_exceeded``, la réponse dans ``_too_many_requests`` : trois raisons
    de changer, trois endroits.
    """

    def __init__(self, app: ASGIApp) -> None:
        self.app = app

    async def __call__(self, scope: Scope, receive: Receive, send: Send) -> None:
        """Laisse passer tout ce qui n'est pas une requête HTTP, compte le reste.

        Le cycle de vie (``lifespan``) traverse la pile de middlewares comme une requête : sans
        cette sortie, il chercherait un compteur et des réglages sur un scope qui n'en a pas.
        """
        if scope["type"] != "http":
            return await self.app(scope, receive, send)

        delay = _first_exceeded(Request(scope))
        if delay is not None:
            return await _too_many_requests(delay)(scope, receive, send)

        return await self.app(scope, receive, send)
