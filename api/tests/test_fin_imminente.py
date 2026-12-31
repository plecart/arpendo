"""L'annonce de la fin d'une partie, à 60 puis à 10 minutes du terme (cadrage §11.3 ; #252,
décisions 5 et 6) : quand elle s'écrit, une seule fois, et la tâche du worker."""

import logging
import uuid
from collections.abc import Callable, Coroutine
from datetime import datetime, timedelta
from types import SimpleNamespace
from typing import Any

import pytest
from conftest import (
    HorlogeUtc,
    Inscrire,
    Suivre,
    autorisation,
    carte_de,
    creer_partie,
    en_concurrence,
    fabrique_de,
    faire_partir,
    journal_de,
)
from fastapi import FastAPI
from httpx import AsyncClient
from lots import clore, s
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.journal import record_event
from arpendo_api.core.resources import open_resources
from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.flux import fin_imminente
from arpendo_api.domains.flux.fin_imminente import announce_ending, announce_endings
from arpendo_api.domains.partie.participation import ActiveGame
from arpendo_api.worker import TASKS

pytestmark = pytest.mark.usefixtures("horloge_utc")

DEMI_HEURE, UNE_HEURE, DEUX_HEURES = 1_800, 3_600, 7_200


def annonce(
    partie: ActiveGame, minutes: int, heure: datetime
) -> Callable[[AsyncSession], Coroutine[Any, Any, None]]:
    """L'annonce de ce seuil à cette heure, dans une session, sans commettre."""
    return lambda session: announce_ending(session, partie.id, minutes, heure)


async def annoncer(app: FastAPI, partie: ActiveGame, minutes: int, retard: float = 0) -> None:
    """L'annonce de ce seuil, commise, à l'heure du seuil sauf à dire ce retard, en secondes."""
    heure = partie.ends_at - timedelta(minutes=minutes) + s(retard)
    async with fabrique_de(app).begin() as session:
        await annonce(partie, minutes, heure)(session)


async def annonces(app: FastAPI, partie: ActiveGame) -> list[dict[str, Any]]:
    return [charge for type_, charge in await journal_de(app, partie) if type_ == "game_ending"]


async def un_tour(app: FastAPI) -> None:
    async with open_resources(app.state.settings) as ressources:
        await announce_endings(ressources)


@pytest.fixture
def horloge_utc(horloge_utc: HorlogeUtc) -> HorlogeUtc:
    """Une heure cinquante plus tôt : à l'heure murale, celle de la tâche, une partie de deux heures
    créée maintenant est à dix minutes de son terme."""
    horloge_utc.instant -= timedelta(minutes=110)
    return horloge_utc


# ─── Quand elle s'écrit ───────────────────────────────────────────────────────


@pytest.mark.parametrize(
    ("duree", "attendues"),
    [(DEMI_HEURE, [10]), (UNE_HEURE, [10]), (DEUX_HEURES, [60, 10])],
    ids=["30-min", "1-h", "2-h"],
)
async def test_de_sa_creation_a_son_terme_une_partie_annonce_chaque_seuil_plus_court_qu_elle(
    app: FastAPI, inscrire: Inscrire, horloge_utc: HorlogeUtc, duree: int, attendues: list[int]
) -> None:
    """Un tour par minute : la tâche, elle, en fait un toutes les 5 s."""
    partie = await creer_partie(app, await inscrire(), duree)

    for ecoulees in range(0, duree + 1, 60):
        for minutes in fin_imminente.ENDING_MINUTES:
            async with fabrique_de(app).begin() as session:
                await annonce(partie, minutes, horloge_utc.instant + s(ecoulees))(session)

    assert await annonces(app, partie) == [{"minutes": minutes} for minutes in attendues]


@pytest.mark.parametrize("minutes", [60, 10])
@pytest.mark.parametrize(
    ("retard", "ecrite"),
    [(-1, False), (0, True), (60, True), (61, False)],
    ids=["une-seconde-avant", "au-seuil", "une-minute-apres", "une-seconde-de-trop"],
)
async def test_une_annonce_s_ecrit_du_seuil_a_une_minute_apres(
    app: FastAPI, inscrire: Inscrire, minutes: int, retard: int, ecrite: bool
) -> None:
    partie = await creer_partie(app, await inscrire(), DEUX_HEURES)

    await annoncer(app, partie, minutes, retard)

    assert await annonces(app, partie) == ([{"minutes": minutes}] if ecrite else [])


