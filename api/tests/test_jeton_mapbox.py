"""Le jeton Mapbox temporaire (#80) : `GET /v1/map-token`, le cache du jeton et la Tokens API.

La Tokens API est doublée par un `httpx.MockTransport` — jamais le vrai Mapbox —, posé sur un cache
neuf dans `app.state.map_tokens` ; l'horloge de l'application, remplacée, fait passer le temps.
"""

import asyncio
import gc
import json
import logging
import re
from collections.abc import Callable
from dataclasses import dataclass, field
from datetime import datetime, timedelta

import httpx
import pytest
from conftest import HorlogeUtc, Lignes, Ouvrir, autorisation, refus
from fastapi import FastAPI
from httpx import AsyncClient

from arpendo_api.core.logs import configure_logging
from arpendo_api.core.mapbox import MapboxUnavailable, MapToken, MapTokenCache
from arpendo_api.core.redaction import REDACTED
from arpendo_api.core.settings import Settings

UTILISATEUR = "arpendo-de-test"
SECRET = "sk.eyJ1IjoiYXJwZW5kby1kZS10ZXN0IiwiYSI6InNlY3JldCJ9.signature-du-secret-de-test"
"""Un secret à la forme d'un `sk.` : c'est cette forme que le masquage reconnaît."""

JETON = "tk.eyJ1IjoiYXJwZW5kby1kZS10ZXN0IiwiYSI6InRlbXBvcmFpcmUifQ.signature-du-jeton"

PORTEES = ["styles:tiles", "styles:read", "fonts:read", "datasets:read"]
"""Les quatre portées du jeton temporaire, nommées une à une — et surtout pas `vision:read`."""

VALIDITE = timedelta(minutes=50)
"""La durée de vie que la Tokens API doublée accorde : ni l'heure au plus de la doc, ni les 59
minutes que l'api demande — l'expiration servie doit être celle que Mapbox rend."""

FORMAT_MAPBOX = re.compile(r"\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d\.000Z")
"""La forme de `expires` dans la doc de la Tokens API : `2016-09-15T19:27:53.000Z`."""

EXPIRES_LISIBLE = "2026-12-20T12:00:00.000Z"
"""Une expiration bien formée, dans une réponse dont le défaut est ailleurs."""

MAPBOX_INJOIGNABLE = refus("mapbox_injoignable")

Reponse = Callable[[httpx.Request, str], httpx.Response]
"""Ce que la Tokens API doublée rend à une requête, l'expiration qu'elle accorde en main."""


def _emis(statut: int = 200) -> Reponse:
    return lambda _, expires: httpx.Response(statut, json={"token": JETON, "expires": expires})


@dataclass
class TokensApi:
    """La Tokens API doublée : elle garde chaque requête reçue et rend `reponse`.

    Elle cède la main avant de répondre, et ne répond qu'une fois `ouverte` posée : c'est ce qui
    laisse une seconde requête arriver pendant une émission.
    """

    horloge: HorlogeUtc
    reponse: Reponse = field(default_factory=_emis)
    requetes: list[httpx.Request] = field(default_factory=list)
    ouverte: asyncio.Event = field(default_factory=asyncio.Event)

    def __post_init__(self) -> None:
        self.ouverte.set()

    async def __call__(self, requete: httpx.Request) -> httpx.Response:
        self.requetes.append(requete)
        await asyncio.sleep(0)
        await self.ouverte.wait()
        expires = (self.horloge.instant + VALIDITE).strftime("%Y-%m-%dT%H:%M:%S.000Z")
        return self.reponse(requete, expires)


class CacheEspion(MapTokenCache):
    """Le cache, qui compte les demandes qu'il reçoit."""

    demandes = 0

    async def current(self, now: datetime) -> MapToken:
        self.demandes += 1
        return await super().current(now)


