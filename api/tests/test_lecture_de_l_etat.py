"""L'état complet d'une partie, et ce qui y a changé depuis un curseur (#227, décisions 3, 5 à 8 et
10) : l'un puis l'autre donnent le territoire de la base, quoi qu'il se commette entre-temps."""

import random
import uuid
from collections.abc import AsyncIterator
from contextlib import asynccontextmanager
from datetime import datetime
from typing import NamedTuple

import pytest
from conftest import (
    HorlogeUtc,
    Inscrire,
    apres_la_requete,
    creer_partie,
    evenements_persistes,
    fabrique_de,
    faire_partir,
    participations_de,
    rejoindre_partie,
)
from fastapi import FastAPI
from lots import (
    PORTE_SAINT_MARTIN,
    REPUBLIQUE,
    TEMPLE,
    Lieu,
    clore,
    liberer,
    lignes_de,
    marcher,
    participation,
    s,
    semer,
    voisines,
)
from sqlalchemy import select
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.journal import JOURNAL_SEQ, record_event
from arpendo_api.db.session import open_snapshot
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.compte.suppression import delete_account
from arpendo_api.domains.flux.activite import Entry, EntryPlayer
from arpendo_api.domains.flux.lecture import (
    MAX_CATCH_UP,
    Changes,
    GameState,
    LastCapture,
    PlayerState,
    UnusableCursor,
    read_changes,
    read_state,
)
from arpendo_api.domains.partie.models import ACTIVE
from arpendo_api.domains.partie.participation import ActiveGame
from arpendo_api.domains.territoire import neutralisation
from arpendo_api.domains.territoire.grid import cell_at, cell_to_hex
from arpendo_api.domains.territoire.models import CaptureEvent, Tile


@asynccontextmanager
async def instantane(app: FastAPI) -> AsyncIterator[AsyncSession]:
    async with fabrique_de(app)() as session:
        await open_snapshot(session)
        yield session


async def etat_de(app: FastAPI, partie: ActiveGame) -> GameState:
    async with instantane(app) as session:
        return await read_state(session, partie.id)


async def changements_de(app: FastAPI, partie: ActiveGame, curseur: int) -> Changes:
    async with instantane(app) as session:
        return await read_changes(session, partie.id, curseur)


class Territoire(NamedTuple):
    """Ce qu'un lecteur doit voir : les joueurs présents, et leurs tuiles."""

    joueurs: dict[uuid.UUID, PlayerState]
    tuiles: dict[int, uuid.UUID]


async def en_base(app: FastAPI, partie: ActiveGame, pseudos: dict[int, str]) -> Territoire:
    """Le territoire recalculé depuis les tables, sans la lecture sous test ; les pseudos par
    couleur."""
    presents = [p for p in await participations_de(app, partie) if p.status == ACTIVE]
    prises = await lignes_de(app, CaptureEvent)
    tuiles = {
        t["cell"]: t["owner_player_game_id"]
        for t in await lignes_de(app, Tile)
        if t["owner_player_game_id"] in {p.id for p in presents}
    }
    dernieres = {p["player_game_id"]: LastCapture(p["cell"], p["captured_at"]) for p in prises}
    return Territoire(
        {
            p.id: PlayerState(
                p.id,
                pseudos[p.color_id],
                p.color_id,
                p.pattern_id,
                list(tuiles.values()).count(p.id),
                dernieres.get(p.id),
            )
            for p in presents
        },
        tuiles,
    )


class Lecteur:
    """Ce que garde un téléphone : l'état, puis les changements qu'il lui applique."""

    def __init__(self, etat: GameState) -> None:
        self.curseur = etat.cursor
        self.joueurs = {joueur.player_game_id: joueur for joueur in etat.players}
        self.tuiles = {cell: joueur for joueur, cells in etat.cells.items() for cell in cells}

    def appliquer(self, changements: Changes) -> None:
        self.curseur = changements.cursor
        for cell, proprietaire in changements.owners.items():
            self.tuiles.pop(cell, None)
            if proprietaire is not None:
                self.tuiles[cell] = proprietaire
        self.joueurs |= {joueur.player_game_id: joueur for joueur in changements.players}
        for parti in changements.departed:
            self.joueurs.pop(parti, None)
        assert set(self.joueurs) == changements.present

    def vu(self) -> Territoire:
        """Les tuiles d'un joueur parti restent à l'écran jusqu'à leur libération (décision 7)."""
        presentes = {c: j for c, j in self.tuiles.items() if j in self.joueurs}
        return Territoire(self.joueurs, presentes)


# ─── L'équivalence ────────────────────────────────────────────────────────────

