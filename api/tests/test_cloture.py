"""La clôture d'une partie à son terme (cadrage §4.5 et §8.4 ; #192, décisions 1 à 5) : ce qui la
déclenche, l'instantané de fin, une divergence, ses courses, et la tâche du worker."""

import asyncio
import json
import logging
import uuid
from collections.abc import Awaitable, Callable, Coroutine, Iterator
from datetime import timedelta
from typing import Any

import pytest
import sentry_sdk
from conftest import (
    HorlogeUtc,
    Inscrire,
    TransportEnMemoire,
    attendre_un_verrou,
    client_sentry,
    creer_partie,
    en_concurrence,
    fabrique_de,
    faire_partir,
    journal_de,
    statut_de,
)
from fastapi import FastAPI
from lots import (
    REPUBLIQUE,
    TEMPLE,
    application,
    appliquer,
    base,
    clore,
    hexa,
    jouer_une_partie,
    lignes_de,
    lot,
    marcher,
    neutraliser,
    participation,
    point,
    s,
)
from sqlalchemy import delete, event, insert, select
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.journal import GameEvent
from arpendo_api.core.resources import open_resources
from arpendo_api.core.sentry import ALERT
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.compte.suppression import delete_account
from arpendo_api.domains.partie.models import Game, GameResult, GameStatistics, PlayerStatistics
from arpendo_api.domains.partie.participation import (
    ActiveGame,
    ParticipationRefused,
    leave_game,
)
from arpendo_api.domains.territoire import cloture
from arpendo_api.domains.territoire.cloture import close_due_games, close_game
from arpendo_api.domains.territoire.grid import cell_at
from arpendo_api.domains.territoire.models import Tile
from arpendo_api.domains.territoire.positions import NoActiveGame
from arpendo_api.worker import TASKS


@pytest.fixture
def horloge_utc(horloge_utc: HorlogeUtc) -> HorlogeUtc:
    """Deux jours plus tôt : les parties d'un jour de ce module ont passé leur terme à l'heure
    murale, celle de la tâche."""
    horloge_utc.instant -= timedelta(days=2)
    return horloge_utc


async def un_tour(app: FastAPI) -> None:
    async with open_resources(app.state.settings) as ressources:
        await close_due_games(ressources)


def fermeture(partie: ActiveGame) -> Callable[[AsyncSession], Coroutine[Any, Any, bool]]:
    """La clôture de cette partie à son terme, dans une session, sans commettre."""
    return lambda session: close_game(session, partie.id, partie.ends_at)


async def empecher(app: FastAPI, partie: ActiveGame) -> None:
    """Une ligne déjà là fait échouer la clôture de cette partie, en base."""
    nombres = ("duration_seconds", "players", "players_at_end", "captures", "steals")
    async with fabrique_de(app).begin() as session:
        await session.execute(
            insert(GameStatistics).values(
                game_id=partie.id, distinct_tiles=0, **dict.fromkeys(nombres, 0)
            )
        )


async def ecrit(app: FastAPI) -> dict[str, list[dict[str, Any]]]:
    """Tout ce qu'une clôture peut écrire, et ce qu'elle lit."""
    modeles = (GameResult, GameStatistics, PlayerStatistics, GameEvent)
    return await base(app) | {m.__tablename__: await lignes_de(app, m) for m in modeles}


async def resultats(app: FastAPI) -> dict[uuid.UUID, tuple[str | None, int, int, int]]:
    """Le pseudo, la couleur, les tuiles et les points de chaque ligne d'instantané."""
    return {
        ligne["player_game_id"]: (
            ligne["pseudo"],
            ligne["color_id"],
            ligne["tiles"],
            ligne["score"],
        )
        for ligne in await lignes_de(app, GameResult)
    }


async def joueurs_aux_statistiques(app: FastAPI) -> list[uuid.UUID]:
    return [ligne["player_game_id"] for ligne in await lignes_de(app, PlayerStatistics)]


async def fins(app: FastAPI, partie: ActiveGame) -> list[dict[str, Any]]:
    return [charge for type_, charge in await journal_de(app, partie) if type_ == "game_ended"]


# ─── Quand elle se clôt ───────────────────────────────────────────────────────


async def test_avant_son_terme_rien_ne_change(
    app: FastAPI, moi: OpenedSession, commune: ActiveGame
) -> None:
    avant = await ecrit(app)

    await clore(app, commune, commune.ends_at - timedelta(microseconds=1))

    assert await ecrit(app) == avant


