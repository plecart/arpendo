"""Les routes de la partie (décision 8 de #190) : lire sa partie active, en créer une, vérifier un
code, rejoindre, quitter — et le débit des codes inconnus. Celles du résultat : `test_resultat.py`.
"""

import asyncio
import uuid
from collections.abc import Awaitable, Callable
from datetime import datetime, timedelta
from typing import Any

import pytest
from conftest import (
    Horloge,
    HorlogeUtc,
    Inscrire,
    Ouvrir,
    autorisation,
    creer_partie,
    refus,
    rejoindre_partie,
    remplir_partie,
    routes_v1,
    sub_neuf,
)
from fastapi import FastAPI
from httpx import AsyncClient, Response

from arpendo_api.core.fixed_window import FixedWindowCounter
from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.partie import routes
from arpendo_api.domains.partie.participation import taken_colors

DEMI_HEURE = 1_800
JOUR = 86_400

CODE_INCONNU = "K7MP2Q"

AUCUNE_PARTIE = {"partie": None, "avertissement_lu": False, "resultat_a_voir": None}


class Joueur:
    """Un joueur inscrit, et les gestes de l'app sur l'api."""

    def __init__(self, client: AsyncClient, settings: Settings, session: OpenedSession) -> None:
        self.session = session
        self._client = client
        self._en_tetes = autorisation(settings, session)

    async def envoyer(self, methode: str, chemin: str, **contenu: Any) -> Response:
        return await self._client.request(methode, chemin, headers=self._en_tetes, **contenu)

    async def lire(self) -> Response:
        return await self.envoyer("GET", "/v1/partie")

    async def creer(self, duree: int = JOUR, couleur: int = 1) -> Response:
        corps = {"duration_seconds": duree, "color_id": couleur}
        return await self.envoyer("POST", "/v1/partie", json=corps)

    async def verifier(self, code: str) -> Response:
        return await self.envoyer("GET", "/v1/invitation", params={"code": code})

    async def rejoindre(self, code: str, couleur: int = 2) -> Response:
        corps = {"code": code, "color_id": couleur}
        return await self.envoyer("POST", "/v1/invitation", json=corps)

    async def quitter(self, partie: object) -> Response:
        return await self.envoyer("PUT", f"/v1/partie/{partie}/depart")


Arriver = Callable[[], Awaitable[Joueur]]
"""Fait arriver un joueur neuf, inscrit et connecté."""


@pytest.fixture
def arriver(client: AsyncClient, settings: Settings, inscrire: Inscrire) -> Arriver:
    async def arriver_un() -> Joueur:
        return Joueur(client, settings, await inscrire())

    return arriver_un


def test_les_routes_de_la_partie_sont_celles_ci_et_aucune_n_en_clot_une(app: FastAPI) -> None:
    """Une partie vidée de ses joueurs se clôt au worker (cadrage §4.5). Le préfixe prend aussi
    `/v1/parties` : une route de clôture y rougirait."""
    servies = {r for r in routes_v1(app) if r[1].startswith(("/v1/partie", "/v1/invitation"))}

    assert servies == {
        ("GET", "/v1/partie"),
        ("POST", "/v1/partie"),
        ("GET", "/v1/invitation"),
        ("POST", "/v1/invitation"),
        ("PUT", "/v1/partie/{game_id}/depart"),
        ("GET", "/v1/partie/{game_id}/activite"),
        ("GET", "/v1/partie/{game_id}/etat"),
        ("GET", "/v1/partie/{game_id}/flux"),
        ("GET", "/v1/partie/{game_id}/resultat"),
        ("PUT", "/v1/partie/{game_id}/resultat/vu"),
    }


# ─── Créer, puis relire ───────────────────────────────────────────────────────


async def test_creer_rend_la_partie_et_y_fait_entrer_son_createur(
    arriver: Arriver, horloge_utc: HorlogeUtc
) -> None:
    joueur = await arriver()

    reponse = await joueur.creer(DEMI_HEURE, couleur=4)

    partie = reponse.json()
    assert reponse.status_code == 201
    assert datetime.fromisoformat(partie["ends_at"]) == horloge_utc.instant + timedelta(minutes=30)
    assert {nom: partie[nom] for nom in partie if nom not in ("id", "code", "ends_at")} == {
        "steal_cooldown_seconds": 180,
        "color_id": 4,
        "pattern_id": "plein",
    }
    lue = await joueur.lire()
    assert (lue.status_code, lue.json()) == (200, {**AUCUNE_PARTIE, "partie": partie})


