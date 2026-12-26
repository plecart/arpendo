import uuid
from typing import TYPE_CHECKING, Any, cast

import pytest
from conftest import (
    COMPOSES,
    Horloge,
    instructions_du_dockerfile,
    refus,
    services_du_paquet,
)
from fastapi import FastAPI
from httpx import ASGITransport, AsyncClient
from starlette.requests import Request
from starlette.types import ASGIApp, Message
from uvicorn import Config
from uvicorn.middleware.proxy_headers import ProxyHeadersMiddleware

from arpendo_api.core import rate_limit
from arpendo_api.core.fixed_window import FixedWindowCounter
from arpendo_api.core.rate_limit import (
    Dimension,
    RateLimited,
    limit_per_account,
    refund_per_account,
)
from arpendo_api.core.request_id import HEADER
from arpendo_api.core.settings import Settings
from arpendo_api.main import create_app

if TYPE_CHECKING:
    # Module privé, sans équivalent public dans uvicorn : ne l'importer qu'au typage, pour
    # qu'un déplacement chez uvicorn rougisse le typecheck et non la collecte de toute la suite.
    from uvicorn._types import ASGI3Application

DEUX_REQUETES_PAR_MINUTE = {"rate_limit_ip_requests": 2, "rate_limit_ip_window_seconds": 60}
UNE_REQUETE_PAR_SECONDE = {"rate_limit_ip_requests": 1, "rate_limit_ip_window_seconds": 1}

DERRIERE_LE_PROXY = "203.0.113.7"
"""L'adresse que le proxy annonce dans `X-Forwarded-For` — celle d'un vrai client."""

PROXY = "10.0.0.9"
"""Le pair qui se présente comme proxy. De confiance ou non selon le test."""

EN_TETE_FACTICE = "x-cle-factice"
"""L'en-tête où la dimension inventée par les tests va chercher sa clé."""

COMPTEUR_LOCAL = "ip:127.0.0.1"
"""Le compteur de l'adresse qu'`ASGITransport` donne à ses clients par défaut."""

LANCEMENTS_MULTIPROCESSUS = ("--workers", "UVICORN_WORKERS", "WEB_CONCURRENCY")
"""Les trois façons de lancer uvicorn sur plusieurs processus, lues dans ses sources (0.56.0).

L'option `--workers` ; la même option posée par l'environnement, `main.py` déclarant
`auto_envvar_prefix="UVICORN"` à click ; et `WEB_CONCURRENCY`, que `Config` lit quand l'option
manque. Le compteur du limiteur vit dans la mémoire du processus : sur deux processus, chacun
tiendrait le sien, et le quota réel serait multiplié par leur nombre.
"""


@pytest.fixture
def horloge(app: FastAPI) -> Horloge:
    """Substitue au compteur de l'application un compteur neuf, réglé sur une horloge à la main."""
    horloge = Horloge()
    app.state.rate_counter = FixedWindowCounter(clock=horloge)
    return horloge


def compteurs(application: FastAPI) -> list[str]:
    """Les clés que le compteur de l'application tient, triées — le seul état du limiteur."""
    return sorted(application.state.rate_counter)


def _client_depuis(application: ASGIApp, pair: str) -> AsyncClient:
    """Un client HTTP qui se présente à l'application sous l'adresse `pair`.

    C'est `ASGITransport` qui pose `scope["client"]`, exactement là où un vrai serveur le
    poserait : le limiteur ne peut pas distinguer ce montage d'une connexion réseau.
    """
    return AsyncClient(
        transport=ASGITransport(app=application, client=(pair, 0)),
        base_url="http://test",
    )