LIEUX: tuple[Lieu, ...] = tuple(
    (48.8600 + rang / 700, 2.3500 + colonne / 500) for rang in range(4) for colonne in range(4)
)
"""Seize lieux d'un même quartier : assez peu pour que les joueurs se volent leurs tuiles."""


@pytest.mark.parametrize("graine", range(4))
async def test_l_etat_puis_ses_changements_donnent_le_territoire_de_la_base(
    app: FastAPI,
    inscrire: Inscrire,
    horloge_utc: HorlogeUtc,
    monkeypatch: pytest.MonkeyPatch,
    graine: int,
) -> None:
    """Captures, vols, départs, retours et neutralisations, au hasard d'une graine. À chaque pas, un
    lecteur neuf peut naître, et un autre lire sa suite depuis l'un quelconque de ses curseurs, puis
    l'appliquer une ou deux fois."""
    monkeypatch.setattr(neutralisation, "BATCH_SIZE", 2)
    hasard = random.Random(graine)
    joueurs = {couleur: await inscrire() for couleur in range(1, 5)}
    pseudos = {couleur: str(joueur.pseudo) for couleur, joueur in joueurs.items()}
    partie = await creer_partie(app, joueurs[1], couleur=1)
    presents, lecteurs, gestes = {1}, [Lecteur(await etat_de(app, partie))], []
    curseurs = {0: [lecteurs[0].curseur]}

    for _ in range(60):
        horloge_utc.instant += s(301)
        couleur = hasard.choice(list(joueurs))
        geste = hasard.choices(["marcher", "partir", "liberer"], [8, 2, 3])[0]
        if geste == "partir" and len(presents) == 1:
            geste = "liberer"
        if couleur not in presents:
            await rejoindre_partie(app, joueurs[couleur], partie.code, couleur)
            presents.add(couleur)
            geste = "revenir"
        elif geste == "marcher":
            lieux = hasard.sample(LIEUX, hasard.randint(1, 5))
            await marcher(app, joueurs[couleur], horloge_utc.instant, *lieux)
        elif geste == "partir":
            await faire_partir(app, joueurs[couleur], partie)
            presents.remove(couleur)
        else:
            await liberer(app, partie)
        gestes.append(geste)

        if hasard.random() < 0.2:
            curseurs[len(lecteurs)] = []
            lecteurs.append(Lecteur(await etat_de(app, partie)))
        choisi = hasard.randrange(len(lecteurs))
        curseurs[choisi].append(lecteurs[choisi].curseur)
        changements = await changements_de(app, partie, hasard.choice(curseurs[choisi]))
        for _ in range(hasard.randint(1, 2)):
            lecteurs[choisi].appliquer(changements)
        assert lecteurs[choisi].vu() == await en_base(app, partie, pseudos)

    prises = await lignes_de(app, CaptureEvent)
    assert {"marcher", "partir", "revenir", "liberer"} == set(gestes), "témoin"
    assert any(prise["victim_player_game_id"] for prise in prises), "témoin : aucun vol"

    while await liberer(app, partie):
        pass
    attendu = await en_base(app, partie, pseudos)
    for lecteur in [*lecteurs, Lecteur(await etat_de(app, partie))]:
        lecteur.appliquer(await changements_de(app, partie, lecteur.curseur))
        assert (lecteur.joueurs, lecteur.tuiles) == attendu


@pytest.mark.parametrize("lecture", ["etat", "changements"])
async def test_un_vol_commis_au_milieu_de_la_lecture_n_y_est_pas_et_vient_ensuite(
    app: FastAPI,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
    lecture: str,
) -> None:
    """Après chacune de ses requêtes : la lecture rend ce qu'elle rendrait sans le vol, et
    la suivante le donne, une fois."""
    pseudos = {1: str(moi.pseudo), 2: str(alice.pseudo)}
    debut = await etat_de(app, commune)
    await marcher(app, moi, maintenant, REPUBLIQUE, TEMPLE)
    await marcher(app, alice, maintenant, PORTE_SAINT_MARTIN)
    voleur, heure, rang, vues = alice, maintenant, 0, [""]

    async def lire() -> GameState | Changes:
        async with instantane(app) as session:
            if lecture == "etat":
                return await read_state(session, commune.id)
            return await read_changes(session, commune.id, debut.cursor)

    async def voler() -> None:
        assert (await marcher(app, voleur, heure, REPUBLIQUE))["captures"], "témoin : aucun vol"

    while rang < len(vues):
        rang += 1
        heure += s(301)
        sans_vol = await lire()
        with apres_la_requete(app, rang, voler) as vues:
            lu = await lire()
        assert lu == sans_vol, f"après la requête {rang}"

        lecteur = Lecteur(lu if isinstance(lu, GameState) else debut)
        if isinstance(lu, Changes):
            lecteur.appliquer(lu)
        lecteur.appliquer(await changements_de(app, commune, lecteur.curseur))
        assert lecteur.vu() == await en_base(app, commune, pseudos)
        voleur = moi if voleur is alice else alice
    assert rang > 2, "témoin : une seule requête n'a pas d'intervalle"