@pytest.fixture
def mapbox(app: FastAPI, horloge_utc: HorlogeUtc) -> TokensApi:
    """Un cache neuf sur la Tokens API doublée, à la place de celui de l'application."""
    api = TokensApi(horloge_utc)
    app.state.map_tokens = CacheEspion(UTILISATEUR, SECRET, httpx.MockTransport(api))
    return api


@pytest.fixture
async def en_tete(ouvrir: Ouvrir, settings: Settings) -> dict[str, str]:
    """L'en-tête `Authorization` d'une session valide, d'un compte neuf."""
    return autorisation(settings, await ouvrir())


async def _jeton(client: AsyncClient, en_tete: dict[str, str]) -> httpx.Response:
    return await client.get("/v1/map-token", headers=en_tete)


def _expiration(reponse: httpx.Response) -> datetime:
    return datetime.fromisoformat(reponse.json()["expires_at"])


async def test_la_tokens_api_recoit_le_secret_une_expiration_sous_l_heure_et_quatre_portees(
    client: AsyncClient, mapbox: TokensApi, horloge_utc: HorlogeUtc, en_tete: dict[str, str]
) -> None:
    await _jeton(client, en_tete)

    (requete,) = mapbox.requetes
    url, corps = requete.url, json.loads(requete.content)
    assert (requete.method, url.scheme, url.host, url.path) == (
        "POST",
        "https",
        "api.mapbox.com",
        f"/tokens/v2/{UTILISATEUR}",
    )
    assert dict(url.params) == {"access_token": SECRET}
    assert (sorted(corps), corps["scopes"]) == (["expires", "scopes"], PORTEES)
    assert FORMAT_MAPBOX.fullmatch(corps["expires"])
    expire = datetime.fromisoformat(corps["expires"])
    assert horloge_utc.instant < expire <= horloge_utc.instant + timedelta(hours=1)


SUCCES: dict[str, Reponse] = {
    "200": _emis(200),
    "201": _emis(201),
    "expires-sans-fuseau-lu-en-utc": lambda requete, expires: _emis()(
        requete, expires.removesuffix("Z")
    ),
}
"""Toute réponse 2xx qui porte un `tk.` et une expiration lisible — la doc de la Tokens API ne
nomme pas son code de succès. Une expiration sans fuseau est lue en UTC, celui de Mapbox."""


@pytest.mark.parametrize("reponse", SUCCES.values(), ids=SUCCES)
async def test_une_session_recoit_le_jeton_et_l_expiration_que_mapbox_rend(
    client: AsyncClient,
    mapbox: TokensApi,
    horloge_utc: HorlogeUtc,
    en_tete: dict[str, str],
    reponse: Reponse,
) -> None:
    mapbox.reponse = reponse

    obtenue = await _jeton(client, en_tete)

    assert (obtenue.status_code, obtenue.json()["token"]) == (200, JETON)
    assert _expiration(obtenue) == horloge_utc.instant + VALIDITE


async def test_deux_requetes_dans_la_duree_de_vie_du_jeton_ne_font_qu_une_emission(
    client: AsyncClient, mapbox: TokensApi, horloge_utc: HorlogeUtc, en_tete: dict[str, str]
) -> None:
    premiere = await _jeton(client, en_tete)
    horloge_utc.instant += timedelta(minutes=30)

    seconde = await _jeton(client, en_tete)

    assert seconde.json() == premiere.json()
    assert len(mapbox.requetes) == 1


MARGE = {
    "juste-avant-la-marge": (VALIDITE - timedelta(minutes=5, seconds=1), 1, VALIDITE),
    "a-cinq-minutes-de-l-expiration": (
        VALIDITE - timedelta(minutes=5),
        2,
        VALIDITE - timedelta(minutes=5) + VALIDITE,
    ),
}
"""Le jeton en cache est servi jusqu'à cinq minutes avant son expiration, puis réémis : le temps
écoulé depuis la première émission, les émissions, l'expiration servie depuis la première."""