@pytest.mark.parametrize("settings", [DEUX_REQUETES_PAR_MINUTE], indirect=True)
async def test_au_dela_du_quota_l_api_refuse_avec_429_et_retry_after(
    horloge: Horloge, client: AsyncClient
) -> None:
    """Le quota s'épuise sur des requêtes réelles, et la suivante est refusée.

    `Retry-After` vaut ce qu'il reste de la fenêtre ouverte par la **première** requête : 20
    secondes écoulées sur 60, il en reste 40. Le corps a la forme d'erreur de l'ADR `backend-09`
    (décision 4) : un code, que le client lit sans dépendre d'une phrase.
    """
    for _ in range(2):
        assert (await client.get("/health")).status_code == 200
    horloge.instant = 20.0

    refuse = await client.get("/health")

    assert refuse.status_code == 429
    assert refuse.headers["Retry-After"] == "40"
    assert refuse.json() == refus("trop_de_requetes")


@pytest.mark.parametrize("settings", [DEUX_REQUETES_PAR_MINUTE], indirect=True)
async def test_le_delai_annonce_s_arrondit_au_dessus_et_ne_vaut_jamais_zero(
    horloge: Horloge, client: AsyncClient
) -> None:
    """Une demi-seconde restante s'annonce `1`, jamais `0`.

    `Retry-After: 0` inviterait le client à réessayer aussitôt, dans la fenêtre qui le refuse
    encore : arrondir au-dessous, ou au plus proche, ferait de la dernière seconde une boucle.
    """
    for _ in range(2):
        await client.get("/health")
    horloge.instant = 59.5

    refuse = await client.get("/health")

    assert refuse.headers["Retry-After"] == "1"


@pytest.mark.parametrize("settings", [UNE_REQUETE_PAR_SECONDE], indirect=True)
async def test_une_requete_refusee_porte_quand_meme_son_identifiant(client: AsyncClient) -> None:
    """L'ordre d'empilement des deux middlewares, éprouvé plutôt que supposé.

    Un 429 est produit par le limiteur **sans que la requête atteigne l'application** : si
    l'identifiant était lié plus bas dans la pile, exactement les réponses qu'on cherche à
    diagnostiquer — les refus — seraient les seules à en être privées.
    """
    assert (await client.get("/health")).status_code == 200

    refuse = await client.get("/health")

    assert refuse.status_code == 429
    assert uuid.UUID(refuse.headers[HEADER]).version == 4


@pytest.mark.parametrize("settings", [UNE_REQUETE_PAR_SECONDE], indirect=True)
async def test_la_fenetre_expire_et_le_quota_repart(horloge: Horloge, client: AsyncClient) -> None:
    """Une fenêtre fixe se referme d'elle-même, à son échéance, et le quota repart de zéro."""
    assert (await client.get("/health")).status_code == 200
    assert (await client.get("/health")).status_code == 429

    horloge.instant = 1.0

    assert (await client.get("/health")).status_code == 200


@pytest.mark.parametrize("settings", [UNE_REQUETE_PAR_SECONDE], indirect=True)
async def test_la_fenetre_ne_se_decale_pas_a_chaque_requete(
    horloge: Horloge, client: AsyncClient
) -> None:
    """Seule la première requête de la fenêtre en pose l'échéance.

    Une fenêtre qui repartirait à chaque requête ne se fermerait jamais pour un client qui frappe
    sans relâche : refusé à 0,9 s, il le serait encore à 1 s, puis à 1,9 s, indéfiniment.
    """
    assert (await client.get("/health")).status_code == 200
    horloge.instant = 0.9
    assert (await client.get("/health")).status_code == 429

    horloge.instant = 1.0

    assert (await client.get("/health")).status_code == 200


@pytest.mark.parametrize("settings", [UNE_REQUETE_PAR_SECONDE], indirect=True)
async def test_deux_adresses_ont_des_compteurs_distincts(app: FastAPI) -> None:
    """Le quota est par adresse : celui qu'un client épuise ne pèse pas sur son voisin."""
    async with _client_depuis(app, "198.51.100.1") as premier:
        assert (await premier.get("/health")).status_code == 200
        assert (await premier.get("/health")).status_code == 429

    async with _client_depuis(app, "198.51.100.2") as second:
        assert (await second.get("/health")).status_code == 200


