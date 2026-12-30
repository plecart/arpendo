"""Le résultat d'une partie finie (#192, décisions 7, 8 et 11) : le nommer au joueur qui ne l'a pas
vu, le lire, le marquer vu.

Sans jeton ou sans pseudo, `test_porte_derobee.py` éprouve ces routes avec toutes les autres."""

import uuid
from collections.abc import Awaitable, Callable
from datetime import datetime, timedelta
from typing import Any

import pytest
from conftest import (
    HorlogeUtc,
    Inscrire,
    Ouvrir,
    autorisation,
    creer_partie,
    fabrique_de,
    faire_partir,
    participations_de,
    refus,
    rejoindre_partie,
    statut_de,
    sub_neuf,
)
from fastapi import FastAPI
from httpx import AsyncClient, Response
from lots import (
    REPUBLIQUE,
    TEMPLE,
    clore,
    jouer_une_partie,
    marcher,
    neutraliser,
    participation,
)

from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.compte.suppression import delete_account
from arpendo_api.domains.partie.participation import ActiveGame

DEMI_HEURE = 1_800

Envoyer = Callable[..., Awaitable[Response]]
"""Une requête de ce joueur sur une route de la partie."""


@pytest.fixture
def envoyer(client: AsyncClient, settings: Settings) -> Envoyer:
    async def envoyer_une(joueur: OpenedSession, methode: str = "GET", suite: str = "") -> Response:
        en_tetes = autorisation(settings, joueur)
        return await client.request(methode, f"/v1/partie{suite}", headers=en_tetes)

    return envoyer_une


def ligne(
    player_game_id: uuid.UUID,
    pseudo: str | None,
    couleur: int,
    tuiles: int,
    rang: int,
    moi: bool = False,
) -> dict[str, Any]:
    """Une ligne du résultat, telle que la route la rend."""
    return {
        "player_game_id": str(player_game_id),
        "pseudo": pseudo,
        "color_id": couleur,
        "pattern_id": "plein",
        "tuiles": tuiles,
        "score": 100 * tuiles,
        "rang": rang,
        "moi": moi,
    }


# ─── Le résultat à voir ───────────────────────────────────────────────────────


async def test_le_resultat_est_a_voir_des_le_terme_sans_attendre_la_cloture(
    envoyer: Envoyer, moi: OpenedSession, commune: ActiveGame, horloge_utc: HorlogeUtc
) -> None:
    horloge_utc.instant = commune.ends_at - timedelta(microseconds=1)
    avant = (await envoyer(moi)).json()
    horloge_utc.instant = commune.ends_at
    au_terme = (await envoyer(moi)).json()

    assert (avant["partie"]["id"], avant["resultat_a_voir"]) == (str(commune.id), None)
    assert (au_terme["partie"], au_terme["resultat_a_voir"]) == (None, str(commune.id))


@pytest.mark.parametrize("fin", ["ended_by_timer", "abandoned"])
async def test_une_partie_quittee_n_a_aucun_resultat_a_voir(
    app: FastAPI,
    envoyer: Envoyer,
    inscrire: Inscrire,
    moi: OpenedSession,
    commune: ActiveGame,
    horloge_utc: HorlogeUtc,
    fin: str,
) -> None:
    """Abandonnée, elle n'en a pour personne : chacun l'a quittée (décision 11)."""
    if fin == "ended_by_timer":
        await rejoindre_partie(app, await inscrire(), commune.code, 2)
    await faire_partir(app, moi, commune)
    horloge_utc.instant = commune.ends_at
    await clore(app, commune)
    await neutraliser(app)

    assert await statut_de(app, commune) == fin, "témoin"
    assert (await envoyer(moi)).json()["resultat_a_voir"] is None