async def test_a_son_terme_la_partie_se_clot_et_refuse_les_lots(
    app: FastAPI, moi: OpenedSession, commune: ActiveGame
) -> None:
    """Le lot refusé est arrivé une seconde avant le terme : seule la clôture l'arrête."""
    await clore(app, commune)

    assert await statut_de(app, commune) == "ended_by_timer"
    assert (await journal_de(app, commune))[-1] == ("game_ended", {"status": "ended_by_timer"})
    arrivee = commune.ends_at - s(1)
    with pytest.raises(NoActiveGame):
        await appliquer(app, moi, lot(arrivee, point(arrivee, REPUBLIQUE)))


async def test_rejouee_sur_une_partie_close_la_cloture_ne_change_rien(
    app: FastAPI, inscrire: Inscrire, moi: OpenedSession, alice: OpenedSession, commune: ActiveGame
) -> None:
    await jouer_une_partie(app, inscrire, moi, alice, commune)
    await un_tour(app)
    close = await ecrit(app)
    assert await statut_de(app, commune) == "ended_by_timer", "témoin"

    await clore(app, commune)
    await un_tour(app)

    assert await ecrit(app) == close


async def test_deux_clotures_simultanees_n_en_font_qu_une(
    app: FastAPI, moi: OpenedSession, commune: ActiveGame
) -> None:
    await en_concurrence(app, fermeture(commune), fermeture(commune))

    assert await fins(app, commune) == [{"status": "ended_by_timer"}]


async def test_au_terme_sans_joueur_present_la_partie_est_a_la_neutralisation(
    app: FastAPI, moi: OpenedSession, commune: ActiveGame
) -> None:
    """Elle finit `abandoned`, sans instantané ni statistiques de joueur."""
    await faire_partir(app, moi, commune)

    await un_tour(app)
    await clore(app, commune)
    assert (await statut_de(app, commune), await lignes_de(app, GameStatistics)) == ("active", [])
    await neutraliser(app)

    assert await fins(app, commune) == [{"status": "abandoned"}]
    assert [len(await lignes_de(app, m)) for m in (GameResult, PlayerStatistics)] == [0, 0]
    assert [ligne["game_id"] for ligne in await lignes_de(app, GameStatistics)] == [commune.id]


# ─── L'instantané de fin ──────────────────────────────────────────────────────


async def test_l_instantane_porte_les_tuiles_et_les_points_des_seuls_joueurs_presents(
    app: FastAPI, inscrire: Inscrire, moi: OpenedSession, alice: OpenedSession, commune: ActiveGame
) -> None:
    chloe, revenue = await jouer_une_partie(app, inscrire, moi, alice, commune)
    a_moi, a_alice = await participation(app, moi), await participation(app, alice)

    assert await clore(app, commune) is False, "les tuiles d'un parti ne sont pas une divergence"

    assert await resultats(app) == {
        a_moi: (moi.pseudo, 1, 3, 300),
        a_alice: (alice.pseudo, 2, 1, 100),
        revenue: (chloe.pseudo, 3, 1, 100),
    }
    assert {ligne["pattern_id"] for ligne in await lignes_de(app, GameResult)} == {"plein"}


async def test_un_joueur_sans_tuile_a_sa_ligne_a_zero(
    app: FastAPI, moi: OpenedSession, commune: ActiveGame
) -> None:
    await clore(app, commune)

    assert await resultats(app) == {await participation(app, moi): (moi.pseudo, 1, 0, 0)}


@pytest.mark.parametrize("supprime", ["avant", "apres"])
async def test_un_compte_supprime_autour_de_la_cloture_laisse_une_ligne_sans_pseudo(
    app: FastAPI,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    supprime: str,
) -> None:
    """Au terme atteint, sa participation reste présente : ses tuiles et ses points comptent."""
    a_moi, a_alice = await participation(app, moi), await participation(app, alice)
    await marcher(app, alice, commune.ends_at - s(60), REPUBLIQUE, TEMPLE)

    if supprime == "apres":
        await clore(app, commune)
    async with fabrique_de(app).begin() as session:
        await delete_account(session, alice.account_id, commune.ends_at)
    if supprime == "avant":
        await clore(app, commune)

    assert await resultats(app) == {a_moi: (moi.pseudo, 1, 0, 0), a_alice: (None, 2, 2, 200)}
    assert await joueurs_aux_statistiques(app) == [a_moi]


# ─── Une divergence ───────────────────────────────────────────────────────────


@pytest.fixture
def sentry() -> Iterator[TransportEnMemoire]:
    """Le vrai client, toutes intégrations actives, sur un transport en mémoire."""
    local, transport = client_sentry()
    with sentry_sdk.isolation_scope() as portee:
        portee.set_client(local)
        yield transport