@pytest.mark.parametrize(("ecoule", "emissions", "expiration"), MARGE.values(), ids=MARGE)
async def test_le_jeton_est_reemis_a_cinq_minutes_de_son_expiration(
    client: AsyncClient,
    mapbox: TokensApi,
    horloge_utc: HorlogeUtc,
    en_tete: dict[str, str],
    ecoule: timedelta,
    emissions: int,
    expiration: timedelta,
) -> None:
    debut = horloge_utc.instant
    await _jeton(client, en_tete)
    horloge_utc.instant += ecoule

    obtenue = await _jeton(client, en_tete)

    assert (len(mapbox.requetes), _expiration(obtenue)) == (emissions, debut + expiration)


async def _attendre(condition: Callable[[], bool]) -> None:
    """Attend que la condition tienne, une seconde au plus."""
    for _ in range(100):
        if condition():
            return
        await asyncio.sleep(0.01)
    pytest.fail("les requêtes n'ont pas atteint le cache pendant une même émission")


@dataclass(frozen=True)
class Vague:
    """Des requêtes lancées ensemble, `ecoule` après la vague précédente, devant une Tokens API
    qui rend `reponse` — et qui ne répond qu'une fois toutes arrivées au cache, l'émission en
    cours."""

    requetes: int
    reponse: Reponse = _emis()
    ecoule: timedelta = timedelta()


VOIES: dict[str, tuple[list[Vague], int, list[int]]] = {
    "cache-vide": ([Vague(1)], 1, [200]),
    "cache-a-cinq-minutes-de-l-expiration": (
        [Vague(1), Vague(1, ecoule=VALIDITE - timedelta(minutes=5))],
        2,
        [200, 200],
    ),
    "pendant-une-emission-reussie": ([Vague(3)], 1, [200] * 3),
    "pendant-une-emission-en-echec": ([Vague(3, _emis(503))], 1, [503] * 3),
    "apres-une-emission-en-echec": ([Vague(1, _emis(503)), Vague(1)], 2, [503, 200]),
}
"""Les voies d'une demande de jeton vers la Tokens API, les vagues qui les prennent, les
émissions et les statuts attendus : toute demande qui arrive pendant une émission en partage
l'issue, échec compris ; celle qui arrive après une émission en échec réémet."""


async def _vague(
    vague: Vague,
    client: AsyncClient,
    en_tete: dict[str, str],
    mapbox: TokensApi,
    cache: CacheEspion,
) -> list[int]:
    """Lance la vague, attend que toutes ses requêtes aient atteint le cache pendant l'émission
    qu'elle déclenche, puis laisse la Tokens API répondre : les statuts rendus."""
    demandes, appels = cache.demandes + vague.requetes, len(mapbox.requetes)
    mapbox.reponse = vague.reponse
    mapbox.ouverte.clear()
    taches = [asyncio.create_task(_jeton(client, en_tete)) for _ in range(vague.requetes)]

    await _attendre(lambda: cache.demandes == demandes and len(mapbox.requetes) > appels)
    mapbox.ouverte.set()
    return [reponse.status_code for reponse in await asyncio.gather(*taches)]


@pytest.mark.parametrize(("vagues", "emissions", "statuts"), VOIES.values(), ids=VOIES)
async def test_toute_demande_de_jeton_partage_l_emission_en_cours(
    app: FastAPI,
    client: AsyncClient,
    mapbox: TokensApi,
    horloge_utc: HorlogeUtc,
    en_tete: dict[str, str],
    vagues: list[Vague],
    emissions: int,
    statuts: list[int],
) -> None:
    obtenus: list[int] = []
    for vague in vagues:
        horloge_utc.instant += vague.ecoule
        obtenus += await _vague(vague, client, en_tete, mapbox, app.state.map_tokens)

    assert (len(mapbox.requetes), obtenus) == (emissions, statuts)


