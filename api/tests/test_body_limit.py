"""La borne des corps (ADR `backend-09`, décision 4) : 4 Kio au plus sur les routes du compte et de
la partie, 64 Kio sur celle des lots de positions."""

from collections.abc import AsyncIterator, Iterator

import httpx
import pytest
from conftest import refus
from httpx import ASGITransport, AsyncClient
from starlette.requests import Request
from starlette.responses import Response
from starlette.types import Message, Receive, Scope, Send

from arpendo_api.core.body_limit import BodyLimitMiddleware

BORNES = {
    "/v1/auth/google": 4_096,
    "/v1/compte": 4_096,
    "/v1/compte/pseudo": 4_096,
    "/v1/partie": 4_096,
    "/v1/invitation": 4_096,
    "/v1/positions": 65_536,
}
"""Un chemin par racine bornée — elle-même quand elle est une route —, et `/v1/compte/pseudo`,
sous la sienne, avec le plus grand corps qu'il admet."""

TROP_GROS = refus("corps_trop_volumineux")


async def _echo(scope: Scope, receive: Receive, send: Send) -> None:
    """Une application qui renvoie le corps qu'elle a reçu, octet pour octet."""
    await Response(await Request(scope, receive).body())(scope, receive, send)


def _client() -> AsyncClient:
    return AsyncClient(transport=ASGITransport(app=BodyLimitMiddleware(_echo)), base_url="http://t")


async def _par_morceaux(corps: bytes, taille: int = 1000) -> AsyncIterator[bytes]:
    """Le corps en flux : httpx l'envoie en `chunked`, sans `Content-Length`."""
    for debut in range(0, len(corps), taille):
        yield corps[debut : debut + taille]


async def _envoyer(chemin: str, corps: bytes, cadrage: str) -> httpx.Response:
    """`POST` du corps à l'application d'écho bornée, annoncé par sa longueur ou en flux."""
    contenu = corps if cadrage == "content-length" else _par_morceaux(corps)
    async with _client() as client:
        reponse = await client.post(chemin, content=contenu)
    entete = "content-length" if cadrage == "content-length" else "transfer-encoding"
    assert entete in reponse.request.headers, f"témoin : la requête n'est pas en {cadrage}"
    return reponse


CADRAGES = ["content-length", "chunked"]