async def test_de_deux_resultats_non_vus_le_plus_recent_passe_le_premier(
    app: FastAPI,
    envoyer: Envoyer,
    moi: OpenedSession,
    commune: ActiveGame,
    horloge_utc: HorlogeUtc,
) -> None:
    """Et une partie en cours n'en cache aucun."""
    horloge_utc.instant = commune.ends_at
    recente = await creer_partie(app, moi, DEMI_HEURE)
    en_partie = (await envoyer(moi)).json()
    horloge_utc.instant = recente.ends_at
    finies = (await envoyer(moi)).json()

    assert (en_partie["partie"]["id"], en_partie["resultat_a_voir"]) == (
        str(recente.id),
        str(commune.id),
    )
    assert finies["resultat_a_voir"] == str(recente.id)


async def test_vu_il_n_est_plus_a_voir_de_quelque_telephone_que_ce_soit(
    app: FastAPI,
    envoyer: Envoyer,
    inscrire: Inscrire,
    ouvrir: Ouvrir,
    horloge_utc: HorlogeUtc,
) -> None:
    """Le résultat plus ancien, jamais vu, prend alors sa place."""
    sub = sub_neuf()
    joueur = await inscrire(sub)
    ancienne = await creer_partie(app, joueur, DEMI_HEURE)
    horloge_utc.instant = ancienne.ends_at
    recente = await creer_partie(app, joueur, DEMI_HEURE)
    horloge_utc.instant = recente.ends_at
    for partie in (ancienne, recente):
        await clore(app, partie)
    apres_la_cloture = (await envoyer(joueur)).json()["resultat_a_voir"]

    vu = await envoyer(joueur, "PUT", f"/{recente.id}/resultat/vu")
    autre_telephone = await ouvrir(sub)
    ensuite = (await envoyer(autre_telephone)).json()["resultat_a_voir"]
    await envoyer(autre_telephone, "PUT", f"/{ancienne.id}/resultat/vu")

    assert (vu.status_code, vu.content) == (204, b"")
    assert (apres_la_cloture, ensuite) == (str(recente.id), str(ancienne.id))
    assert (await envoyer(autre_telephone)).json()["resultat_a_voir"] is None


async def test_le_marquer_vu_deux_fois_rend_le_meme_succes_et_garde_la_premiere_date(
    app: FastAPI,
    envoyer: Envoyer,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    horloge_utc: HorlogeUtc,
) -> None:
    """Celle du seul joueur qui l'a vu."""
    await clore(app, commune)
    horloge_utc.instant = premiere = commune.ends_at + timedelta(minutes=1)
    reponses = [await envoyer(moi, "PUT", f"/{commune.id}/resultat/vu")]
    horloge_utc.instant += timedelta(days=1)
    reponses.append(await envoyer(moi, "PUT", f"/{commune.id}/resultat/vu"))

    assert [r.status_code for r in reponses] == [204, 204]
    assert {p.color_id: p.result_seen_at for p in await participations_de(app, commune)} == {
        1: premiere,
        2: None,
    }


# ─── Le résultat ──────────────────────────────────────────────────────────────


async def test_le_resultat_rend_une_ligne_par_joueur_present_dans_l_ordre_du_classement(
    app: FastAPI,
    envoyer: Envoyer,
    inscrire: Inscrire,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
) -> None:
    """Chloé, partie puis revenue, n'a que la ligne de son retour, et la voit marquée. Une autre
    partie close n'y ajoute rien."""
    chloe, revenue = await jouer_une_partie(app, inscrire, moi, alice, commune)
    a_moi, a_alice = await participation(app, moi), await participation(app, alice)
    for partie in (commune, await creer_partie(app, await inscrire())):
        await clore(app, partie)

    a_mes_yeux, aux_siens = [
        await envoyer(joueur, suite=f"/{commune.id}/resultat") for joueur in (moi, chloe)
    ]

    assert (a_mes_yeux.status_code, a_mes_yeux.json()) == (
        200,
        {
            "lignes": [
                ligne(a_moi, moi.pseudo, 1, tuiles=3, rang=1, moi=True),
                ligne(a_alice, alice.pseudo, 2, tuiles=1, rang=2),
                ligne(revenue, chloe.pseudo, 3, tuiles=1, rang=2),
            ]
        },
    )
    assert [rendue["moi"] for rendue in aux_siens.json()["lignes"]] == [False, False, True]


