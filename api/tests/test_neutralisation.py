"""La neutralisation des tuiles d'un joueur parti, puis la clôture d'une partie sans joueur
(cadrage §4.4 et §4.5 ; #227, décisions 2 et 7 à 9) : par lots, au fil des tours du worker."""

import uuid
from datetime import datetime, timedelta
from typing import Any

import pytest
from conftest import (
    HorlogeUtc,
    Inscrire,
    creer_partie,
    en_concurrence,
    fabrique_de,
    faire_partir,
    journal_de,
    statut_de,
)
from fastapi import FastAPI
from flux import annonces_du_journal
from lots import (
    Lieu,
    application,
    appliquer,
    hexa,
    liberer,
    lieux_eloignes,
    lignes_de,
    lot,
    marcher,
    neutraliser,
    participation,
    point,
    s,
)
from sqlalchemy import delete, func, select, update
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.journal import JOURNAL_CHANNEL
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.compte.suppression import delete_account
from arpendo_api.domains.partie.models import Game, GameStatistics, PlayerGame
from arpendo_api.domains.partie.participation import ActiveGame
from arpendo_api.domains.territoire import neutralisation
from arpendo_api.domains.territoire.grid import cell_to_hex
from arpendo_api.domains.territoire.models import Tile
from arpendo_api.domains.territoire.neutralisation import neutralize_departed, neutralize_next
from arpendo_api.worker import TASKS

LIEUX = lieux_eloignes(5)


@pytest.fixture
def lots_de_deux(monkeypatch: pytest.MonkeyPatch) -> None:
    monkeypatch.setattr(neutralisation, "BATCH_SIZE", 2)


async def tuiles_de(app: FastAPI, joueur: uuid.UUID) -> list[str]:
    tuiles = await lignes_de(app, Tile)
    return [cell_to_hex(t["cell"]) for t in tuiles if t["owner_player_game_id"] == joueur]


async def liberations(app: FastAPI, partie: ActiveGame) -> list[dict[str, Any]]:
    journal = await journal_de(app, partie)
    return [charge for type_, charge in journal if type_ == "tiles_neutralized"]


async def liberees(app: FastAPI, partie: ActiveGame) -> list[str]:
    """Les tuiles libérées par tous les lots, triées, doublons compris."""
    return sorted(cell for charge in await liberations(app, partie) for cell in charge["cells"])


async def types_du_journal(app: FastAPI, partie: ActiveGame) -> list[str]:
    return [type_ for type_, _ in await journal_de(app, partie)]


def tuiles(*lieux: Lieu) -> list[str]:
    return sorted(hexa(lieu) for lieu in lieux)


# ─── Libérer ──────────────────────────────────────────────────────────────────


async def test_les_tuiles_d_un_joueur_parti_se_liberent_toutes_en_plusieurs_lots(
    app: FastAPI,
    alice: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
    lots_de_deux: None,
) -> None:
    d_alice = await participation(app, alice)
    await marcher(app, alice, maintenant, *LIEUX)
    await faire_partir(app, alice, commune)
    assert await tuiles_de(app, d_alice) != [], "témoin : le départ ne libère rien lui-même"

    await neutraliser(app)

    lots = await liberations(app, commune)
    assert [charge["count"] for charge in lots] == [2, 2, 1]
    assert lots == [
        {"player_game_id": str(d_alice), "count": len(charge["cells"]), "cells": charge["cells"]}
        for charge in lots
    ]
    assert await liberees(app, commune) == tuiles(*LIEUX)
    assert await lignes_de(app, Tile) == []


async def test_chaque_lot_annonce_la_partie_une_seule_fois(
    app: FastAPI,
    alice: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
    lots_de_deux: None,
) -> None:
    """Une annonce témoin, commise après le tour, ferme la liste."""
    await marcher(app, alice, maintenant, *LIEUX)
    await faire_partir(app, alice, commune)

    async with annonces_du_journal(app) as annonces:
        await neutraliser(app)
        async with fabrique_de(app).begin() as session:
            await session.execute(select(func.pg_notify(JOURNAL_CHANNEL, "témoin")))
        recues = [await annonces.get()]
        while recues[-1] != "témoin":
            recues.append(await annonces.get())

    assert recues == [str(commune.id)] * 3 + ["témoin"]