@pytest.mark.parametrize("settings", [UNE_REQUETE_PAR_SECONDE], indirect=True)
async def test_deux_applications_ne_partagent_aucun_compteur(settings: Settings) -> None:
    """Le compteur appartient à l'application, jamais au module.

    Un compteur de module survivrait d'une application à l'autre : le quota qu'un test épuise
    serait refusé au suivant. `/version` ne lit que les réglages, d'où l'absence de cycle de vie.
    """
    async with _client_depuis(create_app(settings), "198.51.100.1") as premiere:
        assert (await premiere.get("/version")).status_code == 200
        assert (await premiere.get("/version")).status_code == 429

    async with _client_depuis(create_app(settings), "198.51.100.1") as seconde:
        assert (await seconde.get("/version")).status_code == 200


async def test_une_fenetre_close_ne_reste_pas_en_memoire(
    settings: Settings, app: FastAPI, horloge: Horloge
) -> None:
    """Cent adresses passent dans une fenêtre ; une fois celle-ci close, il n'en reste aucune.

    Sans purge, chaque adresse jamais vue garderait sa clé pour toujours : la mémoire de l'api
    grandirait avec le nombre de clients distincts, sans borne.
    """
    for numero in range(100):
        async with _client_depuis(app, f"198.51.100.{numero}") as client:
            await client.get("/version")
    horloge.instant = settings.rate_limit_ip_window_seconds

    async with _client_depuis(app, "192.0.2.1") as client:
        await client.get("/version")

    assert compteurs(app) == ["ip:192.0.2.1"]


ECHEANCES = {
    "premier-refus": [(0, None), (0, None), (20, 40)],
    "refus-suivant": [(0, None), (0, None), (20, 40), (30, 30)],
    "passage-accepte-apres-un-autre": [(0, None), (10, None), (20, 40)],
    "fenetre-neuve-apres-cloture": [(0, None), (0, None), (60, None), (60, None), (90, 30)],
    "purge-a-l-echeance": [(0, None), (0, None), (59.5, 1), (60, None)],
}
"""Chaque chemin qui lit l'échéance d'une fenêtre, en passages `(instant, délai rendu)`.

Quota 2, fenêtre de 60 s. Dénombrés le 13 décembre 2026 dans `FixedWindowCounter.hit` et
`_drop_closed` : cinq chemins. L'échéance se lit au premier refus et à chaque refus suivant ; un
passage accepté après un autre ne la déplace pas ; une fenêtre close en ouvre une neuve, à sa
propre échéance ; la purge la lit pour fermer. Avant ce test, deux fuyaient — le refus suivant et
le passage accepté après un autre : une échéance recalculée à chaque passage laissait la suite
verte (mesuré à la relecture de `a5840cf`).
"""


@pytest.mark.parametrize("passages", ECHEANCES.values(), ids=ECHEANCES)
def test_chaque_lecture_de_l_echeance_vient_de_l_ouverture_de_la_fenetre(
    passages: list[tuple[float, int | None]],
) -> None:
    """Le délai rendu se compte toujours depuis le premier passage de la fenêtre — jamais depuis un
    passage ultérieur, accepté ou refusé."""
    horloge = Horloge()
    compteur = FixedWindowCounter(clock=horloge)
    rendus = []
    for instant, _ in passages:
        horloge.instant = instant
        rendus.append(compteur.hit("cle", quota=2, window=60))

    assert rendus == [attendu for _, attendu in passages]