async def test_une_partie_se_relit_apres_une_nouvelle_connexion(
    client: AsyncClient, settings: Settings, inscrire: Inscrire, ouvrir: Ouvrir
) -> None:
    sub = sub_neuf()
    partie = (await Joueur(client, settings, await inscrire(sub)).creer()).json()

    reconnecte = Joueur(client, settings, await ouvrir(sub))

    assert (await reconnecte.lire()).json()["partie"] == partie


async def test_sans_partie_active_la_lecture_rend_null(
    arriver: Arriver, horloge_utc: HorlogeUtc
) -> None:
    joueur = await arriver()
    jamais_entre = await joueur.lire()
    partie = (await joueur.creer(DEMI_HEURE)).json()["id"]
    horloge_utc.instant += timedelta(seconds=DEMI_HEURE)
    echue = await joueur.lire()

    assert (jamais_entre.status_code, jamais_entre.json()) == (200, AUCUNE_PARTIE)
    assert (echue.status_code, echue.json()) == (200, {**AUCUNE_PARTIE, "resultat_a_voir": partie})


async def test_un_joueur_en_partie_n_en_cree_pas_une_seconde(arriver: Arriver) -> None:
    joueur = await arriver()
    partie = (await joueur.creer()).json()

    reponse = await joueur.creer()

    assert (reponse.status_code, reponse.json()) == (409, refus("deja_dans_une_partie"))
    assert (await joueur.lire()).json()["partie"] == partie


# ─── Vérifier un code, puis rejoindre ─────────────────────────────────────────


async def test_un_code_rend_les_couleurs_prises_puis_fait_entrer_le_joueur(
    app: FastAPI, arriver: Arriver
) -> None:
    createur, invite, joueur = await arriver(), await arriver(), await arriver()
    partie = (await createur.creer(couleur=3)).json()
    await rejoindre_partie(app, invite.session, partie["code"], 1)

    verifie = await joueur.verifier(partie["code"])
    entre = await joueur.rejoindre(partie["code"], couleur=2)

    assert (verifie.status_code, verifie.json()) == (200, {"couleurs_prises": [1, 3]})
    assert (entre.status_code, entre.json()) == (200, {**partie, "color_id": 2})
    assert (await joueur.lire()).json()["partie"] == entre.json()


REFUS = {
    "deja_dans_une_partie": 409,
    "code_inconnu": 404,
    "partie_terminee": 409,
    "partie_complete": 409,
}
"""Les refus que partagent la vérification d'un code et le rejoint."""


async def _code_qui_rend(
    code: str, app: FastAPI, inscrire: Inscrire, horloge: HorlogeUtc, joueur: Joueur
) -> str:
    """Prépare la partie que ce joueur ne pourra pas rejoindre, et rend le code à saisir."""
    if code == "code_inconnu":
        return CODE_INCONNU
    createur = joueur.session if code == "deja_dans_une_partie" else await inscrire()
    partie = await creer_partie(app, createur, DEMI_HEURE)
    if code == "partie_complete":
        await remplir_partie(app, inscrire, partie.code, range(2, 11))
    if code == "partie_terminee":
        horloge.instant += timedelta(seconds=DEMI_HEURE)
    return partie.code


@pytest.mark.parametrize(("code", "statut"), REFUS.items(), ids=REFUS)
async def test_un_code_qui_ne_se_rejoint_pas_rend_son_refus_a_la_verification_et_au_rejoint(
    app: FastAPI,
    inscrire: Inscrire,
    arriver: Arriver,
    horloge_utc: HorlogeUtc,
    code: str,
    statut: int,
) -> None:
    joueur = await arriver()
    saisie = await _code_qui_rend(code, app, inscrire, horloge_utc, joueur)
    avant = (await joueur.lire()).json()

    reponses = [await joueur.verifier(saisie), await joueur.rejoindre(saisie)]

    assert [(r.status_code, r.json()) for r in reponses] == [(statut, refus(code))] * 2
    assert (await joueur.lire()).json() == avant