def alertes(transport: TransportEnMemoire) -> list[dict[str, Any]]:
    return [e for e in transport.evenements if e.get("fingerprint", [None])[0] == ALERT]


async def _retirer_une_tuile(app: FastAPI, partie: ActiveGame, _: uuid.UUID) -> None:
    async with fabrique_de(app).begin() as session:
        await session.execute(delete(Tile).where(Tile.cell == cell_at(*REPUBLIQUE)))


async def _donner_une_tuile(app: FastAPI, partie: ActiveGame, joueur: uuid.UUID) -> None:
    async with fabrique_de(app).begin() as session:
        await session.execute(
            insert(Tile).values(
                game_id=partie.id,
                cell=cell_at(*TEMPLE),
                parent_cell_7=1,
                parent_cell_5=1,
                owner_player_game_id=joueur,
                seq=1,
            )
        )


Fausser = Callable[[FastAPI, ActiveGame, uuid.UUID], Awaitable[None]]


@pytest.mark.parametrize("fausser", [_retirer_une_tuile, _donner_une_tuile])
async def test_une_divergence_garde_le_journal_et_part_dans_sentry_apres_le_commit(
    app: FastAPI,
    moi: OpenedSession,
    commune: ActiveGame,
    sentry: TransportEnMemoire,
    fausser: Fausser,
) -> None:
    a_moi = await participation(app, moi)
    await marcher(app, moi, commune.ends_at - s(60), REPUBLIQUE)
    await fausser(app, commune, a_moi)
    partis_au_commit: list[int] = []

    async with open_resources(app.state.settings) as ressources:
        event.listen(
            ressources.engine.sync_engine,
            "commit",
            lambda _: partis_au_commit.append(len(sentry.evenements)),
        )
        await close_due_games(ressources)

    assert await statut_de(app, commune) == "ended_by_timer"
    assert await resultats(app) == {a_moi: (moi.pseudo, 1, 1, 100)}
    assert partis_au_commit == [0]
    (evenement,) = sentry.evenements
    assert (evenement["level"], evenement["fingerprint"], evenement["message"]) == (
        "error",
        [ALERT, "classement-divergent"],
        f"partie {commune.id} : tuiles et journal divergent",
    )
    texte = json.dumps(evenement)
    assert moi.pseudo is not None
    for interdit in (moi.pseudo, str(a_moi), *map(str, REPUBLIQUE), hexa(REPUBLIQUE), hexa(TEMPLE)):
        assert interdit not in texte


async def test_une_divergence_dont_le_commit_echoue_n_alerte_pas(
    app: FastAPI, moi: OpenedSession, commune: ActiveGame, sentry: TransportEnMemoire
) -> None:
    await marcher(app, moi, commune.ends_at - s(60), REPUBLIQUE)
    await _retirer_une_tuile(app, commune, commune.id)

    def refuser(_: object) -> None:
        raise RuntimeError("commit refusé")

    async with open_resources(app.state.settings) as ressources:
        event.listen(ressources.engine.sync_engine, "commit", refuser)
        await close_due_games(ressources)

    assert await statut_de(app, commune) == "active"
    assert alertes(sentry) == []
    (echec,) = sentry.evenements
    assert str(commune.id) in json.dumps(echec["logentry"]), "l'échec, lui, est signalé"


async def test_sans_divergence_aucune_alerte_ne_part(
    app: FastAPI,
    inscrire: Inscrire,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    sentry: TransportEnMemoire,
) -> None:
    await jouer_une_partie(app, inscrire, moi, alice, commune)

    await un_tour(app)

    assert await statut_de(app, commune) == "ended_by_timer"
    assert sentry.evenements == []


# ─── Les courses ──────────────────────────────────────────────────────────────

DEUX_ORDRES = pytest.mark.parametrize(
    "cloture_d_abord", [True, False], ids=["cloture-d-abord", "cloture-ensuite"]
)


@DEUX_ORDRES
async def test_la_cloture_et_la_suppression_d_un_compte_finissent_de_meme_dans_les_deux_ordres(
    app: FastAPI,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
    cloture_d_abord: bool,
) -> None:
    a_moi, a_alice = await participation(app, moi), await participation(app, alice)
    await marcher(app, alice, commune.ends_at - s(60), REPUBLIQUE)

    async def supprimer(session: AsyncSession) -> None:
        await delete_account(session, alice.account_id, commune.ends_at)

    gestes = (fermeture(commune), supprimer)
    await en_concurrence(app, *(gestes if cloture_d_abord else gestes[::-1]))

    assert await statut_de(app, commune) == "ended_by_timer"
    assert await resultats(app) == {a_moi: (moi.pseudo, 1, 0, 0), a_alice: (None, 2, 1, 100)}
    assert await joueurs_aux_statistiques(app) == [a_moi]