async def test_un_compte_supprime_garde_sa_place_et_son_rang_sans_pseudo(
    app: FastAPI,
    envoyer: Envoyer,
    inscrire: Inscrire,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
) -> None:
    """Premier à égalité avec Alice : le suivant est troisième."""
    bob = await inscrire()
    await rejoindre_partie(app, bob, commune.code, 3)
    await marcher(app, moi, maintenant, REPUBLIQUE)
    await marcher(app, alice, maintenant, TEMPLE)
    a_moi, a_alice, a_bob = [await participation(app, j) for j in (moi, alice, bob)]
    await clore(app, commune)

    async with fabrique_de(app).begin() as session:
        await delete_account(session, moi.account_id, commune.ends_at)

    assert (await envoyer(alice, suite=f"/{commune.id}/resultat")).json()["lignes"] == [
        ligne(a_moi, None, 1, tuiles=1, rang=1),
        ligne(a_alice, alice.pseudo, 2, tuiles=1, rang=1, moi=True),
        ligne(a_bob, bob.pseudo, 3, tuiles=0, rang=3),
    ]


# ─── Les refus ────────────────────────────────────────────────────────────────

CHAQUE_ROUTE = pytest.mark.parametrize(
    ("methode", "suite"),
    [("GET", "/resultat"), ("PUT", "/resultat/vu")],
    ids=["lire", "marquer-vu"],
)


@CHAQUE_ROUTE
@pytest.mark.parametrize("close", [False, True], ids=["en-cours", "close"])
@pytest.mark.parametrize("lecteur", ["jamais-entre", "parti", "partie-inconnue"])
async def test_un_non_participant_recoit_le_meme_refus_que_la_partie_existe_ou_non(
    app: FastAPI,
    envoyer: Envoyer,
    inscrire: Inscrire,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    methode: str,
    suite: str,
    lecteur: str,
    close: bool,
) -> None:
    await faire_partir(app, alice, commune)
    if close:
        await clore(app, commune)
    joueur = {"jamais-entre": await inscrire(), "parti": alice, "partie-inconnue": moi}[lecteur]
    visee = uuid.uuid4() if lecteur == "partie-inconnue" else commune.id

    reponse = await envoyer(joueur, methode, f"/{visee}{suite}")

    assert (reponse.status_code, reponse.json()) == (403, refus("non_participant"))


@CHAQUE_ROUTE
@pytest.mark.parametrize("au_terme", [False, True], ids=["avant-le-terme", "terme-atteint"])
async def test_une_partie_qui_n_est_pas_close_n_a_pas_encore_de_resultat(
    app: FastAPI,
    envoyer: Envoyer,
    moi: OpenedSession,
    commune: ActiveGame,
    horloge_utc: HorlogeUtc,
    methode: str,
    suite: str,
    au_terme: bool,
) -> None:
    """Le marquer vu avant sa clôture le ferait manquer."""
    if au_terme:
        horloge_utc.instant = commune.ends_at

    reponse = await envoyer(moi, methode, f"/{commune.id}{suite}")

    assert (reponse.status_code, reponse.json()) == (409, refus("partie_en_cours"))
    assert [p.result_seen_at for p in await participations_de(app, commune)] == [None]


@CHAQUE_ROUTE
async def test_un_identifiant_de_partie_mal_forme_rend_422(
    envoyer: Envoyer, moi: OpenedSession, methode: str, suite: str
) -> None:
    reponse = await envoyer(moi, methode, f"/K7MP2Q{suite}")

    assert (reponse.status_code, reponse.json()) == (422, refus("requete_invalide"))
