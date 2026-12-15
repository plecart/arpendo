"""Aucune porte dérobée (décision 2 de #154 ; ADR `backend-12`, « Ce qui se teste sans Google »).

Le test parcourt les routes **effectives** de l'application — celles que FastAPI sert, préfixes des
routeurs inclus compris — : une route ajoutée plus tard y tombe sans qu'on le modifie.
"""

from fastapi import FastAPI
from fastapi.dependencies.models import Dependant
from fastapi.routing import iter_route_contexts
from httpx import AsyncClient

from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.dependencies import CurrentAccount, current_account
from arpendo_api.main import create_app

ANONYMES = {
    ("POST", "/v1/auth/nonce"),
    ("POST", "/v1/auth/google"),
    ("POST", "/v1/auth/refresh"),
    ("POST", "/v1/auth/logout"),
}
"""Les routes `/v1` sans jeton d'accès, toutes de la table de l'ADR `backend-09` (décision 4) —
`POST /v1/compte/suppression-web` s'y ajoutera avec sa route."""


def _routes_v1(app: FastAPI) -> dict[tuple[str, str], Dependant]:
    """Chaque route `/v1` servie, par méthode et chemin, avec l'arbre de ses dépendances.

    `iter_route_contexts` est la marche que FastAPI fait lui-même pour son schéma OpenAPI
    (`fastapi/openapi/utils.py`, `get_fields_from_routes`) : depuis 0.166, `app.routes` porte le
    routeur inclus, pas ses routes.
    """
    return {
        (methode, route.path): route.dependant
        for route in iter_route_contexts(app.routes)
        if route.path and route.path.startswith("/v1/")
        for methode in route.methods or ()
    }


def _depend_du_jeton(dependant: Dependant) -> bool:
    return dependant.call is current_account or any(
        _depend_du_jeton(dependance) for dependance in dependant.dependencies
    )


def routes_sans_jeton(app: FastAPI) -> list[tuple[str, str]]:
    """Les routes `/v1` hors des anonymes qui ne dépendent pas du jeton d'accès."""
    return sorted(
        route
        for route, dependant in _routes_v1(app).items()
        if route not in ANONYMES and not _depend_du_jeton(dependant)
    )


def _protegees(app: FastAPI) -> list[tuple[str, str]]:
    return sorted(set(_routes_v1(app)) - ANONYMES)


def test_chaque_route_v1_non_anonyme_depend_du_jeton_d_acces(settings: Settings) -> None:
    app = create_app(settings)

    assert _protegees(app), "témoin : aucune route protégée à éprouver"
    assert routes_sans_jeton(app) == []


async def test_chaque_route_v1_non_anonyme_rend_401_sans_jeton(
    app: FastAPI, client: AsyncClient
) -> None:
    attendu = (401, {"detail": {"code": "jeton_invalide"}})
    protegees = _protegees(app)
    reponses = {route: await client.request(*route) for route in protegees}

    assert protegees, "témoin : aucune route protégée à éprouver"
    assert {
        route: (reponse.status_code, reponse.json())
        for route, reponse in reponses.items()
        if (reponse.status_code, reponse.json()) != attendu
    } == {}


def test_il_n_existe_aucune_autre_route_d_authentification(settings: Settings) -> None:
    """Google seul, même en développement : aucune autre route sous `/v1/auth/`."""
    routes = _routes_v1(create_app(settings))

    assert {route for route in routes if route[1].startswith("/v1/auth/")} == ANONYMES


def test_une_route_ajoutee_sans_le_jeton_est_reperee_sans_toucher_au_test(
    settings: Settings,
) -> None:
    """Le témoin de la marche : une route `/v1` posée sur l'application, sans le jeton, ressort ;
    la même avec le jeton, non."""
    app = create_app(settings)

    @app.get("/v1/fuite")
    async def fuite() -> None: ...

    @app.get("/v1/gardee")
    async def gardee(_: CurrentAccount) -> None: ...

    assert routes_sans_jeton(app) == [("GET", "/v1/fuite")]
