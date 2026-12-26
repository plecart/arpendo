"""Aucune porte dérobée (décision 2 de #154 ; ADR `backend-12`, « Ce qui se teste sans Google ») :
sans jeton d'accès, sous un compte banni, ni sans pseudo sur une route de jeu.

Le test parcourt les routes **effectives** de l'application — celles que FastAPI sert, préfixes des
routeurs inclus compris — : une route ajoutée plus tard y tombe sans qu'on le modifie.
"""

from collections.abc import Callable

from conftest import Ouvrir, autorisation, poser_statut, refus, routes_v1
from fastapi import FastAPI
from fastapi.dependencies.models import Dependant
from fastapi.routing import iter_route_contexts
from httpx import AsyncClient

from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.dependencies import (
    CurrentAccount,
    PlayerAccount,
    current_account,
    player_account,
)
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


SANS_PSEUDO = {
    ("GET", "/v1/compte"),
    ("DELETE", "/v1/compte"),
    ("PUT", "/v1/compte/pseudo"),
    ("GET", "/v1/compte/pseudo/disponibilite"),
    ("GET", "/v1/map-token"),
}
"""Les routes à jeton d'accès qui servent un compte sans pseudo : son compte, le choix du pseudo, la
suppression, et le jeton Mapbox. Toute autre est une route de jeu (ADR `backend-09`, décision 4)."""


def _depend_de(dependant: Dependant, dependance: Callable[..., object]) -> bool:
    return dependant.call is dependance or any(
        _depend_de(sous_dependant, dependance) for sous_dependant in dependant.dependencies
    )


def routes_sans_jeton(app: FastAPI) -> list[tuple[str, str]]:
    """Les routes `/v1` hors des anonymes qui ne dépendent pas du jeton d'accès."""
    return sorted(
        route
        for route, dependant in routes_v1(app).items()
        if route not in ANONYMES and not _depend_de(dependant, current_account)
    )


def routes_sans_pseudo(app: FastAPI) -> set[tuple[str, str]]:
    """Les routes à jeton d'accès qui servent un compte sans pseudo."""
    return {
        route
        for route, dependant in routes_v1(app).items()
        if route not in ANONYMES and not _depend_de(dependant, player_account)
    }


def _protegees(app: FastAPI) -> list[tuple[str, str]]:
    return sorted(set(routes_v1(app)) - ANONYMES)


async def _ecarts(
    routes: list[tuple[str, str]],
    client: AsyncClient,
    en_tete: dict[str, str],
    attendu: tuple[int, object],
) -> dict[tuple[str, str], tuple[int, object]]:
    """Chacune de ces routes appelée avec cet en-tête : celles qui ne rendent pas `attendu`, et ce
    qu'elles rendent."""
    assert routes, "témoin : aucune route à éprouver"
    ecarts: dict[tuple[str, str], tuple[int, object]] = {}
    for route in routes:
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
    assert await _ecarts(_protegees(app), client, {}, (401, refus("jeton_invalide"))) == {}


def test_il_n_existe_aucune_autre_route_d_authentification(settings: Settings) -> None:
    """Google seul, même en développement : aucune autre route sous `/v1/auth/`."""
    routes = routes_v1(create_app(settings))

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

    assert await _ecarts(_protegees(app), client, en_tete, (403, refus("compte_banni"))) == {}


async def test_chaque_route_de_jeu_refuse_un_compte_sans_pseudo(
    app: FastAPI, client: AsyncClient, ouvrir: Ouvrir, settings: Settings
) -> None:
    """Avant de lire son corps ou ses paramètres, comme un compte banni."""
    en_tete = autorisation(settings, await ouvrir())
    jeu = sorted(set(_protegees(app)) - SANS_PSEUDO)

    assert await _ecarts(jeu, client, en_tete, (403, refus("pseudo_requis"))) == {}


def test_seules_les_routes_nommees_servent_un_compte_sans_pseudo(settings: Settings) -> None:
    assert routes_sans_pseudo(create_app(settings)) == SANS_PSEUDO


def test_une_route_de_jeu_ajoutee_sans_le_pseudo_est_reperee_sans_toucher_au_test(
    settings: Settings,
) -> None:
    """Le témoin de la marche : le jeton d'accès seul ne suffit pas à une route de jeu."""
    app = create_app(settings)

    @app.get("/v1/fuite")
    async def fuite(_: CurrentAccount) -> None: ...

    @app.get("/v1/gardee")
    async def gardee(_: PlayerAccount) -> None: ...

    assert routes_sans_pseudo(app) - SANS_PSEUDO == {("GET", "/v1/fuite")}