@pytest.mark.parametrize("cadrage", CADRAGES)
@pytest.mark.parametrize(("chemin", "borne"), BORNES.items())
async def test_un_corps_a_la_borne_passe_et_arrive_intact(
    chemin: str, borne: int, cadrage: str
) -> None:
    corps = bytes(range(256)) * (borne // 256)
    assert len(corps) == borne, "témoin : le corps est à la borne"

    reponse = await _envoyer(chemin, corps, cadrage)

    assert (reponse.status_code, reponse.content) == (200, corps)


@pytest.mark.parametrize("cadrage", CADRAGES)
@pytest.mark.parametrize(("chemin", "borne"), BORNES.items())
async def test_un_octet_de_plus_que_la_borne_rend_413(
    chemin: str, borne: int, cadrage: str
) -> None:
    reponse = await _envoyer(chemin, b"x" * (borne + 1), cadrage)

    assert reponse.status_code == 413
    assert reponse.json() == TROP_GROS


@pytest.mark.parametrize("cadrage", CADRAGES)
@pytest.mark.parametrize(
    "chemin",
    ["/health", "/v1/comptoir", "/v1/compteur", "/v1/authentique", "/v1/positionsX"],
)
async def test_un_chemin_non_borne_n_est_pas_touche(chemin: str, cadrage: str) -> None:
    """Une racine bornée ne borne que ce qui est dessous : `/v1/compteur` n'est pas sous
    `/v1/compte`."""
    corps = b"y" * 70_000

    reponse = await _envoyer(chemin, corps, cadrage)

    assert (reponse.status_code, reponse.content) == (200, corps)


def _scope(longueur_annoncee: str) -> Scope:
    return {
        "type": "http",
        "asgi": {"version": "3.0"},
        "http_version": "1.1",
        "method": "POST",
        "scheme": "http",
        "path": "/v1/auth/google",
        "raw_path": b"/v1/auth/google",
        "query_string": b"",
        "root_path": "",
        "headers": [(b"content-length", longueur_annoncee.encode())],
        "client": ("192.0.2.1", 0),
        "server": ("t", 80),
    }


@pytest.mark.parametrize("annonce", ["1000000", "9" * 5000], ids=["1-mo", "5000-chiffres"])
async def test_un_content_length_trop_grand_est_refuse_sans_lire_le_corps(annonce: str) -> None:
    """Annoncé trop gros, le corps n'est pas lu : un client ne fait pas attendre l'api 1 Mo. Au-delà
    de 4 300 chiffres, `int()` refuse de convertir : la longueur seule tranche."""
    corps: Message = {"type": "http.request", "body": b"x" * 4097, "more_body": False}
    lectures: list[Message] = []
    envoyes: list[Message] = []

    async def receive() -> Message:
        lectures.append(corps)
        return corps

    async def send(message: Message) -> None:
        envoyes.append(message)

    await BodyLimitMiddleware(_echo)(_scope(annonce), receive, send)

    assert lectures == []
    assert envoyes[0]["status"] == 413


async def test_un_content_length_a_zeros_de_tete_vaut_sa_valeur() -> None:
    """h11 laisse passer jusqu'à 20 chiffres, zéros de tête compris (`h11/_headers.py`,
    `CONTENT_LENGTH_MAX_DIGITS`, h11 0.16.0) : vingt chiffres qui valent 5 annoncent 5 octets."""
    async with _client() as client:
        reponse = await client.post(
            "/v1/auth/google", content=b"corps", headers={"Content-Length": "0" * 19 + "5"}
        )

    assert (reponse.status_code, reponse.content) == (200, b"corps")


async def test_un_client_parti_en_cours_d_envoi_n_atteint_pas_l_application() -> None:
    """Une déconnexion pendant la lecture : personne n'attend plus de réponse."""
    messages: Iterator[Message] = iter(
        [
            {"type": "http.request", "body": b"x" * 10, "more_body": True},
            {"type": "http.disconnect"},
        ]
    )
    atteinte: list[Scope] = []
    envoyes: list[Message] = []

    async def application(scope: Scope, receive: Receive, send: Send) -> None:
        atteinte.append(scope)

    async def receive() -> Message:
        return next(messages)

    async def send(message: Message) -> None:
        envoyes.append(message)

    await BodyLimitMiddleware(application)(_scope("20"), receive, send)

    assert (atteinte, envoyes) == ([], [])


async def test_apres_le_corps_rejoue_l_application_ecoute_le_serveur() -> None:
    """Le corps rejoué, la lecture suivante va au serveur : c'est là qu'une réponse en flux
    apprend que son client est parti."""
    messages: Iterator[Message] = iter(
        [
            {"type": "http.request", "body": b"corps", "more_body": False},
            {"type": "http.disconnect"},
        ]
    )
    lus: list[Message] = []

    async def application(scope: Scope, receive: Receive, send: Send) -> None:
        lus.extend([await receive(), await receive()])

    async def receive() -> Message:
        return next(messages)

    async def send(_: Message) -> None:
        pass

    await BodyLimitMiddleware(application)(_scope("5"), receive, send)

    assert lus == [
        {"type": "http.request", "body": b"corps", "more_body": False},
        {"type": "http.disconnect"},
    ]


@pytest.mark.parametrize("settings", [{"client_build_min": 5}], indirect=True)
async def test_un_client_trop_vieux_recoit_426_avant_la_borne(client: AsyncClient) -> None:
    """La borne est le plus intérieur des middlewares : le contrôle de version passe avant elle."""
    reponse = await client.post(
        "/v1/auth/google", content=b"x" * 4097, headers={"X-Client-Build": "1"}
    )

    assert reponse.status_code == 426


@pytest.mark.parametrize("settings", [{"rate_limit_ip_requests": 1}], indirect=True)
async def test_le_limiteur_compte_et_refuse_avant_la_borne(client: AsyncClient) -> None:
    """Un corps trop gros est compté comme une autre requête, et la suivante est un 429."""
    premiere = await client.post("/v1/auth/google", content=b"x" * 4097)
    seconde = await client.post("/v1/auth/google", content=b"x" * 4097)

    assert (premiere.status_code, seconde.status_code) == (413, 429)


@pytest.mark.parametrize(
    ("chemin", "borne"), [("/v1/auth/google", 4_096), ("/v1/positions", 65_536)]
)
async def test_l_application_borne_le_corps_de_ses_routes(
    client: AsyncClient, chemin: str, borne: int
) -> None:
    """Le middleware est bien posé par `create_app`, devant l'authentification."""
    reponse = await client.post(chemin, content=_par_morceaux(b"x" * (borne + 1)))

    assert reponse.status_code == 413
    assert reponse.json() == TROP_GROS