async def test_une_couleur_prise_entre_temps_laisse_choisir_une_autre(arriver: Arriver) -> None:
    code = (await (await arriver()).creer(couleur=2)).json()["code"]
    joueur = await arriver()

    reponse = await joueur.rejoindre(code, couleur=2)

    assert (reponse.status_code, reponse.json()) == (409, refus("couleur_prise"))
    assert (await joueur.lire()).json() == AUCUNE_PARTIE
    assert (await joueur.rejoindre(code, couleur=3)).status_code == 200


CORPS: dict[str, dict[str, Any]] = {
    "/v1/partie": {"duration_seconds": JOUR, "color_id": 1},
    "/v1/invitation": {"code": CODE_INCONNU, "color_id": 1},
}
"""Un corps bien formé de chaque `POST`."""

ABSENT = object()

MALFORMES: list[tuple[str, str, object]] = [
    *[(chemin, "color_id", v) for chemin in CORPS for v in (0, 11, "1", True, None, ABSENT)],
    *[("/v1/partie", "duration_seconds", v) for v in (1_801, 0, "1800", None, ABSENT)],
    *[("/v1/invitation", "code", v) for v in (1, None, ABSENT)],
]
"""Chaque champ hors de sa liste, d'un autre type, ou absent."""


@pytest.mark.parametrize(("chemin", "champ", "valeur"), MALFORMES)
async def test_un_corps_malforme_rend_422_et_n_ecrit_rien(
    arriver: Arriver, chemin: str, champ: str, valeur: object
) -> None:
    joueur = await arriver()
    corps = {n: v for n, v in {**CORPS[chemin], champ: valeur}.items() if v is not ABSENT}

    reponse = await joueur.envoyer("POST", chemin, json=corps)

    assert (reponse.status_code, reponse.json()) == (422, refus("requete_invalide"))
    assert (await joueur.lire()).json() == AUCUNE_PARTIE


async def test_une_verification_sans_code_rend_422(arriver: Arriver) -> None:
    reponse = await (await arriver()).envoyer("GET", "/v1/invitation")

    assert (reponse.status_code, reponse.json()) == (422, refus("requete_invalide"))


# ─── Quitter ──────────────────────────────────────────────────────────────────


async def test_quitter_rend_le_joueur_au_menu_et_se_rejoue(arriver: Arriver) -> None:
    joueur = await arriver()
    partie = (await joueur.creer()).json()["id"]

    depart, rejoue = await joueur.quitter(partie), await joueur.quitter(partie)

    assert [(r.status_code, r.content) for r in (depart, rejoue)] == [(204, b"")] * 2
    assert (await joueur.lire()).json() == AUCUNE_PARTIE


@pytest.mark.parametrize("partie", ["inconnue", "d-un-autre", "d-un-autre-et-finie"])
async def test_un_non_participant_recoit_le_meme_refus_que_la_partie_existe_ou_non(
    arriver: Arriver, horloge_utc: HorlogeUtc, partie: str
) -> None:
    joueur = await arriver()
    visee: object = uuid.uuid4()
    if partie != "inconnue":
        visee = (await (await arriver()).creer(DEMI_HEURE)).json()["id"]
    if partie == "d-un-autre-et-finie":
        horloge_utc.instant += timedelta(seconds=DEMI_HEURE)

    reponse = await joueur.quitter(visee)

    assert (reponse.status_code, reponse.json()) == (403, refus("non_participant"))


async def test_une_partie_au_terme_ne_se_quitte_plus(
    arriver: Arriver, horloge_utc: HorlogeUtc
) -> None:
    joueur = await arriver()
    partie = (await joueur.creer(DEMI_HEURE)).json()["id"]
    horloge_utc.instant += timedelta(seconds=DEMI_HEURE)

    reponse = await joueur.quitter(partie)

    assert (reponse.status_code, reponse.json()) == (409, refus("partie_terminee"))


async def test_quitter_une_partie_mal_nommee_rend_422(arriver: Arriver) -> None:
    reponse = await (await arriver()).quitter("K7MP2Q")

    assert (reponse.status_code, reponse.json()) == (422, refus("requete_invalide"))


# ─── Le débit des codes inconnus ──────────────────────────────────────────────