def _hors_route(nom: str = UTILISATEUR, secret: str = SECRET) -> tuple[MapTokenCache, TokensApi]:
    """Un cache sans application, sur une Tokens API doublée — dont l'horloge est la sienne."""
    api = TokensApi(HorlogeUtc())
    return MapTokenCache(nom, secret, httpx.MockTransport(api)), api


async def test_une_demande_annulee_n_annule_pas_l_emission_qu_une_autre_attend() -> None:
    cache, api = _hors_route()
    api.ouverte.clear()
    annulee, attendue = (asyncio.create_task(cache.current(api.horloge.instant)) for _ in range(2))

    await _attendre(lambda: len(api.requetes) == 1)
    annulee.cancel()
    api.ouverte.set()

    assert ((await attendue).token, len(api.requetes)) == (JETON, 1)
    assert annulee.cancelled()


async def test_une_emission_en_echec_que_plus_personne_n_attend_ne_signale_aucune_erreur() -> None:
    """Sa seule demande annulée, l'échec de l'émission n'est lu par personne : asyncio le
    signalerait en ERROR (« Task exception was never retrieved ») à la collecte de la tâche."""
    boucle = asyncio.get_running_loop()
    signalees: list[dict[str, object]] = []
    boucle.set_exception_handler(lambda _, contexte: signalees.append(contexte))
    cache, api = _hors_route()
    api.reponse = _emis(503)
    api.ouverte.clear()
    seule = asyncio.create_task(cache.current(api.horloge.instant))

    await _attendre(lambda: len(api.requetes) == 1)
    emission = cache._issuing
    assert emission is not None
    seule.cancel()
    api.ouverte.set()
    await _attendre(emission.done)
    del cache, seule, emission
    gc.collect()
    boucle.set_exception_handler(None)

    assert signalees == []


async def test_chaque_jeton_servi_laisse_au_journal_le_compte_qui_l_a_demande(
    client: AsyncClient, mapbox: TokensApi, ouvrir: Ouvrir, settings: Settings, lignes: Lignes
) -> None:
    """Le second jeton sort du cache : sa demande compte autant que celle qui l'a fait émettre."""
    configure_logging()
    sessions = [await ouvrir(), await ouvrir()]

    for session in sessions:
        await _jeton(client, autorisation(settings, session))

    servis = [ligne for ligne in lignes() if ligne["event"] == "mapbox.jeton_servi"]
    assert len(mapbox.requetes) == 1
    assert [ligne["account_id"] for ligne in servis] == [str(s.account_id) for s in sessions]


async def test_sans_session_la_route_rend_401_sans_appeler_mapbox(
    client: AsyncClient, mapbox: TokensApi
) -> None:
    reponse = await _jeton(client, {})

    assert (reponse.status_code, reponse.json()) == (401, refus("jeton_invalide"))
    assert mapbox.requetes == []


async def test_la_onzieme_requete_d_un_compte_dans_l_heure_rend_429(
    client: AsyncClient, mapbox: TokensApi, en_tete: dict[str, str]
) -> None:
    servies = [(await _jeton(client, en_tete)).status_code for _ in range(10)]

    onzieme = await _jeton(client, en_tete)

    assert servies == [200] * 10
    assert (onzieme.status_code, onzieme.json()) == (429, refus("trop_de_requetes"))


def _leve(erreur: type[httpx.TransportError]) -> Reponse:
    def lever(requete: httpx.Request, _: str) -> httpx.Response:
        raise erreur("panne doublée", request=requete)

    return lever


def _rend(statut: int, corps: object) -> Reponse:
    return lambda *_: httpx.Response(statut, json=corps)


def _expire_apres(duree: timedelta) -> Reponse:
    """Un `tk.` qui expire `duree` après l'appel — et non `VALIDITE` après."""

    def rendre(requete: httpx.Request, expires: str) -> httpx.Response:
        appel = datetime.fromisoformat(expires) - VALIDITE
        return _emis()(requete, (appel + duree).isoformat())

    return rendre


