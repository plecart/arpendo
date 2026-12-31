"""La liste des nouvelles d'une partie, `GET /v1/partie/{id}/activite` (#252, décisions 2 à 4, 8
et 9).

Ses refus et son débit sont éprouvés avec ceux de l'état (`test_etat_routes.py`), leur envoi en
direct par `test_flux_routes.py`."""

from collections.abc import Awaitable, Callable
from datetime import datetime
from typing import Any

import pytest
from conftest import (
    HorlogeUtc,
    Inscrire,
    autorisation,
    client_de,
    creer_partie,
    ecrire_au_journal,
    evenements_persistes,
    fabrique_de,
    faire_partir,
    participations_de,
    rejoindre_partie,
)
from fastapi import FastAPI
from lots import liberer, lieux_eloignes, marcher, participation, s, z
from sqlalchemy import func, select

from arpendo_api.core.journal import record_event
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.compte.suppression import delete_account
from arpendo_api.domains.partie.participation import ActiveGame
from arpendo_api.domains.territoire import neutralisation

Activite = Callable[..., Awaitable[dict[str, Any]]]
"""Le corps de la liste d'une partie — celle de `moi` —, lue par `moi`, sauf à nommer l'un ou
l'autre."""


@pytest.fixture
def activite(app: FastAPI, moi: OpenedSession, commune: ActiveGame) -> Activite:
    async def lire(joueur: OpenedSession = moi, partie: ActiveGame = commune) -> dict[str, Any]:
        en_tetes = autorisation(app.state.settings, joueur)
        async with client_de(app) as client:
            reponse = await client.get(f"/v1/partie/{partie.id}/activite", headers=en_tetes)
        assert reponse.status_code == 200
        corps: dict[str, Any] = reponse.json()
        return corps

    return lire


async def test_chaque_type_de_nouvelle_y_est_une_fois_la_plus_recente_d_abord(
    app: FastAPI,
    activite: Activite,
    inscrire: Inscrire,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
    horloge_utc: HorlogeUtc,
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    """Le corps entier est comparé : ni tuile, ni position, ni lieu, alors que la neutralisation des
    tuiles d'Alice est en cours, et rien d'une autre partie. `game_ended` s'écrit sans clore : une
    partie close refuse la lecture."""
    chloe, voisin = await inscrire(), await inscrire()
    await rejoindre_partie(app, voisin, (await creer_partie(app, await inscrire())).code, 2)
    await marcher(app, alice, maintenant, *lieux_eloignes(3))
    d_alice = str(await participation(app, alice))
    await faire_partir(app, alice, commune)
    monkeypatch.setattr(neutralisation, "BATCH_SIZE", 2)
    assert await liberer(app, commune), "témoin : une neutralisation en cours"
    await ecrire_au_journal(app, commune, "game_ending", {"minutes": 10})
    await ecrire_au_journal(app, commune, "game_ended", {"status": "ended_by_timer"})
    horloge_utc.instant += s(7)

    recue = await activite()

    creation, arrivee, depart, liberation, imminente, fin = await evenements_persistes(
        app, commune.id
    )
    assert (creation.type, liberation.type) == ("player_joined", "tiles_neutralized"), "témoin"
    elle = {"player_game_id": d_alice, "pseudo": alice.pseudo, "color_id": 2}
    assert recue == {
        "heure_serveur": z(maintenant + s(7)),
        "entrees": [
            {
                "id": str(evenement.seq),
                "type": type_,
                "date": z(evenement.created_at),
                "joueur": joueur,
                "tuiles": tuiles,
                "minutes": minutes,
            }
            for evenement, type_, joueur, tuiles, minutes in [
                (fin, "fin", None, None, None),
                (imminente, "fin_imminente", None, None, 10),
                (depart, "depart", elle, 3, None),
                (arrivee, "arrivee", elle, None, None),
            ]
        ],
    }
    await rejoindre_partie(app, chloe, commune.code, 5)
    assert await activite(chloe) == await activite(moi)


async def test_l_ordre_est_celui_du_journal_et_non_des_dates(
    app: FastAPI, activite: Activite, inscrire: Inscrire, commune: ActiveGame
) -> None:
    """Un événement porte l'heure du début de sa transaction, même s'il a attendu la partie."""
    async with fabrique_de(app).begin() as session:
        await session.execute(select(func.now()))
        await rejoindre_partie(app, await inscrire(), commune.code, 3)
        await record_event(session, commune.id, "game_ending", {"minutes": 10})

    premiere, seconde = (await activite())["entrees"]

    assert (premiere["type"], seconde["type"]) == ("fin_imminente", "arrivee")
    assert premiere["date"] < seconde["date"], "témoin : les dates disent l'inverse"


async def test_une_partie_neuve_n_a_aucune_nouvelle_et_son_deuxieme_joueur_fait_la_premiere(
    app: FastAPI, activite: Activite, inscrire: Inscrire
) -> None:
    """Celle de `moi` l'a précédée : c'est son premier joueur qui compte, pas celui du journal."""
    createur = await inscrire()
    partie = await creer_partie(app, createur)
    neuve = await activite(createur, partie)
    await rejoindre_partie(app, await inscrire(), partie.code, 3)
    a_deux = await activite(createur, partie)

    assert neuve["entrees"] == []
    assert [entree["type"] for entree in a_deux["entrees"]] == ["arrivee"]


async def test_un_joueur_parti_puis_revenu_donne_deux_arrivees_et_un_depart(
    app: FastAPI, activite: Activite, alice: OpenedSession, commune: ActiveGame
) -> None:
    await faire_partir(app, alice, commune)
    await rejoindre_partie(app, alice, commune.code, 3)

    _, premiere, seconde = await participations_de(app, commune)
    assert [
        (entree["type"], entree["joueur"]["player_game_id"], entree["joueur"]["color_id"])
        for entree in (await activite())["entrees"]
    ] == [
        ("arrivee", str(seconde.id), 3),
        ("depart", str(premiere.id), 2),
        ("arrivee", str(premiere.id), 2),
    ]


async def test_un_depart_ecrit_sans_nombre_de_tuiles_en_compte_zero(
    app: FastAPI, activite: Activite, moi: OpenedSession, commune: ActiveGame
) -> None:
    """La forme de `player_left` avant #252."""
    charge = {"player_game_id": str(await participation(app, moi))}
    await ecrire_au_journal(app, commune, "player_left", charge)

    assert [entree["tuiles"] for entree in (await activite())["entrees"]] == [0]


async def test_un_compte_supprime_garde_ses_nouvelles_sans_son_pseudo(
    app: FastAPI,
    activite: Activite,
    alice: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
) -> None:
    d_alice = str(await participation(app, alice))
    async with fabrique_de(app).begin() as session:
        await delete_account(session, alice.account_id, maintenant)

    assert [(entree["type"], entree["joueur"]) for entree in (await activite())["entrees"]] == [
        (type_, {"player_game_id": d_alice, "pseudo": None, "color_id": 2})
        for type_ in ("depart", "arrivee")
    ]
