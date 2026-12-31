"""Ce qui réveille les flux d'une partie et ce qu'ils partagent (cadrage §13.8 ; #227) : aucun
changement perdu, quel que soit le processus qui l'écrit et le moment où il tombe."""

import asyncio
import uuid
from collections.abc import Awaitable, Callable
from contextlib import suppress
from datetime import datetime
from typing import Any

import pytest
from conftest import (
    HorlogeUtc,
    Inscrire,
    Lignes,
    Suivre,
    apres_la_requete,
    autorisation,
    carte_de,
    fabrique_de,
    faire_partir,
    reglages_surcharges,
    rejoindre_partie,
)
from fastapi import FastAPI
from flux import BORNE, Carte, Flux, Message, annonces_entendues, attendre, servir
from httpx import AsyncClient, TransportError
from lots import (
    PORTE_SAINT_MARTIN,
    REPUBLIQUE,
    TEMPLE,
    capturer,
    clore,
    corps_de,
    hexa,
    lignes_de,
    lot,
    neutraliser,
    participation,
    point,
    s,
)
from sqlalchemy import text
from sqlalchemy.engine import make_url
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.compte.suppression import delete_account
from arpendo_api.domains.flux import diffusion
from arpendo_api.domains.flux.diffusion import Broadcaster
from arpendo_api.domains.flux.lecture import Changes, read_changes
from arpendo_api.domains.partie.participation import ActiveGame
from arpendo_api.domains.territoire.models import CaptureEvent
from arpendo_api.main import create_app


@pytest.fixture
async def carte(app: FastAPI, moi: OpenedSession, commune: ActiveGame) -> Carte:
    """L'état de la partie de `moi` au début du test."""
    return await carte_de(app, moi, commune)


@pytest.fixture
def lectures(monkeypatch: pytest.MonkeyPatch) -> list[int]:
    """Le curseur de chaque lecture des changements, dans l'ordre."""
    curseurs = list[int]()

    async def noter(session: AsyncSession, partie: uuid.UUID, curseur: int) -> object:
        curseurs.append(curseur)
        return await read_changes(session, partie, curseur)

    monkeypatch.setattr(diffusion, "read_changes", noter)
    return curseurs


Ouvrir = Callable[[str, OpenedSession], Awaitable[Flux]]
"""Ouvre un flux à ce curseur, au nom de ce joueur, et attend la fin de sa première lecture."""


@pytest.fixture
def ouvrir_et_lire(app: FastAPI, suivre: Suivre, lectures: list[int]) -> Ouvrir:
    async def ouvrir_un(curseur: str, joueur: OpenedSession) -> Flux:
        avant = len(lectures)
        flux = await suivre(curseur, joueur)
        await attendre(lambda: len(lectures) > avant and not app.state.broadcaster._reads)
        return flux

    return ouvrir_un


async def jusqu_a(flux: Flux, cell: str) -> list[Message]:
    """Les messages du flux jusqu'au premier qui porte cette tuile, compris."""
    recus = [await flux.suivant()]
    while cell not in recus[-1].data["cells"]:
        recus.append(await flux.suivant())
    return recus


# ─── Rien ne se perd ──────────────────────────────────────────────────────────


async def test_l_etat_puis_le_flux_donnent_le_territoire_de_la_base(
    app: FastAPI,
    suivre: Suivre,
    inscrire: Inscrire,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    carte: Carte,
) -> None:
    """Captures, vol, arrivée, départ et libération ; l'arrivée et le départ viennent d'une session
    de l'`api`, la libération d'un moteur distinct, comme le worker. Des deux tuiles d'Alice, l'une
    est reprise ensuite, l'autre reste libre."""
    laissee = (48.87, 2.37)
    flux = await suivre(carte.curseur)
    bob = await inscrire()

    async def jouer() -> None:
        await capturer(app, moi, REPUBLIQUE, TEMPLE)
        await rejoindre_partie(app, bob, commune.code, 3)
        assert len((await capturer(app, alice, REPUBLIQUE, laissee))["captures"]) == 2, "témoin"
        await capturer(app, bob, PORTE_SAINT_MARTIN)
        await faire_partir(app, alice, commune)
        await neutraliser(app)
        await capturer(app, moi, REPUBLIQUE)

    partie = asyncio.create_task(jouer())
    recus = await jusqu_a(flux, hexa(REPUBLIQUE))
    await partie
    finale = await carte_de(app, moi, commune)
    for message in recus:
        carte.appliquer(message)
    recus += await carte.suivre(flux, finale.curseur)

    assert (carte.tuiles, carte.joueurs) == (finale.tuiles, finale.joueurs)
    assert carte.tuiles == {
        hexa(REPUBLIQUE): str(await participation(app, moi)),
        hexa(TEMPLE): str(await participation(app, moi)),
        hexa(PORTE_SAINT_MARTIN): str(await participation(app, bob)),
    }
    assert len(carte.joueurs) == 2
    identifiants = [int(message.id or 0) for message in recus]
    assert identifiants == sorted(set(identifiants))