TRANSPORT: dict[str, tuple[Reponse, str]] = {
    "connexion": (_leve(httpx.ConnectError), "ConnectError"),
    "delai": (_leve(httpx.ReadTimeout), "ReadTimeout"),
}
"""Les pannes sans réponse : `httpx` n'écrit alors pas sa ligne « HTTP Request »."""

PANNES: dict[str, tuple[Reponse, str]] = {
    "401": (_rend(401, {"message": "Not Authorized - Invalid Token"}), "HTTP 401"),
    "404": (_rend(404, {"message": "Not Found"}), "HTTP 404"),
    "422": (_rend(422, {"message": "expires is more than one hour in the future"}), "HTTP 422"),
    "500": (_rend(500, {"message": "Internal Server Error"}), "HTTP 500"),
    **TRANSPORT,
    "2xx-json-illisible": (lambda *_: httpx.Response(200, content=b"<html>"), "JSONDecodeError"),
    "2xx-json-non-objet": (_rend(200, [JETON, EXPIRES_LISIBLE]), "TypeError"),
    "2xx-sans-token": (_rend(200, {"expires": EXPIRES_LISIBLE}), "KeyError"),
    "2xx-sans-expires": (_rend(200, {"token": JETON}), "KeyError"),
    "2xx-expires-illisible": (_rend(200, {"token": JETON, "expires": "demain"}), "ValueError"),
    "2xx-expires-non-chaine": (_rend(200, {"token": JETON, "expires": 3600}), "TypeError"),
    "2xx-jeton-non-chaine": (_rend(200, {"token": 1, "expires": EXPIRES_LISIBLE}), "jeton"),
    "2xx-jeton-non-temporaire": (
        _rend(200, {"token": "pk" + JETON.removeprefix("tk"), "expires": EXPIRES_LISIBLE}),
        "jeton",
    ),
    "2xx-expires-passee": (_expire_apres(-timedelta(seconds=1)), "expiration"),
    "2xx-expires-dans-la-marge": (_expire_apres(timedelta(minutes=5)), "expiration"),
}
"""Toute réponse de la Tokens API qu'on ne sait pas servir, et la raison que le journal en donne :
un statut qui n'est pas 2xx — secret invalide, compte inconnu, `expires` ou portées refusés,
panne —, une erreur de transport ou un délai dépassé, un 2xx sans un `tk.` et une expiration
lisibles, et un 2xx dont l'expiration est déjà passée ou à cinq minutes au plus de l'appel. La
raison est le statut, le nom de l'exception, `jeton` pour un jeton qui n'est pas un `tk.`, ou
`expiration` pour un jeton qui ne se servirait pas du cache."""


@pytest.mark.parametrize(("panne", "raison"), PANNES.values(), ids=PANNES)
async def test_une_tokens_api_en_echec_rend_503_sans_rien_mettre_en_cache(
    client: AsyncClient,
    mapbox: TokensApi,
    en_tete: dict[str, str],
    lignes: Lignes,
    panne: Reponse,
    raison: str,
) -> None:
    configure_logging()
    mapbox.reponse = panne

    refusee = await _jeton(client, en_tete)
    mapbox.reponse = _emis()
    servie = await _jeton(client, en_tete)

    assert (refusee.status_code, refusee.json()) == (503, MAPBOX_INJOIGNABLE)
    assert (servie.status_code, len(mapbox.requetes)) == (200, 2)
    assert [
        (ligne["level"], ligne["event"], ligne.get("raison"))
        for ligne in lignes()
        if str(ligne["event"]).startswith("mapbox.")
    ] == [("warning", "mapbox.injoignable", raison), ("info", "mapbox.jeton_servi", None)]


SCENARIOS: dict[str, tuple[Reponse, bool]] = {
    "succes": (_emis(), True),
    **{nom: (panne, nom not in TRANSPORT) for nom, (panne, _) in PANNES.items()},
}
"""Le succès et chaque panne — et si la Tokens API doublée a répondu : `httpx` n'écrit sa ligne
« HTTP Request » qu'à une réponse reçue."""