REMBOURSEMENTS: dict[str, list[tuple[float, str, int | None]]] = {
    "fenetre-ouverte": [(0, "a", None), (0, "-a", None), (20, "a", None), (20, "a", 40)],
    "fenetre-close": [(0, "a", None), (60, "-a", None), (60, "a", None), (60, "a", 60)],
    "cle-absente": [(0, "-a", None), (0, "a", None), (0, "a", 60)],
    "plus-de-rendus-que-de-passages": [
        *[(0, "a", None), (0, "-a", None), (0, "-a", None)],
        *[(0, "a", None), (0, "a", 60)],
    ],
    "autre-cle": [(0, "a", None), (0, "b", None), (0, "-b", None), (0, "a", 60)],
    "passages-refuses": [
        *[(0, "a", None), (0, "a", 60), (0, "a", 60)],
        *[(0, "-a", None), (0, "a", None)],
    ],
}
"""Des passages et des remboursements — `-a` en rend un à `a` —, et ce que rend chaque passage.
Quota 1, fenêtre de 60 s."""


@pytest.mark.parametrize("gestes", REMBOURSEMENTS.values(), ids=REMBOURSEMENTS)
def test_un_passage_rendu_ne_compte_plus_et_la_fenetre_garde_son_echeance(
    gestes: list[tuple[float, str, int | None]],
) -> None:
    horloge = Horloge()
    compteur = FixedWindowCounter(clock=horloge)
    rendus: list[int | None] = []
    for instant, geste, _ in gestes:
        horloge.instant = instant
        if geste.startswith("-"):
            compteur.refund(geste[1:])
            rendus.append(None)
        else:
            rendus.append(compteur.hit(geste, quota=1, window=60))

    assert rendus == [attendu for _, _, attendu in gestes]


def test_un_passage_se_rend_au_compte_et_a_l_action_qui_l_ont_pris(settings: Settings) -> None:
    requete = Request({"type": "http", "app": create_app(settings)})
    compte, autre = uuid.uuid4(), uuid.uuid4()

    def passe(action: str, account_id: uuid.UUID) -> bool:
        try:
            limit_per_account(requete, action, account_id, quota=1, window=60)
        except RateLimited:
            return False
        return True

    couples = [("essai", compte), ("essai", autre), ("voisine", compte)]
    assert [passe(*couple) for couple in couples] == [True] * 3

    refund_per_account(requete, "essai", compte)

    assert [passe(*couple) for couple in couples] == [True, False, False]


@pytest.mark.parametrize(
    ("confiance", "comptee"),
    [(PROXY, DERRIERE_LE_PROXY), ("192.0.2.1", PROXY)],
    ids=["pair-de-confiance", "pair-inconnu"],
)
async def test_l_en_tete_du_proxy_n_est_lu_que_derriere_un_proxy_de_confiance(
    app: FastAPI, confiance: str, comptee: str
) -> None:
    """La frontière de confiance est celle d'uvicorn, et le limiteur en hérite sans la relire.

    Même requête, même en-tête, deux listes de confiance : l'adresse comptée bascule de celle
    qu'annonce `X-Forwarded-For` à celle du pair qui l'a envoyée. Le montage passe par le vrai
    `ProxyHeadersMiddleware`, seul endroit du projet qui décide à qui l'on croit — un double
    prouverait seulement que le double fonctionne.
    """
    # uvicorn et Starlette décrivent le même protocole ASGI avec deux vocabulaires que mypy ne
    # réconcilie pas : l'application entre dans le middleware et en ressort par un cast.
    # `ASGI3Application` est le nom que porte la signature du middleware.
    derriere_le_proxy = ProxyHeadersMiddleware(
        cast("ASGI3Application", app), trusted_hosts=confiance
    )

    async with _client_depuis(cast(ASGIApp, derriere_le_proxy), PROXY) as client:
        await client.get("/health", headers={"X-Forwarded-For": DERRIERE_LE_PROXY})

    assert compteurs(app) == [f"ip:{comptee}"]


@pytest.fixture
def dimension_factice(monkeypatch: pytest.MonkeyPatch) -> None:
    """Ajoute un axe de limitation à la table, sans toucher au middleware.

    Sa clé vient d'un en-tête plutôt que du réseau : c'est ce qui permet à un même client de se
    présenter tantôt avec une clé, tantôt sans.
    """
    monkeypatch.setitem(
        rate_limit.DIMENSIONS,
        "factice",
        Dimension(
            key=lambda requete: requete.headers.get(EN_TETE_FACTICE),
            quota=lambda _: 1,
            window=lambda _: 60,
        ),
    )