# ─── L'état ───────────────────────────────────────────────────────────────────


async def test_l_etat_porte_chaque_joueur_ses_tuiles_et_sa_derniere_capture(
    app: FastAPI,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
) -> None:
    """Alice vole à `moi` la dernière tuile qu'il a prise : elle reste sa dernière capture. Il a
    pris les deux autres dans l'ordre inverse de leurs index, que l'état rend triés."""
    a_moi, a_alice = await participation(app, moi), await participation(app, alice)
    republique = cell_at(*REPUBLIQUE)
    decroissants = sorted(
        (TEMPLE, PORTE_SAINT_MARTIN), key=lambda lieu: cell_at(*lieu), reverse=True
    )
    await marcher(app, moi, maintenant, *decroissants)
    await marcher(app, moi, maintenant + s(180), REPUBLIQUE)
    await marcher(app, alice, maintenant + s(400), REPUBLIQUE)

    etat = await etat_de(app, commune)

    prises = await lignes_de(app, CaptureEvent)
    assert etat == GameState(
        cursor=prises[-1]["seq"],
        players=[
            PlayerState(
                a_moi, str(moi.pseudo), 1, "plein", 2, LastCapture(republique, maintenant + s(180))
            ),
            PlayerState(
                a_alice,
                str(alice.pseudo),
                2,
                "plein",
                1,
                LastCapture(republique, maintenant + s(400)),
            ),
        ],
        cells={a_moi: sorted(cell_at(*lieu) for lieu in decroissants), a_alice: [republique]},
    )


async def test_un_joueur_sans_capture_n_a_ni_tuile_ni_derniere_capture(
    app: FastAPI, moi: OpenedSession, commune: ActiveGame
) -> None:
    etat = await etat_de(app, commune)

    (evenement,) = await evenements_persistes(app, commune.id)
    joueur = PlayerState(await participation(app, moi), str(moi.pseudo), 1, "plein", 0, None)
    assert etat == GameState(evenement.seq, [joueur], {})


async def test_un_joueur_parti_n_y_est_plus_et_son_retour_n_y_est_qu_une_fois(
    app: FastAPI,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
) -> None:
    """Ses tuiles ne sont pas encore libérées ; la participation neuve n'en hérite pas."""
    await marcher(app, alice, maintenant, REPUBLIQUE)
    await faire_partir(app, alice, commune)
    sans_elle = await etat_de(app, commune)
    await rejoindre_partie(app, alice, commune.code, 3)
    revenue = await etat_de(app, commune)

    neuve = (await participations_de(app, commune))[-1]
    assert ([j.pseudo for j in sans_elle.players], sans_elle.cells) == ([moi.pseudo], {})
    assert [j.pseudo for j in revenue.players] == [moi.pseudo, alice.pseudo]
    assert revenue.players[-1] == PlayerState(neuve.id, str(alice.pseudo), 3, "plein", 0, None)
    assert revenue.cells == {}
    assert len(await lignes_de(app, Tile)) == 1, "témoin : sa tuile attend sa libération"


async def test_un_joueur_au_compte_supprime_apres_le_terme_n_y_est_plus(
    app: FastAPI,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
) -> None:
    """Sa participation reste `active`, sans pseudo (cadrage §8.4). Une lecture dont l'heure précède
    de peu le terme peut la croiser."""
    await marcher(app, alice, maintenant, REPUBLIQUE)
    async with fabrique_de(app).begin() as session:
        await delete_account(session, alice.account_id, commune.ends_at)
    a_moi, etat = await participation(app, moi), await etat_de(app, commune)
    assert [p.status for p in await participations_de(app, commune)] == [ACTIVE] * 2, "témoin"

    assert ([j.player_game_id for j in etat.players], etat.cells) == ([a_moi], {})