async def test_la_cloture_n_attend_pas_le_compte_que_tient_une_suppression(
    app: FastAPI, moi: OpenedSession, alice: OpenedSession, commune: ActiveGame
) -> None:
    """La suppression tient le compte et attend la partie, que la clôture tient déjà : si celle-ci
    demandait le compte, les deux s'interbloqueraient (décision 5 de #192)."""

    async def supprimer() -> None:
        async with fabrique_de(app).begin() as session:
            await delete_account(session, alice.account_id, commune.ends_at)

    async with fabrique_de(app).begin() as session:
        await session.execute(select(Game.id).where(Game.id == commune.id).with_for_update())
        suppression = asyncio.create_task(supprimer())
        await attendre_un_verrou(app, suppression)
        await fermeture(commune)(session)
    await suppression

    assert await statut_de(app, commune) == "ended_by_timer"
    assert await joueurs_aux_statistiques(app) == [await participation(app, moi)]


@DEUX_ORDRES
async def test_un_lot_recu_avant_le_terme_compte_ou_se_refuse_selon_qui_passe_le_premier(
    app: FastAPI, moi: OpenedSession, commune: ActiveGame, cloture_d_abord: bool
) -> None:
    a_moi, arrivee = await participation(app, moi), commune.ends_at - s(1)

    envoyer = application(moi, lot(arrivee, point(arrivee, REPUBLIQUE)))
    if cloture_d_abord:
        with pytest.raises(NoActiveGame):
            await en_concurrence(app, fermeture(commune), envoyer)
    else:
        await en_concurrence(app, envoyer, fermeture(commune))

    assert await statut_de(app, commune) == "ended_by_timer"
    attendues = (0, 0) if cloture_d_abord else (1, 100)
    assert await resultats(app) == {a_moi: (moi.pseudo, 1, *attendues)}


@DEUX_ORDRES
async def test_le_depart_du_dernier_joueur_au_terme_donne_une_seule_fin(
    app: FastAPI, moi: OpenedSession, commune: ActiveGame, cloture_d_abord: bool
) -> None:
    def partir(session: AsyncSession) -> Coroutine[Any, Any, None]:
        return leave_game(session, moi.account_id, commune.id, commune.ends_at - s(1))

    if cloture_d_abord:
        with pytest.raises(ParticipationRefused, match="partie_terminee"):
            await en_concurrence(app, fermeture(commune), partir)
    else:
        await en_concurrence(app, partir, fermeture(commune))
    await neutraliser(app)

    fin = "ended_by_timer" if cloture_d_abord else "abandoned"
    assert await fins(app, commune) == [{"status": fin}]
    assert len(await resultats(app)) == (1 if cloture_d_abord else 0)


# ─── Le worker ────────────────────────────────────────────────────────────────


@pytest.mark.parametrize("en_echec", [0, 1], ids=["la-premiere", "la-seconde"])
async def test_une_partie_qui_echoue_est_journalisee_et_n_empeche_pas_l_autre(
    app: FastAPI,
    inscrire: Inscrire,
    moi: OpenedSession,
    commune: ActiveGame,
    caplog: pytest.LogCaptureFixture,
    en_echec: int,
) -> None:
    parties = [commune, await creer_partie(app, await inscrire())]
    fautive, autre = parties[en_echec], parties[1 - en_echec]
    await empecher(app, fautive)

    with caplog.at_level(logging.ERROR):
        await un_tour(app)

    assert [await statut_de(app, p) for p in (fautive, autre)] == ["active", "ended_by_timer"]
    assert (await fins(app, fautive), len(await resultats(app))) == ([], 1)
    (echec,) = [trace for trace in caplog.records if trace.exc_info]
    assert str(fautive.id) in echec.getMessage()


async def test_l_arret_du_worker_traverse_la_cloture(
    app: FastAPI, moi: OpenedSession, commune: ActiveGame, monkeypatch: pytest.MonkeyPatch
) -> None:
    async def annulee(*_: object) -> bool:
        raise asyncio.CancelledError

    monkeypatch.setattr(cloture, "close_game", annulee)

    with pytest.raises(asyncio.CancelledError):
        await un_tour(app)


def test_la_cloture_est_une_tache_du_worker_toutes_les_cinq_secondes() -> None:
    assert TASKS["cloture"] == (5.0, close_due_games)