async def test_une_dimension_ajoutee_a_la_table_limite_sans_modifier_le_middleware(
    dimension_factice: None, client: AsyncClient
) -> None:
    """Ajouter un axe, c'est ajouter une entrée.

    L'axe `ip` reste loin de son quota : c'est bien la dimension inventée qui refuse.
    """
    entete = {EN_TETE_FACTICE: "abonne-42"}

    assert (await client.get("/health", headers=entete)).status_code == 200
    refuse = await client.get("/health", headers=entete)

    assert refuse.status_code == 429


async def test_une_cle_absente_ne_compte_sur_aucun_axe(
    dimension_factice: None, app: FastAPI, client: AsyncClient
) -> None:
    """Une dimension qui ne s'applique pas à la requête la laisse passer sans compteur.

    C'est le cas d'un axe « compte » sur une requête anonyme : rien ne doit être créé sous son
    nom, sans quoi tous les anonymes partageraient un compteur.
    """
    for _ in range(3):
        assert (await client.get("/health")).status_code == 200

    assert compteurs(app) == [COMPTEUR_LOCAL]


ROUTES_DE_CONNEXION = {
    "/v1/auth/nonce": 200,
    "/v1/auth/google": 422,
    "/v1/compte/suppression-web": 422,
}
"""Les routes anonymes qui présentent un jeton Google, ou en préparent un, et ce qu'y rend un
`POST` sans corps quand il est servi : un nonce, ou le refus d'un corps absent — jamais le
limiteur."""


def test_chaque_chemin_de_la_dimension_de_connexion_est_une_route_de_l_application(
    settings: Settings,
) -> None:
    """Un chemin mal écrit dans la table ne limiterait rien, et rien ne le signalerait.

    Les chemins se lisent dans le schéma OpenAPI, pas dans `app.routes` : FastAPI 0.166 y range un
    routeur inclus tel quel (`_IncludedRouter`, sans `path`), sans en aplatir les routes.
    """
    chemins = set(create_app(settings).openapi()["paths"])

    assert rate_limit.SIGN_IN_PATHS <= chemins


def test_la_dimension_de_connexion_porte_les_routes_anonymes_de_connexion() -> None:
    """La table, en littéraux."""
    assert set(rate_limit.SIGN_IN_PATHS) == set(ROUTES_DE_CONNEXION)


@pytest.mark.parametrize(
    ("route", "autre"),
    [(route, [*ROUTES_DE_CONNEXION][i - 1]) for i, route in enumerate(ROUTES_DE_CONNEXION)],
)
async def test_la_21e_requete_d_une_adresse_sur_une_route_de_connexion_rend_429(
    app: FastAPI, horloge: Horloge, route: str, autre: str
) -> None:
    """20 par minute, par adresse **et par route** (ADR `backend-09`, décision 4).

    L'autre route de la même adresse reste servie, et la même route d'une autre adresse aussi.
    """
    async with _client_depuis(app, "198.51.100.7") as client:
        for _ in range(20):
            assert (await client.post(route)).status_code == ROUTES_DE_CONNEXION[route]
        refuse = await client.post(route)
        assert (await client.post(autre)).status_code == ROUTES_DE_CONNEXION[autre]

    async with _client_depuis(app, "198.51.100.8") as voisin:
        assert (await voisin.post(route)).status_code == ROUTES_DE_CONNEXION[route]

    assert refuse.status_code == 429
    assert refuse.headers["Retry-After"] == "60"
    assert refuse.json() == refus("trop_de_requetes")