async def test_les_tuiles_des_joueurs_presents_et_celles_d_une_autre_partie_ne_bougent_pas(
    app: FastAPI,
    inscrire: Inscrire,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
) -> None:
    """L'autre partie a les mêmes tuiles : la cellule seule ne dit pas laquelle libérer."""
    d_alice, voisin = await participation(app, alice), await inscrire()
    ailleurs = await creer_partie(app, voisin)
    await marcher(app, alice, maintenant, *LIEUX[:2])
    await marcher(app, moi, maintenant, *LIEUX[2:])
    await marcher(app, voisin, maintenant, *LIEUX)
    gardees = [t for t in await lignes_de(app, Tile) if t["owner_player_game_id"] != d_alice]
    assert len(gardees) == 8, "témoin : trois ici, cinq ailleurs"
    await faire_partir(app, alice, commune)

    await neutraliser(app)

    assert await lignes_de(app, Tile) == gardees
    assert [await statut_de(app, partie) for partie in (commune, ailleurs)] == ["active"] * 2
    assert await types_du_journal(app, ailleurs) == ["player_joined"]


async def test_interrompue_la_neutralisation_reprend_sans_rien_refaire(
    app: FastAPI,
    alice: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
    lots_de_deux: None,
) -> None:
    """Arrêtée après un premier lot, puis au milieu du deuxième, avant son commit."""
    await marcher(app, alice, maintenant, *LIEUX)
    await faire_partir(app, alice, commune)
    await liberer(app, commune)
    async with fabrique_de(app)() as session:
        await neutralize_next(session, commune.id)
    assert len(await liberees(app, commune)) == 2, "témoin : un seul lot commis"

    await neutraliser(app)

    assert await liberees(app, commune) == tuiles(*LIEUX)
    assert await lignes_de(app, Tile) == []