@pytest.fixture
def horloge(app: FastAPI) -> Horloge:
    """Substitue au compteur de l'application un compteur neuf, réglé sur une horloge à la main."""
    horloge = Horloge()
    app.state.rate_counter = FixedWindowCounter(clock=horloge)
    return horloge


async def _chercher_au_hasard(joueur: Joueur, fois: int) -> list[int]:
    """Des codes inconnus, une vérification sur deux, un rejoint sur deux ; rend les statuts."""
    gestes = [joueur.verifier, joueur.rejoindre]
    return [(await gestes[i % 2](CODE_INCONNU)).status_code for i in range(fois)]


async def test_le_onzieme_code_inconnu_de_l_heure_est_refuse_puis_tout_autre_code(
    arriver: Arriver, horloge: Horloge
) -> None:
    connu = (await (await arriver()).creer()).json()["code"]
    joueur, voisin = await arriver(), await arriver()
    assert await _chercher_au_hasard(joueur, 10) == [404] * 10
    horloge.instant = 600.0

    refuses = [
        await geste(code)
        for code in (CODE_INCONNU, connu)
        for geste in (joueur.verifier, joueur.rejoindre)
    ]

    assert [(r.status_code, r.json(), r.headers["Retry-After"]) for r in refuses] == [
        (429, refus("trop_de_requetes"), "3000")
    ] * 4
    assert (await voisin.verifier(connu)).status_code == 200
    horloge.instant = 3_600.0
    assert (await joueur.verifier(CODE_INCONNU)).status_code == 404
    assert (await joueur.rejoindre(connu)).status_code == 200


async def test_un_code_connu_se_verifie_onze_fois_sans_entamer_le_debit(arriver: Arriver) -> None:
    code = (await (await arriver()).creer()).json()["code"]
    joueur = await arriver()

    assert [(await joueur.verifier(code)).status_code for _ in range(11)] == [200] * 11
    assert await _chercher_au_hasard(joueur, 11) == [404] * 10 + [429]


@pytest.mark.parametrize(
    "code", [*(code for code in REFUS if code != "code_inconnu"), "couleur_prise"]
)
async def test_un_autre_refus_n_entame_pas_le_debit(
    app: FastAPI, inscrire: Inscrire, arriver: Arriver, horloge_utc: HorlogeUtc, code: str
) -> None:
    joueur = await arriver()
    saisie = await _code_qui_rend(code, app, inscrire, horloge_utc, joueur)

    reponses = [await joueur.rejoindre(saisie, couleur=1) for _ in range(11)]

    assert [(r.status_code, r.json()) for r in reponses] == [(409, refus(code))] * 11


@pytest.mark.parametrize("geste", [Joueur.verifier, Joueur.rejoindre])
async def test_une_rafale_simultanee_de_codes_inconnus_ne_passe_pas_le_debit(
    arriver: Arriver, geste: Callable[[Joueur, str], Awaitable[Response]]
) -> None:
    joueur = await arriver()

    reponses = await asyncio.gather(*(geste(joueur, CODE_INCONNU) for _ in range(15)))

    assert sorted(r.status_code for r in reponses) == [404] * 10 + [429] * 5


async def test_un_code_connu_refuse_pendant_une_lecture_en_cours_ne_laisse_rien_au_debit(
    arriver: Arriver, monkeypatch: pytest.MonkeyPatch
) -> None:
    """La dixième place est prise le temps d'une lecture, qu'on retient ; le passage qu'elle fait
    refuser ne compte pas."""
    code = (await (await arriver()).creer()).json()["code"]
    joueur = await arriver()
    assert await _chercher_au_hasard(joueur, 9) == [404] * 9
    commencee, reprise = asyncio.Event(), asyncio.Event()

    async def lecture_retenue(*arguments: Any) -> list[int]:
        commencee.set()
        await reprise.wait()
        return await taken_colors(*arguments)

    monkeypatch.setattr(routes, "taken_colors", lecture_retenue)
    premiere = asyncio.create_task(joueur.verifier(code))
    await asyncio.wait_for(commencee.wait(), 5)
    refusee = await asyncio.wait_for(joueur.verifier(code), 5)
    reprise.set()

    assert (refusee.status_code, (await premiere).status_code) == (429, 200)
    assert (await joueur.verifier(code)).status_code == 200