async def test_le_cycle_de_vie_traverse_le_limiteur_sans_etre_compte(settings: Settings) -> None:
    """uvicorn fait traverser le cycle de vie à toute la pile, exactement comme une requête.

    La fixture `app` ne le montre pas : elle entre dans `router.lifespan_context`, donc en aval
    des middlewares. C'est ici qu'on parle à l'application entière, comme le serveur le fait —
    et sans la sortie anticipée du limiteur, `Request(scope)` refuserait un scope qui n'est pas
    une requête HTTP, et l'api ne démarrerait jamais.
    """
    application = create_app(settings)
    entrees = iter([{"type": "lifespan.startup"}, {"type": "lifespan.shutdown"}])
    reponses: list[str] = []

    async def receive() -> Message:
        return next(entrees)

    async def send(message: Message) -> None:
        reponses.append(message["type"])

    await application({"type": "lifespan"}, receive, send)

    assert reponses == ["lifespan.startup.complete", "lifespan.shutdown.complete"]
    assert compteurs(application) == []


def test_l_api_est_bien_servie_derriere_le_middleware_de_proxy() -> None:
    """La frontière de confiance n'existe que si le serveur enveloppe vraiment l'application.

    Tout ce qui précède éprouve l'algorithme d'uvicorn en construisant le middleware à la main ;
    rien ne prouvait qu'il enveloppe vraiment CETTE application. On la charge donc par son point
    d'entrée réel et on regarde ce qui en sort : `ProxyHeadersMiddleware` est le dernier emballage
    posé par `Config.load`, donc le plus externe.

    Ce que la garde couvre : uvicorn changeant son défaut `proxy_headers`, ou une fabrique que
    `Config.load` envelopperait autrement. Ce qu'elle ne couvre **pas** : un `--no-proxy-headers`
    ajouté au `command:` du compose, que ce test ne lit pas. Cette régression-là ne s'attrape qu'à
    la relecture du diff — et elle coûterait cher : l'api compterait l'adresse interne de caddy
    pour tous les joueurs, « et le premier joueur actif bloquerait les autres » (cadrage §13.7).
    """
    config = Config("arpendo_api.main:create_app", factory=True)
    config.load()

    assert isinstance(config.loaded_app, ProxyHeadersMiddleware)


def _lancements() -> list[Any]:
    """Ce qui décide du nombre de processus du paquet : l'image, et chaque service qui la lance.

    Le Dockerfile entier, commentaires ôtés — son `CMD` comme ses `ENV` ; pour chaque service du
    paquet de chaque compose, sa commande et les noms de son environnement.
    """
    lancements = [pytest.param(instructions_du_dockerfile(), id="Dockerfile")]
    for compose in COMPOSES:
        for nom, bloc in sorted(services_du_paquet(compose).items()):
            texte = " ".join(map(str, [bloc.get("command", ""), *bloc.get("environment", {})]))
            lancements.append(pytest.param(texte, id=f"{compose.name}-{nom}"))
    return lancements


@pytest.mark.parametrize("lancement", _lancements())
def test_le_paquet_tourne_sur_un_seul_processus(lancement: str) -> None:
    """Le compteur du limiteur n'est juste que pour un processus unique (ADR `backend-01`).

    Rien dans le code ne peut le voir : chaque processus démarrerait sans erreur avec son propre
    compteur, et la suite resterait verte. Seule la lecture de ce qui lance le paquet le tient.
    """
    trouves = [forme for forme in LANCEMENTS_MULTIPROCESSUS if forme in lancement]

    assert not trouves, (
        f"{trouves} lancerait uvicorn sur plusieurs processus : le limiteur compte en mémoire, "
        "chaque processus tiendrait son propre compteur et le quota serait multiplié"
    )


def test_la_lecture_des_lancements_voit_la_commande_de_l_image() -> None:
    """Témoin du test précédent : un Dockerfile mal lu rendrait son absence verte sans rien lire."""
    assert "uvicorn" in instructions_du_dockerfile(), (
        "témoin : le `CMD` du Dockerfile n'est plus lu"
    )