async def test_un_tour_arrete_garde_les_lots_deja_liberes(
    app: FastAPI,
    alice: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
    lots_de_deux: None,
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    """Chaque lot a sa transaction : le verrou de la partie ne tient pas d'un lot à l'autre."""
    await marcher(app, alice, maintenant, *LIEUX)
    await faire_partir(app, alice, commune)
    etapes = 0

    async def s_arreter_au_deuxieme(session: AsyncSession, game_id: uuid.UUID) -> bool:
        nonlocal etapes
        etapes += 1
        if etapes == 2:
            raise RuntimeError("arrêt")
        return await neutralize_next(session, game_id)

    monkeypatch.setattr(neutralisation, "neutralize_next", s_arreter_au_deuxieme)
    with pytest.raises(RuntimeError, match="arrêt"):
        await neutraliser(app)

    assert len(await liberees(app, commune)) == 2


@pytest.mark.parametrize(
    ("en_meme_temps", "prises"),
    [(False, 5), (True, 5), (True, 1)],
    ids=["avant", "en-meme-temps", "en-meme-temps-et-la-derniere"],
)
async def test_une_tuile_reprise_par_un_autre_joueur_lui_reste(
    app: FastAPI,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
    en_meme_temps: bool,
    prises: int,
) -> None:
    """En même temps : la capture tient la partie, et la neutralisation attend. La dernière tuile
    reprise, il n'y a plus de lot à écrire."""
    await marcher(app, alice, maintenant, *LIEUX[:prises])
    await faire_partir(app, alice, commune)
    repris = lot(maintenant + s(1), point(maintenant + s(1), LIEUX[0]))

    if en_meme_temps:
        await en_concurrence(
            app, application(moi, repris), lambda session: neutralize_next(session, commune.id)
        )
    else:
        await appliquer(app, moi, repris)
    await neutraliser(app)

    assert await tuiles_de(app, await participation(app, moi)) == tuiles(LIEUX[0])
    assert await liberees(app, commune) == tuiles(*LIEUX[1:prises])
    assert all(charge["count"] for charge in await liberations(app, commune))


async def test_les_tuiles_d_un_joueur_parti_se_liberent_dans_une_partie_finie_au_timer(
    app: FastAPI,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
) -> None:
    """Et la partie garde son statut, même sans joueur."""
    await marcher(app, alice, maintenant, *LIEUX)
    for joueur in (alice, moi):
        await faire_partir(app, joueur, commune)
    async with fabrique_de(app).begin() as session:
        await session.execute(
            update(Game).where(Game.id == commune.id).values(status="ended_by_timer")
        )

    await neutraliser(app)

    assert await lignes_de(app, Tile) == []
    assert await statut_de(app, commune) == "ended_by_timer"
    assert (await types_du_journal(app, commune))[-1] == "tiles_neutralized"


async def test_la_suppression_du_compte_declenche_la_meme_neutralisation(
    app: FastAPI, moi: OpenedSession, commune: ActiveGame, maintenant: datetime
) -> None:
    await marcher(app, moi, maintenant, *LIEUX)
    async with fabrique_de(app).begin() as session:
        await delete_account(session, moi.account_id, maintenant)

    await neutraliser(app)

    assert await liberees(app, commune) == tuiles(*LIEUX)
    assert await lignes_de(app, Tile) == []
    assert await statut_de(app, commune) == "abandoned"


# ─── Clore ────────────────────────────────────────────────────────────────────


async def test_la_partie_se_clot_apres_le_dernier_lot_et_une_seule_fois(
    app: FastAPI,
    moi: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
    lots_de_deux: None,
) -> None:
    await marcher(app, moi, maintenant, *LIEUX)
    await faire_partir(app, moi, commune)

    for _ in range(3):
        assert await statut_de(app, commune) == "active"
        await liberer(app, commune)
    assert (await lignes_de(app, Tile), await statut_de(app, commune)) == ([], "active")
    await neutraliser(app)
    await neutraliser(app)

    assert await statut_de(app, commune) == "abandoned"
    entree, sortie, *lots, fin = await journal_de(app, commune)
    assert [entree[0], sortie[0]] == ["player_joined", "player_left"]
    assert [type_ for type_, _ in lots] == ["tiles_neutralized"] * 3
    assert fin == ("game_ended", {"status": "abandoned"})


async def test_sans_tuile_a_liberer_la_partie_se_clot_sans_lot(
    app: FastAPI, commune: ActiveGame, moi: OpenedSession
) -> None:
    await faire_partir(app, moi, commune)

    await neutraliser(app)

    assert await statut_de(app, commune) == "abandoned"
    assert await types_du_journal(app, commune) == ["player_joined", "player_left", "game_ended"]


async def test_une_partie_sans_aucune_participation_se_clot_sans_arreter_le_tour(
    app: FastAPI, inscrire: Inscrire, moi: OpenedSession, commune: ActiveGame
) -> None:
    """Personne n'en est jamais parti : elle a duré zéro seconde."""
    joueur = await inscrire()
    autre = await creer_partie(app, joueur)
    await faire_partir(app, joueur, autre)
    async with fabrique_de(app).begin() as session:
        await session.execute(delete(PlayerGame).where(PlayerGame.game_id == commune.id))

    await neutraliser(app)

    assert [await statut_de(app, partie) for partie in (commune, autre)] == ["abandoned"] * 2
    assert {
        ligne["game_id"]: (ligne["duration_seconds"], ligne["players"])
        for ligne in await lignes_de(app, GameStatistics)
    } == {commune.id: (0, 0), autre.id: (0, 1)}


async def test_un_terme_passe_pendant_la_neutralisation_laisse_la_partie_abandonnee(
    app: FastAPI,
    inscrire: Inscrire,
    horloge_utc: HorlogeUtc,
    lots_de_deux: None,
) -> None:
    """Le départ précède le terme ; le tour du worker, à l'heure murale, le suit."""
    joueur = await inscrire()
    horloge_utc.instant -= timedelta(hours=1)
    partie = await creer_partie(app, joueur, 1_800)
    await marcher(app, joueur, horloge_utc.instant, *LIEUX)
    await faire_partir(app, joueur, partie)

    await neutraliser(app)

    assert await lignes_de(app, Tile) == []
    assert await statut_de(app, partie) == "abandoned"


async def test_un_second_depart_entre_deux_lots_libere_ses_tuiles_avant_la_cloture(
    app: FastAPI,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
    lots_de_deux: None,
) -> None:
    await marcher(app, alice, maintenant, *LIEUX[:3])
    await marcher(app, moi, maintenant, *LIEUX[3:])
    await faire_partir(app, alice, commune)
    await liberer(app, commune)
    await faire_partir(app, moi, commune)

    await neutraliser(app)

    assert await lignes_de(app, Tile) == []
    assert await liberees(app, commune) == tuiles(*LIEUX)
    types = await types_du_journal(app, commune)
    assert (types[-1], types.count("game_ended")) == ("game_ended", 1)


@pytest.mark.parametrize("prises", [0, 3], ids=["sans-tuile", "avec-tuiles"])
async def test_deux_neutralisations_simultanees_ne_font_chaque_geste_qu_une_fois(
    app: FastAPI,
    moi: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
    lots_de_deux: None,
    prises: int,
) -> None:
    if prises:
        await marcher(app, moi, maintenant, *LIEUX[:prises])
    await faire_partir(app, moi, commune)

    async def etape(session: AsyncSession) -> bool:
        return await neutralize_next(session, commune.id)

    await en_concurrence(app, etape, etape)
    await neutraliser(app)

    assert await liberees(app, commune) == tuiles(*LIEUX[:prises])
    assert (await types_du_journal(app, commune)).count("game_ended") == 1


# ─── Le worker ────────────────────────────────────────────────────────────────


def test_la_neutralisation_est_une_tache_du_worker_par_lots_de_cinq_cents() -> None:
    assert neutralisation.BATCH_SIZE == 500
    assert TASKS["neutralisation"] == (5.0, neutralize_departed)
