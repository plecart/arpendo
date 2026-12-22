"""Le contrôle de version du client : un seul seuil, publié par `/version`, appliqué partout."""

import pytest
from conftest import refus, reglages_surcharges
from fastapi import FastAPI
from httpx import AsyncClient

from arpendo_api.core.settings import Settings

PUBLIES = {"client_build_min": 5, "arpendo_version": "v0.1.0"}
"""Un seuil et un tag étrangers au `.env` du poste comme au job de CI : la route ne peut pas les
deviner."""

ROUTE_DE_TEST = "/_test/servie"
"""Une route hors de `/version`, greffée par la fixture `routes` : la 426 vaut pour toute route."""


@pytest.fixture
def settings(request: pytest.FixtureRequest) -> Settings:
    """Les réglages de `conftest`, au build minimal de 5 et au tag `v0.1.0` — et à toute surcharge
    qu'un test pose.

    Elle remplace la fixture homonyme pour ce module : la chaîne `settings` → `app` → `client`
    suit, et un test peut encore la surcharger par paramétrisation indirecte.
    """
    return reglages_surcharges({**PUBLIES, **getattr(request, "param", {})})


@pytest.fixture
def routes(app: FastAPI) -> list[str]:
    """`/version`, et une route de test greffée sur l'application — les deux que le contrôle garde.

    Starlette parcourt `router.routes` à chaque requête : une route ajoutée à une application dont
    le cycle de vie tourne déjà est servie (voir `test_session.route_qui_ecrit`).
    """

    @app.get(ROUTE_DE_TEST)
    async def _servie() -> dict[str, bool]:
        return {"servie": True}

    return ["/version", ROUTE_DE_TEST]


async def test_version_publie_le_seuil_et_le_tag_deploye_sans_authentification(
    client: AsyncClient,
) -> None:
    """La première requête d'un client, et la seule qui précède la session.

    Publique **par construction**, pas par oubli : le client de test n'envoie aucun en-tête
    d'authentification, et la route répond quand même. Elle vit à la racine, comme `/health` : un
    client qui doit apprendre qu'il est trop vieux pour parler à `/v1` ne peut pas être obligé de
    connaître `/v1` pour le demander. Le tag déployé y est aussi : c'est là que le déploiement
    vérifie que la version qu'il vient de lever est celle qui répond (#47).
    """
    reponse = await client.get("/version")

    assert reponse.status_code == 200
    assert reponse.json() == {"min_build": 5, "version": "v0.1.0"}


async def test_un_build_sous_le_seuil_recoit_426_sur_toute_route(
    routes: list[str], client: AsyncClient
) -> None:
    reponses = [await client.get(route, headers={"X-Client-Build": "4"}) for route in routes]

    assert [(reponse.status_code, reponse.json()) for reponse in reponses] == [
        (426, refus("mise_a_jour_requise"))
    ] * 2


@pytest.mark.parametrize("build", ["5", "6", "05", "9" * 5000])
async def test_un_build_au_seuil_ou_au_dessus_passe(
    routes: list[str], client: AsyncClient, build: str
) -> None:
    """Égal au seuil, il passe — et un entier très long aussi, sans que sa conversion échoue.

    Python refuse de convertir en `int` une chaîne de plus de 4 300 chiffres : un `int()` nu
    ferait d'un en-tête trop long une 500 au lieu d'une requête servie.
    """
    reponses = [await client.get(route, headers={"X-Client-Build": build}) for route in routes]

    assert [reponse.status_code for reponse in reponses] == [200, 200]


async def test_sans_en_tete_la_requete_passe_sans_controle(
    routes: list[str], client: AsyncClient
) -> None:
    """Les sondes, la vérification d'un déploiement et les routes relayées n'envoient rien."""
    reponses = [await client.get(route) for route in routes]

    assert [reponse.status_code for reponse in reponses] == [200, 200]


INVALIDES = {
    "lettres": b"abc",
    "zero": b"0",
    "zeros": b"000",
    "vide": b"",
    "negatif": b"-1",
    "signe": b"+5",
    "souligne": b"1_0",
    # Les deux suivants n'arrivent que par un appel ASGI direct, celui des tests : derrière uvicorn,
    # h11 retire les blancs des bords (mesuré, 0.16.0) et ` 5` arrive `5`. Gardés pour l'ASGI brut.
    "espace-avant": b" 5",
    "espace-apres": b"5 ",
    "espace-milieu": b"5 5",
    "decimal": b"5.0",
    "exposant": b"5e0",
    "hexadecimal": b"0x5",
    "exposant-latin-1": "²".encode("latin-1"),
    "chiffre-arabe": "٥".encode(),
    "chiffre-pleine-chasse": "５".encode(),
}
"""Ce qui n'est pas fait uniquement de chiffres ASCII, ou qui vaut moins de 1.

Écrit en octets : c'est ce qui voyage, et ce qu'`int()` accepterait une fois décodé — le signe,
le souligné, les blancs et les chiffres non ASCII — est précisément ce qu'on refuse ; des blancs,
seul celui de l'intérieur traverse un serveur HTTP. L'exposant
`²` est le seul chiffre non ASCII qu'un en-tête décodé en latin-1 puisse porter tel quel, et
`str.isdigit()` le prend pour un chiffre.
"""


@pytest.mark.parametrize("valeur", INVALIDES.values(), ids=INVALIDES)
async def test_un_en_tete_qui_n_est_pas_un_entier_d_au_moins_1_recoit_400(
    routes: list[str], client: AsyncClient, valeur: bytes
) -> None:
    reponses = [await client.get(route, headers={b"X-Client-Build": valeur}) for route in routes]

    assert [(reponse.status_code, reponse.json()) for reponse in reponses] == [
        (400, refus("build_invalide"))
    ] * 2


@pytest.mark.parametrize("settings", [{"rate_limit_ip_requests": 2}], indirect=True)
async def test_une_rafale_de_426_est_comptee_par_le_limiteur(client: AsyncClient) -> None:
    """Le contrôle se tient **à l'intérieur** du limiteur : un client obsolète qui insiste est
    refusé en 429 comme un autre, au lieu de marteler l'api de 426 sans limite.
    """
    trop_vieux = {"X-Client-Build": "4"}

    statuts = [(await client.get("/version", headers=trop_vieux)).status_code for _ in range(3)]

    assert statuts == [426, 426, 429]