@pytest.mark.parametrize("cause", ["sans-joueur", "close"])
async def test_une_partie_sans_joueur_ou_close_n_annonce_rien(
    app: FastAPI, inscrire: Inscrire, cause: str
) -> None:
    joueur = await inscrire()
    partie = await creer_partie(app, joueur, DEUX_HEURES)
    if cause == "close":
        await clore(app, partie)
    else:
        await faire_partir(app, joueur, partie)

    await annoncer(app, partie, 10)
    await un_tour(app)

    assert await annonces(app, partie) == []


# ─── Une seule fois ───────────────────────────────────────────────────────────


async def test_deux_annonces_simultanees_n_en_ecrivent_qu_une(
    app: FastAPI, inscrire: Inscrire
) -> None:
    partie = await creer_partie(app, await inscrire(), DEUX_HEURES)
    au_seuil = annonce(partie, 10, partie.ends_at - timedelta(minutes=10))

    await en_concurrence(app, au_seuil, au_seuil)

    assert await annonces(app, partie) == [{"minutes": 10}]


async def test_la_tache_rejouee_n_ecrit_rien_de_plus(app: FastAPI, inscrire: Inscrire) -> None:
    partie = await creer_partie(app, await inscrire(), DEUX_HEURES)

    await un_tour(app)
    premier = await annonces(app, partie)
    await un_tour(app)

    assert premier == [{"minutes": 10}]
    assert await annonces(app, partie) == premier


# ─── Le worker ────────────────────────────────────────────────────────────────


@pytest.mark.parametrize("en_echec", [0, 1], ids=["la-premiere", "la-seconde"])
async def test_une_annonce_qui_echoue_est_journalisee_sans_empecher_l_autre_puis_se_retente(
    app: FastAPI,
    inscrire: Inscrire,
    caplog: pytest.LogCaptureFixture,
    monkeypatch: pytest.MonkeyPatch,
    en_echec: int,
) -> None:
    parties = [await creer_partie(app, await inscrire(), DEUX_HEURES) for _ in range(2)]
    fautive, autre = parties[en_echec], parties[1 - en_echec]

    async def refuser_la_fautive(
        session: AsyncSession, partie: uuid.UUID, type_: str, charge: dict[str, Any]
    ) -> None:
        await record_event(session, partie, type_, charge)
        if partie == fautive.id:
            raise RuntimeError("écriture en échec")

    monkeypatch.setattr(fin_imminente, "record_event", refuser_la_fautive)
    with caplog.at_level(logging.ERROR):
        await un_tour(app)

    assert [await annonces(app, p) for p in (fautive, autre)] == [[], [{"minutes": 10}]]
    (echec,) = [trace for trace in caplog.records if trace.exc_info]
    assert str(fautive.id) in echec.getMessage()

    monkeypatch.setattr(fin_imminente, "record_event", record_event)
    await un_tour(app)
    assert [await annonces(app, p) for p in (fautive, autre)] == [[{"minutes": 10}]] * 2


async def test_un_tour_lent_n_ecrit_pas_une_annonce_devenue_trop_tardive(
    app: FastAPI, inscrire: Inscrire, monkeypatch: pytest.MonkeyPatch
) -> None:
    """Due quand le tour la trouve, elle ne l'est plus quand vient son écriture."""
    partie = await creer_partie(app, await inscrire(), DEUX_HEURES)
    seuil = partie.ends_at - timedelta(minutes=10)
    heures = iter([seuil, seuil + s(61)])
    monkeypatch.setattr(fin_imminente, "datetime", SimpleNamespace(now=lambda _: next(heures)))

    await un_tour(app)

    assert list(heures) == [], "témoin : l'annonce n'a pas été tentée"
    assert await annonces(app, partie) == []


async def test_l_annonce_arrive_dans_un_flux_ouvert_et_dans_la_liste(
    app: FastAPI,
    client: AsyncClient,
    settings: Settings,
    suivre: Suivre,
    moi: OpenedSession,
    commune: ActiveGame,
) -> None:
    flux = await suivre((await carte_de(app, moi, commune)).curseur)

    await annoncer(app, commune, 60)

    message = await flux.suivant()
    liste = await client.get(
        f"/v1/partie/{commune.id}/activite", headers=autorisation(settings, moi)
    )
    (entree,) = message.data["entrees"]
    assert (entree["type"], entree["minutes"]) == ("fin_imminente", 60)
    assert liste.json()["entrees"] == [entree]


def test_l_annonce_de_la_fin_est_une_tache_du_worker_toutes_les_cinq_secondes() -> None:
    assert TASKS["fin_imminente"] == (5.0, announce_endings)
