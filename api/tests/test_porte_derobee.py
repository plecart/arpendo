"""Aucune porte dérobée (décision 2 de #154 ; ADR `backend-12`, « Ce qui se teste sans Google »).

Le test parcourt les routes **effectives** de l'application — celles que FastAPI sert, préfixes des
routeurs inclus compris — : une route ajoutée plus tard y tombe sans qu'on le modifie.
"""

from conftest import Ouvrir, autorisation, poser_statut, refus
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
    ("POST", "/v1/compte/suppression-web"),
}
"""Les routes `/v1` sans jeton d'accès, toutes de la table de l'ADR `backend-09` (décision 4) : la
connexion, la session, et la suppression web, qui prouve la possession du compte par Google."""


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


async def _ecarts(
    app: FastAPI, client: AsyncClient, en_tete: dict[str, str], attendu: tuple[int, object]
) -> dict[tuple[str, str], tuple[int, object]]:
    """Chaque route protégée appelée avec cet en-tête : celles qui ne rendent pas `attendu`, et ce
    qu'elles rendent."""
    protegees = _protegees(app)
    assert protegees, "témoin : aucune route protégée à éprouver"
    ecarts: dict[tuple[str, str], tuple[int, object]] = {}
    for route in protegees:
        reponse = await client.request(*route, headers=en_tete)
        if (obtenu := (reponse.status_code, reponse.json())) != attendu:
            ecarts[route] = obtenu
    return ecarts


def test_chaque_route_v1_non_anonyme_depend_du_jeton_d_acces(settings: Settings) -> None:
    app = create_app(settings)

    assert _protegees(app), "témoin : aucune route protégée à éprouver"
    assert routes_sans_jeton(app) == []


async def test_chaque_route_v1_non_anonyme_rend_401_sans_jeton(
    app: FastAPI, client: AsyncClient
) -> None:
    assert await _ecarts(app, client, {}, (401, refus("jeton_invalide"))) == {}


def test_il_n_existe_aucune_autre_route_d_authentification(settings: Settings) -> None:
    """Google seul, même en développement : aucune autre route sous `/v1/auth/`."""
    routes = _routes_v1(create_app(settings))

    assert {route for route in routes if route[1].startswith("/v1/auth/")} == {
        route for route in ANONYMES if route[1].startswith("/v1/auth/")
    }


HORS_V1 = {"/health", "/version", "/openapi.json", "/docs", "/docs/oauth2-redirect", "/redoc"}
"""Les chemins servis hors de `/v1/`, relevés le 2026-12-16 sur FastAPI 0.166.0 : les sondes, la
version, et les quatre pages de documentation que FastAPI pose par défaut."""


def _chemins_hors_v1(app: FastAPI) -> set[str]:
    return {
        route.path
        for route in iter_route_contexts(app.routes)
        if route.path and not route.path.startswith("/v1/")
    }


def test_hors_de_v1_l_application_ne_sert_que_les_sondes_la_version_et_la_documentation(
    settings: Settings,
) -> None:
    """Une route de connexion hors de `/v1` — `/dev/login` — échapperait aux autres tests de ce
    module, qui ne parcourent que `/v1/`."""
    assert _chemins_hors_v1(create_app(settings)) == HORS_V1


def test_une_route_ajoutee_hors_de_v1_est_reperee_sans_toucher_au_test(settings: Settings) -> None:
    """Le témoin de la marche hors de `/v1`."""
    app = create_app(settings)

    @app.post("/dev/login")
    async def connexion_de_developpement() -> None: ...

    assert _chemins_hors_v1(app) - HORS_V1 == {"/dev/login"}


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


async def test_chaque_route_a_jeton_d_acces_refuse_un_compte_banni(
    app: FastAPI, client: AsyncClient, ouvrir: Ouvrir, settings: Settings
) -> None:
    """`banned` arrête tout dès la requête suivante (ADR `backend-09`, décision 1) : chaque route
    que la marche trouve rend `403 compte_banni`, avant de lire son corps ou ses paramètres — la
    suppression depuis l'app comprise. Le rafraîchissement et la connexion le
    refusent aussi (`test_rafraichissement.py`, `test_connexion_google.py`) ; la suppression web,
    seule, l'ignore (`test_suppression.py`)."""
    ouverte = await ouvrir()
    await poser_statut(app, ouverte, "banned")
    en_tete = autorisation(settings, ouverte)

    assert await _ecarts(app, client, en_tete, (403, refus("compte_banni"))) == {}