async def test_un_vol_une_arrivee_un_depart_et_une_neutralisation_arrivent_chacun_a_leur_tour(
    app: FastAPI,
    suivre: Suivre,
    inscrire: Inscrire,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    carte: Carte,
) -> None:
    flux, elle = await suivre(carte.curseur), str(await participation(app, alice))
    await capturer(app, moi, REPUBLIQUE)
    assert (await flux.suivant()).data["cells"] == {
        hexa(REPUBLIQUE): str(await participation(app, moi))
    }

    await capturer(app, alice, REPUBLIQUE)
    assert (await flux.suivant()).data["cells"] == {hexa(REPUBLIQUE): elle}

    bob = await inscrire()
    await rejoindre_partie(app, bob, commune.code, 3)
    arrivee = (await flux.suivant()).data
    assert [joueur["pseudo"] for joueur in arrivee["joueurs"]] == [bob.pseudo]

    await faire_partir(app, alice, commune)
    parti = (await flux.suivant()).data
    assert (parti["cells"], parti["joueurs"], parti["partis"]) == ({}, [], [elle])

    await neutraliser(app)
    assert (await flux.suivant()).data["cells"] == {hexa(REPUBLIQUE): None}


async def test_deux_lots_finis_dans_l_autre_ordre_arrivent_dans_celui_du_journal(
    app: FastAPI,
    suivre: Suivre,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    carte: Carte,
    lectures: list[int],
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    """Le premier lot est commis, mais sa requête ne reprend la main qu'après la fin du second."""
    await annonces_entendues(app)
    flux = await suivre(carte.curseur)
    await attendre(lambda: lectures != [])
    commettre, commis, relache = AsyncSession.commit, asyncio.Event(), asyncio.Event()

    async def retenir(session: AsyncSession) -> None:
        await commettre(session)
        if not commis.is_set():
            commis.set()
            await relache.wait()

    monkeypatch.setattr(AsyncSession, "commit", retenir)
    premier = asyncio.create_task(capturer(app, moi, REPUBLIQUE))
    await asyncio.wait_for(commis.wait(), BORNE)
    await capturer(app, alice, TEMPLE)
    assert not premier.done()

    recus = await jusqu_a(flux, hexa(TEMPLE))
    relache.set()
    await premier
    await capturer(app, moi, PORTE_SAINT_MARTIN)
    recus += await jusqu_a(flux, hexa(PORTE_SAINT_MARTIN))

    assert [set(message.data["cells"]) for message in recus] == [
        {hexa(REPUBLIQUE), hexa(TEMPLE)},
        {hexa(PORTE_SAINT_MARTIN)},
    ]
    assert int(recus[0].id or 0) < int(recus[1].id or 0)


@pytest.mark.parametrize("rang", range(1, 11))
async def test_un_changement_commis_pendant_l_ouverture_n_est_pas_perdu(
    app: FastAPI,
    suivre: Suivre,
    moi: OpenedSession,
    carte: Carte,
    rang: int,
) -> None:
    """Après chaque requête de l'ouverture : les deux de l'admission, puis les huit de la première
    lecture."""
    await capturer(app, moi, TEMPLE)
    await annonces_entendues(app)
    with apres_la_requete(app, rang, lambda: capturer(app, moi, REPUBLIQUE)) as vues:
        flux = await suivre(carte.curseur)
        recus = await jusqu_a(flux, hexa(REPUBLIQUE))

    assert "auth_session" in vues[0] and "count(*)" in vues[2], "témoin : l'ouverture a changé"
    assert hexa(TEMPLE) in recus[0].data["cells"]


@pytest.mark.parametrize("rang", [2, 3, 10], ids=["avant", "pendant", "apres"])
async def test_une_cloture_autour_de_la_premiere_lecture_suit_le_lot_qui_la_precede(
    app: FastAPI,
    suivre: Suivre,
    moi: OpenedSession,
    commune: ActiveGame,
    horloge_utc: HorlogeUtc,
    carte: Carte,
    rang: int,
) -> None:
    """Après la dernière requête de l'admission, puis après la première et la dernière de cette
    lecture."""

    async def capturer_puis_clore() -> None:
        horloge_utc.instant = commune.ends_at - s(61)
        await capturer(app, moi, REPUBLIQUE)
        await clore(app, commune)

    await annonces_entendues(app)
    with apres_la_requete(app, rang, capturer_puis_clore):
        recus = await (await suivre(carte.curseur)).reste()

    assert [message.type for message in recus] == ["changements", "fin"]
    assert list(recus[0].data["cells"]) == [hexa(REPUBLIQUE)]


async def test_un_lot_commis_dont_la_requete_est_annulee_reveille_les_flux(
    app: FastAPI,
    suivre: Suivre,
    moi: OpenedSession,
    carte: Carte,
    lectures: list[int],
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    await annonces_entendues(app)
    flux = await suivre(carte.curseur)
    await attendre(lambda: lectures != [])
    commettre, commis = AsyncSession.commit, asyncio.Event()

    async def ne_pas_rendre_la_main(session: AsyncSession) -> None:
        await commettre(session)
        commis.set()
        await asyncio.Event().wait()

    with monkeypatch.context() as patch:
        patch.setattr(AsyncSession, "commit", ne_pas_rendre_la_main)
        requete = asyncio.create_task(capturer(app, moi, REPUBLIQUE))
        await asyncio.wait_for(commis.wait(), BORNE)
    requete.cancel()

    assert list((await flux.suivant()).data["cells"]) == [hexa(REPUBLIQUE)]


async def test_un_lot_sans_capture_ne_reveille_personne(
    app: FastAPI,
    suivre: Suivre,
    client: AsyncClient,
    settings: Settings,
    moi: OpenedSession,
    horloge_utc: HorlogeUtc,
    lectures: list[int],
) -> None:
    """Ni le réessai d'un lot déjà appliqué."""
    heure = horloge_utc.instant
    envoye = corps_de(lot(heure, point(heure, REPUBLIQUE)))
    en_tetes = autorisation(settings, moi)
    await client.post("/v1/positions", json=envoye, headers=en_tetes)
    prise = (await lignes_de(app, CaptureEvent))[-1]["seq"]
    await annonces_entendues(app)
    flux = await suivre(str(prise))
    await attendre(lambda: lectures == [prise])

    await client.post("/v1/positions", json=envoye, headers=en_tetes)
    await capturer(app, moi, REPUBLIQUE)
    assert lectures == [prise]
    await capturer(app, moi, TEMPLE)

    assert list((await flux.suivant()).data["cells"]) == [hexa(TEMPLE)]
    assert lectures == [prise, prise]


# ─── Une lecture pour tous ────────────────────────────────────────────────────


async def test_les_flux_d_une_partie_partagent_une_lecture_par_reveil(
    app: FastAPI,
    ouvrir_et_lire: Ouvrir,
    moi: OpenedSession,
    alice: OpenedSession,
    carte: Carte,
    lectures: list[int],
) -> None:
    depart = int(carte.curseur)
    await annonces_entendues(app)
    ouverts = [await ouvrir_et_lire(carte.curseur, joueur) for joueur in (moi, moi, alice, alice)]

    await capturer(app, moi, REPUBLIQUE)
    premiers = [await flux.suivant() for flux in ouverts]
    await capturer(app, moi, TEMPLE)
    seconds = [await flux.suivant() for flux in ouverts]

    assert premiers == [premiers[0]] * 4 and seconds == [seconds[0]] * 4
    assert lectures == [depart] * 4 + [depart, int(premiers[0].id or 0)]


async def test_une_lecture_finie_ne_ressert_pas_le_pseudo_d_un_compte_supprime_depuis(
    app: FastAPI,
    suivre: Suivre,
    inscrire: Inscrire,
    alice: OpenedSession,
    commune: ActiveGame,
    carte: Carte,
    maintenant: datetime,
) -> None:
    """Déjà parti de la partie, le joueur n'y laisse aucun événement en supprimant son compte : rien
    ne réveille les flux."""
    parti = await inscrire()
    await rejoindre_partie(app, parti, commune.code, 5)
    await faire_partir(app, parti, commune)
    ouvert = await suivre(carte.curseur)

    async def pseudos(flux: Flux) -> list[str | None]:
        entrees = (await flux.suivant()).data["entrees"]
        return [e["joueur"]["pseudo"] for e in entrees if e["joueur"]["color_id"] == 5]

    assert await pseudos(ouvert) == [parti.pseudo] * 2, "témoin : son compte existe encore"
    async with fabrique_de(app).begin() as session:
        await delete_account(session, parti.account_id, maintenant)

    assert await pseudos(await suivre(carte.curseur, alice)) == [None] * 2


async def test_un_flux_coupe_pendant_une_lecture_partagee_ne_coupe_pas_l_autre(
    app: FastAPI,
    moi: OpenedSession,
    commune: ActiveGame,
    carte: Carte,
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    """Le premier à la demander est aussi le premier parti."""
    commencee, suite = asyncio.Event(), asyncio.Event()

    async def lente(session: AsyncSession, partie: uuid.UUID, curseur: int) -> Changes:
        commencee.set()
        await suite.wait()
        return await read_changes(session, partie, curseur)

    monkeypatch.setattr(diffusion, "read_changes", lente)
    diffuseur: Broadcaster = app.state.broadcaster
    curseur, fin = int(carte.curseur), asyncio.get_running_loop().time() + BORNE

    async def premier_message() -> Changes:
        return await anext(diffuseur.follow(flux, curseur, fin))

    with diffuseur.open_stream(moi.account_id, commune.id) as flux:
        coupe, reste = (
            asyncio.create_task(premier_message()),
            asyncio.create_task(premier_message()),
        )
        await commencee.wait()
        coupe.cancel()
        await asyncio.wait([coupe])
        suite.set()

        assert (await asyncio.wait_for(reste, BORNE)).cursor == curseur


async def test_la_fin_d_un_flux_ne_fait_rien_relire_aux_autres(
    app: FastAPI,
    ouvrir_et_lire: Ouvrir,
    moi: OpenedSession,
    alice: OpenedSession,
    carte: Carte,
    lectures: list[int],
) -> None:
    """Base coupée, cette lecture échouerait, et le départ d'un joueur couperait les autres."""
    await annonces_entendues(app)
    parti = await ouvrir_et_lire(carte.curseur, moi)
    reste = await ouvrir_et_lire(carte.curseur, alice)
    await parti.reponse.aclose()
    await attendre(lambda: len(app.state.broadcaster._streams) == 1)
    await asyncio.sleep(0.1)

    assert lectures == [int(carte.curseur)] * 2
    await capturer(app, moi, TEMPLE)
    assert list((await reste.suivant()).data["cells"]) == [hexa(TEMPLE)]


def test_un_flux_remplace_finit_sans_erreur(app: FastAPI) -> None:
    """Sa place est déjà prise quand sa requête la rend."""
    diffuseur: Broadcaster = app.state.broadcaster
    compte, partie = uuid.uuid4(), uuid.uuid4()
    with (
        diffuseur.open_stream(compte, partie) as premier,
        diffuseur.open_stream(compte, partie) as second,
        diffuseur.open_stream(compte, partie) as troisieme,
    ):
        assert [f.closed for f in (premier, second, troisieme)] == [True, False, False]


async def test_une_lecture_en_echec_n_empoisonne_pas_la_suivante(
    app: FastAPI,
    suivre: Suivre,
    moi: OpenedSession,
    alice: OpenedSession,
    carte: Carte,
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    """Le flux témoin garde le suivi de la partie ouvert : aucun réveil ne passe entre l'échec et la
    lecture qui le suit, au même curseur."""
    await annonces_entendues(app)
    await capturer(app, alice, REPUBLIQUE)
    temoin = await suivre(carte.curseur, alice)
    await temoin.suivant()
    echecs = 0

    async def echouer_d_abord(*args: Any) -> object:
        nonlocal echecs
        if echecs == 0:
            echecs += 1
            raise RuntimeError("lecture en échec")
        return await read_changes(*args)

    monkeypatch.setattr(diffusion, "read_changes", echouer_d_abord)
    curseur = str((await lignes_de(app, CaptureEvent))[-1]["seq"])
    # Un 500, une fin ordinaire ou une coupure, selon ce qui est déjà parti.
    with suppress(TransportError):
        await (await suivre(curseur)).reponse.aread()
    revenu = await suivre(curseur)
    await capturer(app, moi, TEMPLE)

    assert echecs == 1
    assert list((await revenu.suivant()).data["cells"]) == [hexa(TEMPLE)]
    assert list((await temoin.suivant()).data["cells"]) == [hexa(TEMPLE)]


# ─── La base ──────────────────────────────────────────────────────────────────


async def test_plus_de_flux_que_de_connexions_n_empechent_pas_une_autre_route(
    app: FastAPI, suivre: Suivre, inscrire: Inscrire, moi: OpenedSession, commune: ActiveGame
) -> None:
    joueurs = [moi, *[await inscrire() for _ in range(7)]]
    for couleur, joueur in enumerate(joueurs[1:], start=2):
        await rejoindre_partie(app, joueur, commune.code, couleur)
    carte = await carte_de(app, moi, commune)
    ouverts = [await suivre(carte.curseur, joueur) for joueur in joueurs for _ in range(2)]
    pool = app.state.engine.pool

    assert [flux.reponse.status_code for flux in ouverts] == [200] * 16
    assert len(ouverts) > pool.size() + pool._max_overflow
    await attendre(lambda: pool.checkedout() == 1)
    assert (await carte_de(app, moi, commune)).curseur == carte.curseur


async def test_l_ecoute_tuee_revient_et_relit_ce_qu_elle_a_manque(
    app: FastAPI,
    suivre: Suivre,
    inscrire: Inscrire,
    commune: ActiveGame,
    carte: Carte,
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    """L'arrivée se commet quand la connexion d'écoute n'existe plus et que la suivante n'est pas
    née : son annonce n'est livrée à personne."""
    monkeypatch.setattr(diffusion, "LISTEN_RETRY_SECONDS", 0.3)
    bob, eve = await inscrire(), await inscrire()
    await annonces_entendues(app)
    flux = await suivre(carte.curseur)
    async with fabrique_de(app)() as session:
        tuees = await session.scalars(
            text(
                "SELECT pg_terminate_backend(pid, 5000) FROM pg_stat_activity"
                " WHERE datname = current_database() AND query LIKE 'LISTEN%'"
            )
        )
        assert tuees.all() == [True]
    await rejoindre_partie(app, bob, commune.code, 3)

    manquee = await flux.suivant()
    await rejoindre_partie(app, eve, commune.code, 4)
    entendue = await flux.suivant()

    pseudos = [m.data["joueurs"][0]["pseudo"] for m in (manquee, entendue)]
    assert pseudos == [bob.pseudo, eve.pseudo]


async def test_l_api_demarre_sans_base_et_le_dit(settings: Settings, lignes: Lignes) -> None:
    url = make_url(settings.database_url.get_secret_value()).set(database="absente")
    sans_base = create_app(
        reglages_surcharges({"database_url": url.render_as_string(hide_password=False)})
    )
    async with sans_base.router.lifespan_context(sans_base), servir(sans_base) as adresse:
        async with AsyncClient(base_url=adresse) as client:
            assert (await client.get("/version")).status_code == 200
        recues: list[dict[str, object]] = []
        async with asyncio.timeout(BORNE):
            while not recues:
                await asyncio.sleep(0.01)
                recues = [ligne for ligne in lignes() if ligne["event"] == "flux.ecoute_perdue"]

    assert (recues[0]["level"], len(recues)) == ("warning", 1)
    assert "absente" in str(recues[0]["cause"])