async def test_l_etat_d_une_partie_ne_dit_rien_d_une_autre(
    app: FastAPI,
    inscrire: Inscrire,
    moi: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
) -> None:
    """La même tuile, prise dans les deux, et l'autre journal plus avancé, par une capture puis par
    un départ et sa libération."""
    voisin, partant = await inscrire(), await inscrire()
    ailleurs = await creer_partie(app, voisin)
    await rejoindre_partie(app, partant, ailleurs.code, 2)
    await marcher(app, moi, maintenant, REPUBLIQUE)
    ici = await etat_de(app, commune)
    await marcher(app, voisin, maintenant, REPUBLIQUE, TEMPLE)
    await marcher(app, partant, maintenant, PORTE_SAINT_MARTIN)
    await faire_partir(app, partant, ailleurs)
    assert await liberer(app, ailleurs), "témoin : aucune libération"

    assert await etat_de(app, commune) == ici
    assert [j.tiles for j in (await etat_de(app, ailleurs)).players] == [2]
    present = {await participation(app, moi)}
    rien = Changes(ici.cursor, {}, [], set(), present, entries=[], ended=False)
    assert await changements_de(app, commune, ici.cursor) == rien


# ─── Les changements ──────────────────────────────────────────────────────────


async def test_les_changements_ne_portent_que_ce_qui_a_ete_touche(
    app: FastAPI,
    inscrire: Inscrire,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
) -> None:
    """`moi` vole une tuile à Alice, un joueur arrive et un autre part ; le témoin ne bouge pas, et
    n'est que parmi les présents."""
    temoin, partant, arrivant = await inscrire(), await inscrire(), await inscrire()
    await rejoindre_partie(app, temoin, commune.code, 3)
    await rejoindre_partie(app, partant, commune.code, 4)
    await marcher(app, alice, maintenant, REPUBLIQUE, TEMPLE)
    await marcher(app, temoin, maintenant, PORTE_SAINT_MARTIN)
    avant = await etat_de(app, commune)

    await marcher(app, moi, maintenant + s(1), REPUBLIQUE)
    await rejoindre_partie(app, arrivant, commune.code, 5)
    await faire_partir(app, partant, commune)
    changements = await changements_de(app, commune, avant.cursor)

    qui = {p.color_id: p.id for p in await participations_de(app, commune)}
    apres = await etat_de(app, commune)
    arrivee, sortie = (await evenements_persistes(app, commune.id))[-2:]
    assert changements == Changes(
        cursor=apres.cursor,
        owners={cell_at(*REPUBLIQUE): qui[1]},
        players=[j for j in apres.players if j.player_game_id != qui[3]],
        departed={qui[4]},
        present={qui[1], qui[2], qui[3], qui[5]},
        entries=[
            Entry(
                sortie.seq,
                "player_left",
                sortie.created_at,
                EntryPlayer(qui[4], partant.pseudo, 4),
                tiles=0,
                minutes=None,
            ),
            Entry(
                arrivee.seq,
                "player_joined",
                arrivee.created_at,
                EntryPlayer(qui[5], arrivant.pseudo, 5),
                tiles=None,
                minutes=None,
            ),
        ],
        ended=False,
    )
    assert apres.cursor > avant.cursor
    assert [j.tiles for j in changements.players] == [1, 1, 0]


async def test_une_tuile_liberee_ou_prise_par_un_joueur_parti_n_a_plus_de_proprietaire(
    app: FastAPI,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
) -> None:
    await marcher(app, alice, maintenant, REPUBLIQUE)
    d_alice, avant = await participation(app, alice), await etat_de(app, commune)
    await marcher(app, alice, maintenant + s(60), TEMPLE)
    await faire_partir(app, alice, commune)
    au_depart = await changements_de(app, commune, avant.cursor)
    await liberer(app, commune)
    liberee = await changements_de(app, commune, au_depart.cursor)

    assert au_depart.owners == {cell_at(*TEMPLE): None}
    assert (au_depart.departed, au_depart.players) == ({d_alice}, [])
    assert liberee.owners == {cell_at(*REPUBLIQUE): None, cell_at(*TEMPLE): None}
    assert liberee.present == {await participation(app, moi)}


async def test_une_partie_close_se_lit_quel_que_soit_le_curseur(
    app: FastAPI, moi: OpenedSession, commune: ActiveGame
) -> None:
    """Même à celui de `game_ended`, après lequel le journal ne dit plus rien."""
    avant = (await etat_de(app, commune)).cursor
    await clore(app, commune)
    apres = (await etat_de(app, commune)).cursor

    assert apres > avant, "témoin"
    assert [(await changements_de(app, commune, c)).ended for c in (avant, apres)] == [True] * 2


# ─── Les curseurs inutilisables ───────────────────────────────────────────────


