"""La suppression du compte efface ses positions (ADR `backend-10`, décision 5 ; #226, décision 8) :
ce qu'elle efface et ce qu'elle garde, puis ses courses contre un lot et contre une autre
suppression."""

import asyncio
import uuid
from collections.abc import Awaitable, Callable
from datetime import datetime, timedelta
from typing import Any

import pytest
from conftest import (
    Forge,
    HorlogeUtc,
    Inscrire,
    attendre_un_verrou,
    autorisation,
    creer_partie,
    en_concurrence,
    fabrique_de,
    inserer_partie,
    refus,
    rejoindre_partie,
)
from fastapi import FastAPI
from httpx import AsyncClient, Response
from lots import (
    MARGE,
    PORTE_SAINT_MARTIN,
    REPUBLIQUE,
    TEMPLE,
    corps_de,
    lignes_de,
    lot,
    marcher,
    participation,
    point,
    s,
)
from sqlalchemy import insert, select, update
from sqlalchemy.exc import DBAPIError
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.compte.suppression import delete_account
from arpendo_api.domains.partie.models import Game, PlayerGame
from arpendo_api.domains.partie.participation import ActiveGame
from arpendo_api.domains.territoire.models import CaptureEvent, PositionBatch, Tile
from arpendo_api.domains.territoire.positions import AppliedBatch, apply_batch

Supprimer = Callable[[], Awaitable[Response]]
"""Supprime le compte de `joueur`, par l'une des deux entrées."""


@pytest.fixture
async def joueur(inscrire: Inscrire, forge: Forge, horloge_utc: HorlogeUtc) -> OpenedSession:
    """Un joueur sans partie, que la forge sait supprimer depuis le web."""
    return await inscrire(forge.sub)


@pytest.fixture(params=["app", "web"])
def supprimer(
    request: pytest.FixtureRequest,
    client: AsyncClient,
    settings: Settings,
    forge: Forge,
    joueur: OpenedSession,
) -> Supprimer:
    async def depuis_l_app() -> Response:
        return await client.delete("/v1/compte", headers=autorisation(settings, joueur))

    async def depuis_le_web() -> Response:
        return await client.post("/v1/compte/suppression-web", json={"id_token": forge.jeton()})

    return depuis_l_app if request.param == "app" else depuis_le_web


@pytest.fixture
async def partie_courte(app: FastAPI, joueur: OpenedSession, horloge_utc: HorlogeUtc) -> ActiveGame:
    """Une partie de `joueur`, d'une demi-heure et déjà échue à l'heure murale, que rien n'a close ;
    l'horloge de l'application est à une seconde de son terme."""
    horloge_utc.instant -= timedelta(hours=1)
    partie = await creer_partie(app, joueur, 1_800)
    horloge_utc.instant = partie.ends_at - s(1)
    return partie


# ─── Ce qui part, ce qui reste ────────────────────────────────────────────────


async def _finir(app: FastAPI, partie: uuid.UUID, table: Any, **valeurs: object) -> None:
    """Pose ces colonnes sur la partie, ou sur ses participations."""
    cle = Game.id if table is Game else PlayerGame.game_id
    async with fabrique_de(app)() as session:
        await session.execute(update(table).where(cle == partie).values(**valeurs))
        await session.commit()


async def test_la_suppression_efface_les_lots_de_toutes_les_participations_du_compte(
    app: FastAPI,
    inscrire: Inscrire,
    joueur: OpenedSession,
    supprimer: Supprimer,
    horloge_utc: HorlogeUtc,
) -> None:
    """Une partie close, une partie quittée et la partie active, partagée avec Alice : de `joueur`,
    il ne reste que des captures sans compte ; d'Alice, tout."""
    maintenant = horloge_utc.instant
    close = await creer_partie(app, joueur)
    await marcher(app, joueur, maintenant, PORTE_SAINT_MARTIN)
    await _finir(app, close.id, Game, status="ended_by_timer")
    quittee = await creer_partie(app, joueur)
    await marcher(app, joueur, maintenant, PORTE_SAINT_MARTIN)
    await _finir(app, quittee.id, PlayerGame, status="left", left_at=maintenant)
    alice, active = await inscrire(), await creer_partie(app, joueur)
    await rejoindre_partie(app, alice, active.code, 2)
    await marcher(app, joueur, maintenant, REPUBLIQUE)
    await marcher(app, alice, maintenant, TEMPLE)
    d_alice = await participation(app, alice)
    captures, tuiles = await lignes_de(app, CaptureEvent), await lignes_de(app, Tile)
    lots = await lignes_de(app, PositionBatch)
    assert (len(captures), len(tuiles), len(lots)) == (4, 4, 4), "témoin : un lot par participation"

    assert (await supprimer()).status_code == 204

    assert await lignes_de(app, PositionBatch) == [
        garde for garde in lots if garde["player_game_id"] == d_alice
    ]
    assert await lignes_de(app, CaptureEvent) == captures
    assert await lignes_de(app, Tile) == tuiles
    participations = await lignes_de(app, PlayerGame)
    assert [p["account_id"] for p in participations if p["id"] != d_alice] == [None] * 3
    reponse = await marcher(app, alice, maintenant + s(1), TEMPLE)
    assert (reponse["tuiles"], reponse["score"]) == (1, 100)


