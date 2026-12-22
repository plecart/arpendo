"""Le contrôle de version du client : un seul seuil, publié par ``/version``, appliqué partout.

Le client porte son numéro de build — le ``versionCode`` Android — dans l'en-tête ``X-Client-Build``
de chaque requête. Sous ``client_build_min``, la requête reçoit **426**, quelle que soit la route
(cadrage §14.1, ADR ``backend-11``) ; sans l'en-tête, elle passe sans contrôle : c'est le cas des
sondes, de la vérification d'un déploiement et des routes relayées depuis ``arpendo.fr``.
"""

import re

from fastapi import APIRouter, Request, status
from pydantic import BaseModel
from starlette.responses import JSONResponse
from starlette.types import ASGIApp, Receive, Scope, Send

from arpendo_api.core.errors import error_response
from arpendo_api.core.settings import Settings

HEADER = "X-Client-Build"
"""L'en-tête qui porte le numéro de build du client."""

DIGITS = re.compile(r"[0-9]+")
"""Uniquement des chiffres ASCII, et au moins un.

Ni ``int()`` ni ``str.isdigit()`` ne disent cela : le premier accepte un signe, des soulignés, des
blancs autour et les chiffres d'autres écritures ; le second prend l'exposant ``²`` pour un
chiffre — et un en-tête décodé en latin-1 peut le porter.

Les blancs des **bords** n'arrivent pas jusqu'ici derrière le serveur HTTP, qui les retire de la
valeur (mesuré sur h11 0.16.0, le parseur d'uvicorn) : seul un blanc **intérieur** atteint ce motif
et donne 400. Un appel ASGI direct, sans serveur, peut encore porter un blanc de bord — refusé.
"""

router = APIRouter()


class PublishedVersion(BaseModel):
    """Ce que le serveur publie : le build minimal qu'il accepte, et le tag qu'il fait tourner.

    Attributs :
        min_build: le build en deçà duquel l'application est refusée — elle affiche alors un écran
            bloquant vers le magasin, sans retour ni fermeture (cadrage §14.1).
        version: le tag déployé (``v0.1.0``), ``dev`` sur le poste — ``Settings.arpendo_version``.
    """

    min_build: int
    version: str


@router.get("/version")
async def version(request: Request) -> PublishedVersion:
    """Publie le seuil en vigueur et le tag déployé, sans authentification.

    Elle précède la session, donc elle ne peut pas en exiger une. À la racine et non sous ``/v1``
    — le pourquoi est dans ``create_app``, avec la carte des routeurs. Elle reste lisible après le
    geste qui monte le seuil : c'est là qu'on vérifie qu'il a pris — et après un déploiement, que
    le tag levé est celui qui répond (#47).
    """
    settings: Settings = request.app.state.settings
    return PublishedVersion(min_build=settings.client_build_min, version=settings.arpendo_version)


def _below(build: str, minimum: int) -> bool:
    """Dit si un nombre écrit en chiffres ASCII, sans zéro de tête, est sous ``minimum``.

    Un nombre plus long que le seuil le dépasse forcément : il n'est donc jamais converti. C'est
    ce qui laisse passer un en-tête de plusieurs milliers de chiffres, là où ``int()`` refuse
    au-delà de 4 300 et ferait d'une requête servie une 500.
    """
    return len(build) <= len(str(minimum)) and int(build) < minimum


def _refusal(request: Request) -> JSONResponse | None:
    """La réponse qui refuse la requête, ou ``None`` si elle passe.

    **400** ``build_invalide`` si l'en-tête n'est pas fait uniquement de chiffres ASCII ou vaut
    moins de 1 — la numérotation des builds commence à 1 ; **426** ``mise_a_jour_requise`` s'il est
    sous le seuil. Un build égal au seuil passe. La forme d'erreur de toute l'api
    (``core/errors.py``).

    La 426 ne porte pas d'en-tête ``Upgrade``, et c'est un écart assumé à la RFC 9110 (§15.5.22),
    qui l'exige sur toute 426 pour nommer le protocole attendu : ici le protocole ne change pas, il
    n'y aurait rien à nommer. La 426 est la voie du contrôle de version que fixe le cadrage (§14.1).
    """
    value = request.headers.get(HEADER)
    if value is None:
        return None

    build = value.lstrip("0")
    if not DIGITS.fullmatch(value) or not build:
        return error_response(status.HTTP_400_BAD_REQUEST, "build_invalide")

    settings: Settings = request.app.state.settings
    if _below(build, settings.client_build_min):
        return error_response(status.HTTP_426_UPGRADE_REQUIRED, "mise_a_jour_requise")
    return None


class ClientBuildMiddleware:
    """Refuse toute requête dont l'en-tête ``X-Client-Build`` est mal formé ou sous le seuil.

    Middleware ASGI **pur**, comme le limiteur, et pour la même raison : un ``BaseHTTPMiddleware``
    tamponnerait la réponse entière et retiendrait le flux SSE. Il se place **à l'intérieur** du
    limiteur (``create_app``), pour qu'une rafale de 426 soit comptée comme une autre.
    """

    def __init__(self, app: ASGIApp) -> None:
        self.app = app

    async def __call__(self, scope: Scope, receive: Receive, send: Send) -> None:
        """Contrôle les requêtes HTTP ; laisse passer le reste, cycle de vie compris."""
        if scope["type"] == "http":
            refusal = _refusal(Request(scope))
            if refusal is not None:
                return await refusal(scope, receive, send)

        await self.app(scope, receive, send)