@pytest.mark.parametrize("curseur", ["zero", "trou", "entree-ailleurs", "prise-ailleurs", "futur"])
async def test_un_curseur_qui_n_est_pas_au_journal_de_la_partie_est_refuse(
    app: FastAPI,
    inscrire: Inscrire,
    moi: OpenedSession,
    commune: ActiveGame,
    maintenant: datetime,
    curseur: str,
) -> None:
    """Un `seq` brûlé par un retour arrière, celui d'une autre partie, événement ou capture, ou un
    autre pas encore tiré : le cas d'une base restaurée à un instant passé."""
    voisin = await inscrire()
    ailleurs = await creer_partie(app, voisin)
    entree = (await etat_de(app, ailleurs)).cursor
    await marcher(app, voisin, maintenant, REPUBLIQUE)
    prise = (await etat_de(app, ailleurs)).cursor
    async with fabrique_de(app)() as session:
        trou = (await session.scalars(select(JOURNAL_SEQ.next_value()))).one()
    await marcher(app, moi, maintenant, REPUBLIQUE)
    dernier = (await etat_de(app, commune)).cursor
    valeurs = {
        "zero": 0,
        "trou": trou,
        "entree-ailleurs": entree,
        "prise-ailleurs": prise,
        "futur": dernier + 1,
    }

    with pytest.raises(UnusableCursor):
        await changements_de(app, commune, valeurs[curseur])


@pytest.mark.parametrize("nature", ["capture", "evenement"])
async def test_tout_seq_du_journal_de_la_partie_est_un_curseur(
    app: FastAPI, moi: OpenedSession, commune: ActiveGame, maintenant: datetime, nature: str
) -> None:
    """Pas seulement le dernier : c'est l'`id` de n'importe quel message reçu."""
    await marcher(app, moi, maintenant, REPUBLIQUE, TEMPLE)
    (entree,) = await evenements_persistes(app, commune.id)
    premiere, derniere = (prise["seq"] for prise in await lignes_de(app, CaptureEvent))

    lus = await changements_de(app, commune, premiere if nature == "capture" else entree.seq)

    assert lus.cursor == derniere
    assert len(lus.owners) == (1 if nature == "capture" else 2)


@pytest.mark.parametrize("en_trop", [0, 1])
@pytest.mark.parametrize("captures", [0, 2_000, MAX_CATCH_UP])
async def test_un_retard_de_plus_de_cinq_mille_cellules_est_refuse(
    app: FastAPI, moi: OpenedSession, commune: ActiveGame, captures: int, en_trop: int
) -> None:
    """Par captures, par neutralisations, ou par les deux ; en deux lots, qui s'ajoutent."""
    assert MAX_CATCH_UP == 5_000
    debut, joueur = (await etat_de(app, commune)).cursor, await participation(app, moi)
    prises = voisines(captures + (en_trop if captures == MAX_CATCH_UP else 0))
    liberees = MAX_CATCH_UP + en_trop - len(prises)
    if prises:
        await semer(app, commune.id, [joueur], prises, commune.ends_at)
    async with fabrique_de(app).begin() as session:
        for compte in (liberees // 2, liberees - liberees // 2):
            await record_event(
                session,
                commune.id,
                "tiles_neutralized",
                {
                    "player_game_id": str(uuid.uuid4()),
                    "count": compte,
                    "cells": [cell_to_hex(cell) for cell in voisines(compte)],
                },
            )

    if en_trop:
        with pytest.raises(UnusableCursor):
            await changements_de(app, commune, debut)
    else:
        assert (await changements_de(app, commune, debut)).cursor > debut


async def test_un_curseur_a_jour_vaut_quel_que_soit_le_passe_et_les_autres_parties(
    app: FastAPI, inscrire: Inscrire, moi: OpenedSession, commune: ActiveGame
) -> None:
    """Plus de captures et de libérations que le retard permis, avant lui et dans une autre
    partie."""
    voisin = await inscrire()
    ailleurs = await creer_partie(app, voisin)
    a_moi = await participation(app, moi)

    async def remplir(partie: ActiveGame, joueur: uuid.UUID) -> None:
        await semer(app, partie.id, [joueur], voisines(MAX_CATCH_UP + 1), partie.ends_at)
        async with fabrique_de(app).begin() as session:
            charge = {"player_game_id": str(joueur), "count": MAX_CATCH_UP + 1, "cells": []}
            await record_event(session, partie.id, "tiles_neutralized", charge)

    await remplir(commune, a_moi)
    curseur = (await etat_de(app, commune)).cursor
    await remplir(ailleurs, await participation(app, voisin))

    rien = Changes(curseur, {}, [], set(), {a_moi}, entries=[], ended=False)
    assert await changements_de(app, commune, curseur) == rien