# ─── La suppression et un lot du même joueur, en même temps ───────────────────


@pytest.mark.parametrize("terme_passe", [False, True], ids=["en-cours", "terme-passe-entre-deux"])
async def test_un_lot_en_vol_quand_le_compte_se_supprime_ne_laisse_pas_de_position(
    app: FastAPI,
    joueur: OpenedSession,
    partie_courte: ActiveGame,
    supprimer: Supprimer,
    horloge_utc: HorlogeUtc,
    terme_passe: bool,
) -> None:
    """Le lot tient la partie : la suppression l'attend, même si le terme de la partie passe entre
    l'arrivée du lot et elle."""
    arrivee = horloge_utc.instant
    if terme_passe:
        horloge_utc.instant = partie_courte.ends_at + s(1)

    async def appliquer(session: AsyncSession) -> AppliedBatch:
        envoye = lot(arrivee, point(arrivee, REPUBLIQUE))
        return await apply_batch(session, joueur.account_id, envoye, arrivee, MARGE)

    async def effacer(_: AsyncSession) -> Response:
        return await supprimer()

    applique, reponse = await en_concurrence(app, appliquer, effacer)

    assert (len(applique.outcome["captures"]), reponse.status_code) == (1, 204)
    assert await lignes_de(app, PositionBatch) == []
    assert len(await lignes_de(app, CaptureEvent)) == 1


async def test_un_lot_arrive_pendant_la_suppression_est_refuse_sans_laisser_de_position(
    app: FastAPI,
    client: AsyncClient,
    settings: Settings,
    joueur: OpenedSession,
    partie_courte: ActiveGame,
    horloge_utc: HorlogeUtc,
) -> None:
    """La partie est échue pour la suppression, qui la tient quand même, et ce lot reçu une seconde
    avant le terme l'attend."""
    arrivee = horloge_utc.instant
    envoye = corps_de(lot(arrivee, point(arrivee, REPUBLIQUE)))

    async def effacer(session: AsyncSession) -> None:
        await delete_account(session, joueur.account_id, partie_courte.ends_at + s(1))

    async def envoyer(_: AsyncSession) -> Response:
        en_tetes = autorisation(settings, joueur)
        return await client.post("/v1/positions", json=envoye, headers=en_tetes)

    _, reponse = await en_concurrence(app, effacer, envoyer)

    assert (reponse.status_code, reponse.json()) == (409, refus("aucune_partie_active"))
    assert [await lignes_de(app, table) for table in (PositionBatch, CaptureEvent)] == [[], []]


# ─── Deux suppressions qui se croisent ────────────────────────────────────────


async def _parties_partagees(app: FastAPI, *joueurs: OpenedSession) -> list[uuid.UUID]:
    """Trois parties échues que rien n'a closes, où chacun participe encore, rangées en base dans
    l'ordre inverse de leurs identifiants ; les rend par identifiant croissant."""
    identifiants = sorted(uuid.uuid4() for _ in range(3))
    async with fabrique_de(app)() as session:
        for identifiant in reversed(identifiants):
            debut = datetime.fromisoformat("2026-01-01T00:00:00Z")
            await inserer_partie(
                session, id=identifiant, created_at=debut, ends_at=debut + timedelta(hours=1)
            )
            await session.execute(
                insert(PlayerGame),
                [
                    {
                        "game_id": identifiant,
                        "account_id": joueur.account_id,
                        "color_id": couleur,
                        "joined_at": debut,
                    }
                    for couleur, joueur in enumerate(joueurs, start=1)
                ],
            )
        await session.commit()
    return identifiants


async def test_deux_suppressions_simultanees_prennent_leurs_parties_dans_le_meme_ordre(
    app: FastAPI, client: AsyncClient, settings: Settings, inscrire: Inscrire
) -> None:
    """La première partie est tenue : une suppression attend devant elle sans rien tenir des
    suivantes. C'est ce qui interdit à deux suppressions de s'attendre l'une l'autre."""
    alice, bruno = await inscrire(), await inscrire()
    premiere, *suivantes = await _parties_partagees(app, alice, bruno)

    async def supprimer(joueur: OpenedSession) -> Response:
        return await client.delete("/v1/compte", headers=autorisation(settings, joueur))

    async with fabrique_de(app)() as tenante:
        await tenante.execute(select(Game.id).where(Game.id == premiere).with_for_update())
        suppressions = [asyncio.create_task(supprimer(alice))]
        await attendre_un_verrou(app, suppressions[0])
        suppressions.append(asyncio.create_task(supprimer(bruno)))
        libres = select(Game.id).where(Game.id.in_(suivantes)).order_by(Game.id)
        try:
            await tenante.execute(libres.with_for_update(nowait=True))
        except DBAPIError:
            pytest.fail("la suppression tient une partie suivante avant d'avoir la première")
        finally:
            await tenante.rollback()
            reponses = await asyncio.gather(*suppressions)

    assert [reponse.status_code for reponse in reponses] == [204, 204]
    assert {p["account_id"] for p in await lignes_de(app, PlayerGame)} == {None}