@pytest.mark.parametrize(("reponse", "repondue"), SCENARIOS.values(), ids=SCENARIOS)
async def test_aucune_ligne_de_journal_ne_porte_le_secret_ni_le_jeton_emis(
    client: AsyncClient,
    mapbox: TokensApi,
    en_tete: dict[str, str],
    lignes: Lignes,
    reponse: Reponse,
    repondue: bool,
) -> None:
    """Toutes les lignes, toutes origines, dès le niveau DEBUG — celle de `httpx` comprise, qui
    écrit l'URL de la Tokens API, le secret en paramètre : le témoin l'y trouve retiré."""
    configure_logging()
    logging.getLogger().setLevel(logging.DEBUG)
    mapbox.reponse = reponse

    await _jeton(client, en_tete)

    lues = [json.dumps(ligne, ensure_ascii=False) for ligne in lignes()]
    assert [ligne for ligne in lues if SECRET in ligne or JETON in ligne] == []
    temoin = f"api.mapbox.com/tokens/v2/{UTILISATEUR}?access_token={REDACTED}"
    assert any(temoin in ligne for ligne in lues) == repondue


REGLAGES: dict[str, tuple[str, str, str]] = {
    "nom-barre": ("arpendo/test", SECRET, "arpendo%2Ftest"),
    "nom-espace": ("arpendo test", SECRET, "arpendo%20test"),
    "nom-diese": ("arpendo#test", SECRET, "arpendo%23test"),
    "nom-point-d-interrogation": ("arpendo?test", SECRET, "arpendo%3Ftest"),
    "nom-pourcent": ("arpendo%test", SECRET, "arpendo%25test"),
    "nom-retour-a-la-ligne": ("arpendo\ntest", SECRET, "arpendo%0Atest"),
    "secret-reserves": (UTILISATEUR, SECRET + "&#?=/\n", UTILISATEUR),
}
"""Les réglages que la requête à la Tokens API porte, saisis à la main — `MAPBOX_USERNAME`
dans le chemin, `MAPBOX_TOKENS_SECRET` en paramètre — et le segment du chemin attendu : le nom
reste un seul segment, ni un second, ni un fragment, ni une requête, et un caractère non imprimable
n'y lève pas `httpx.InvalidURL` ; le secret arrive entier."""


@pytest.mark.parametrize(("nom", "secret", "segment"), REGLAGES.values(), ids=REGLAGES)
async def test_les_reglages_arrivent_entiers_a_la_tokens_api(
    nom: str, secret: str, segment: str
) -> None:
    cache, api = _hors_route(nom, secret)

    await cache.current(api.horloge.instant)

    (requete,) = api.requetes
    assert (requete.url.raw_path.partition(b"?")[0], dict(requete.url.params)) == (
        f"/tokens/v2/{segment}".encode(),
        {"access_token": secret},
    )


DEMESURES = {
    "nom": ("a" * 70_000, SECRET),
    "secret": (UTILISATEUR, SECRET + "a" * 70_000),
}
"""Un réglage qui passe la longueur d'URL que `httpx` accepte (`MAX_URL_LENGTH`, 65 536 —
`httpx/_urlparse.py`, httpx 0.29.0) : il lève `httpx.InvalidURL`, qui n'est pas une
`httpx.HTTPError`."""


@pytest.mark.parametrize(("nom", "secret"), DEMESURES.values(), ids=DEMESURES)
async def test_un_reglage_qui_rend_l_url_invalide_est_une_tokens_api_en_echec(
    nom: str, secret: str
) -> None:
    cache, api = _hors_route(nom, secret)

    with pytest.raises(MapboxUnavailable) as panne:
        await cache.current(api.horloge.instant)

    assert (panne.value.reason, api.requetes) == ("InvalidURL", [])
