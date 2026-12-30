"""Des lots de positions pour la suite : les composer, les appliquer, relire ce qu'ils écrivent. Et
de quoi semer des captures par milliers, sans lot."""

import uuid
from collections.abc import Callable, Coroutine, Sequence
from datetime import datetime, timedelta
from typing import Any

import h3.api.basic_int as h3
from conftest import (
    Inscrire,
    autorisation,
    client_de,
    creer_partie,
    fabrique_de,
    faire_partir,
    rejoindre_partie,
)
from fastapi import FastAPI
from sqlalchemy import select, text, update
from sqlalchemy.ext.asyncio import AsyncSession
from sqlalchemy.orm import DeclarativeBase

from arpendo_api.core.resources import open_resources
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.partie.models import Game, PlayerGame
from arpendo_api.domains.partie.participation import ActiveGame
from arpendo_api.domains.territoire.cloture import close_game
from arpendo_api.domains.territoire.grid import cell_at, cell_to_hex
from arpendo_api.domains.territoire.models import CaptureEvent, PositionBatch, StealLock, Tile
from arpendo_api.domains.territoire.neutralisation import neutralize_departed, neutralize_next
from arpendo_api.domains.territoire.positions import AppliedBatch, Batch, Point, apply_batch

MARGE = 30.0

Lieu = tuple[float, float]

REPUBLIQUE: Lieu = (48.86745, 2.3635)
TEMPLE: Lieu = (48.8648, 2.3607)
PORTE_SAINT_MARTIN: Lieu = (48.8665, 2.3553)
"""Trois tuiles à plus de 350 m l'une de l'autre, celles de `regles-de-capture.json`."""


def lieux_eloignes(nombre: int) -> tuple[Lieu, ...]:
    """Autant de lieux, à plus d'un kilomètre l'un de l'autre : une tuile chacun."""
    return tuple((48.80 + rang / 100, 2.35) for rang in range(nombre))


def s(secondes: float) -> timedelta:
    return timedelta(seconds=secondes)


def z(instant: datetime) -> str:
    """Cet instant UTC, tel que l'api l'écrit en JSON."""
    return instant.isoformat().replace("+00:00", "Z")


def hexa(lieu: Lieu) -> str:
    return cell_to_hex(cell_at(*lieu))


def point(heure: datetime, lieu: Lieu, marge: float = 10.0, simulee: bool = False) -> Point:
    return Point(heure, *lieu, accuracy=marge, is_mock=simulee)


def lot(envoi: datetime, *points: Point, id: uuid.UUID | None = None) -> Batch:
    return Batch(id or uuid.uuid4(), envoi, points)


def application(
    joueur: OpenedSession, recu: Batch, arrivee: datetime | None = None
) -> Callable[[AsyncSession], Coroutine[Any, Any, AppliedBatch]]:
    """Ce qui applique le lot dans une session, sans commettre ; sans latence, sauf à dater son
    arrivée."""

    def dans(session: AsyncSession) -> Coroutine[Any, Any, AppliedBatch]:
        return apply_batch(session, joueur.account_id, recu, arrivee or recu.sent_at, MARGE)

    return dans


async def appliquer(
    app: FastAPI, joueur: OpenedSession, recu: Batch, arrivee: datetime | None = None
) -> AppliedBatch:
    """Applique le lot et commet."""
    async with fabrique_de(app)() as session:
        rendu = await application(joueur, recu, arrivee)(session)
        await session.commit()
    return rendu


async def marcher(
    app: FastAPI, joueur: OpenedSession, heure: datetime, *lieux: Lieu
) -> dict[str, Any]:
    """Un lot d'une position par lieu, toutes à cette heure, envoyé et reçu aussitôt."""
    rendu = await appliquer(app, joueur, lot(heure, *(point(heure, lieu) for lieu in lieux)))
    return rendu.outcome


def prises(reponse: dict[str, Any]) -> list[str]:
    return [capture["cell"] for capture in reponse["captures"]]


async def lignes_de(app: FastAPI, modele: type[DeclarativeBase]) -> list[dict[str, Any]]:
    """Les lignes d'une table, dans l'ordre de sa clé primaire."""
    table = modele.__table__
    async with fabrique_de(app)() as session:
        lues = await session.execute(select(table).order_by(*table.primary_key))
        return [dict(ligne) for ligne in lues.mappings()]


async def base(app: FastAPI) -> dict[str, list[dict[str, Any]]]:
    """Tout ce qu'un lot peut écrire."""
    modeles = (Game, PlayerGame, Tile, CaptureEvent, StealLock, PositionBatch)
    return {modele.__tablename__: await lignes_de(app, modele) for modele in modeles}


async def compter(app: FastAPI, captures: int) -> None:
    """Pose le compte de captures de la partie, la seule du test."""
    async with fabrique_de(app)() as session:
        await session.execute(update(Game).values(capture_count=captures))
        await session.commit()


async def liberer(app: FastAPI, partie: ActiveGame) -> bool:
    """Une étape de la neutralisation, commise."""
    async with fabrique_de(app).begin() as session:
        return await neutralize_next(session, partie.id)


async def neutraliser(app: FastAPI) -> None:
    """Un tour du worker, sur ses propres ressources."""
    async with open_resources(app.state.settings) as ressources:
        await neutralize_departed(ressources)


async def clore(app: FastAPI, partie: ActiveGame, heure: datetime | None = None) -> bool:
    """La clôture de cette partie, commise, à son terme sauf à dater ; rend s'il y a divergence."""
    async with fabrique_de(app).begin() as session:
        return await close_game(session, partie.id, heure or partie.ends_at)


async def participation(app: FastAPI, joueur: OpenedSession) -> uuid.UUID:
    async with fabrique_de(app)() as session:
        lue = await session.scalars(
            select(PlayerGame.id).where(PlayerGame.account_id == joueur.account_id)
        )
        return lue.one()


async def jouer_une_partie(
    app: FastAPI,
    inscrire: Inscrire,
    moi: OpenedSession,
    alice: OpenedSession,
    partie: ActiveGame,
) -> tuple[OpenedSession, uuid.UUID]:
    """Une partie dont les comptes s'écrivent à la main, un geste par heure, sur six tuiles A à F :

    1. `moi` prend A, B, C ; 2. Alice vole A à `moi` et prend D ; 3. Chloé, arrivée, vole B à `moi`
    et prend E, F ; 4. `moi` vole A à Alice ; 5. Chloé part ; 6. `moi` reprend B, sans victime ;
    7. Chloé revient et reprend E, sans victime. F reste à personne : son auteur est parti.

    À la fin, `moi` a A, B, C ; Alice, D ; Chloé, E. Un voisin prend les six dans une autre partie.
    Rend Chloé, et sa seconde participation.
    """
    a, b, c, d, e, f = lieux_eloignes(6)

    def heure_suivante() -> datetime:
        app.state.clock.instant += timedelta(hours=1)
        heure: datetime = app.state.clock.instant
        return heure

    voisin, chloe = await inscrire(), await inscrire()
    await creer_partie(app, voisin)
    await marcher(app, voisin, heure_suivante(), a, b, c, d, e, f)

    await marcher(app, moi, heure_suivante(), a, b, c)
    await marcher(app, alice, heure_suivante(), a, d)
    premiere = await rejoindre_partie(app, chloe, partie.code, 3)
    await marcher(app, chloe, heure_suivante(), b, e, f)
    ancienne = await participation(app, chloe)
    await marcher(app, moi, heure_suivante(), a)
    await faire_partir(app, chloe, premiere)
    await marcher(app, moi, heure_suivante(), b)
    await rejoindre_partie(app, chloe, partie.code, 3)
    await marcher(app, chloe, heure_suivante(), e)
    siennes = select(PlayerGame.id).where(
        PlayerGame.account_id == chloe.account_id, PlayerGame.id != ancienne
    )
    async with fabrique_de(app)() as session:
        return chloe, (await session.scalars(siennes)).one()


def voisines(nombre: int) -> list[int]:
    """Autant de tuiles réelles et voisines, par anneaux autour de `REPUBLIQUE`."""
    rayon = 0
    while 1 + 3 * rayon * (rayon + 1) < nombre:
        rayon += 1
    disque: list[int] = h3.grid_disk(cell_at(*REPUBLIQUE), rayon)
    return disque[:nombre]


SEMIS = text("""
    WITH prises AS (
        INSERT INTO capture_event (game_id, cell, player_game_id, captured_at, batch_id)
        SELECT :partie, cell, joueur, :heure, gen_random_uuid()
        FROM unnest(CAST(:cells AS bigint[]), CAST(:joueurs AS uuid[])) AS semis (cell, joueur)
        RETURNING seq, cell, player_game_id
    )
    INSERT INTO tile (game_id, cell, parent_cell_7, parent_cell_5, owner_player_game_id, seq)
    SELECT :partie, cell, 1, 1, player_game_id, seq FROM prises
""")


async def semer(
    app: FastAPI,
    partie: uuid.UUID,
    joueurs: Sequence[uuid.UUID],
    cells: Sequence[int],
    heure: datetime,
) -> None:
    """Une capture par cellule, neutre jusque-là, les participations à tour de rôle : le journal et
    les tuiles, d'un seul ordre, sans passer par la règle."""
    async with fabrique_de(app).begin() as session:
        await session.execute(
            SEMIS,
            {
                "partie": partie,
                "cells": cells,
                "joueurs": [joueurs[rang % len(joueurs)] for rang in range(len(cells))],
                "heure": heure,
            },
        )


def corps_de(envoye: Batch) -> dict[str, Any]:
    """Le corps JSON de ce lot, tel que le téléphone l'envoie à `POST /v1/positions`."""
    return {
        "id": str(envoye.id),
        "sent_at": envoye.sent_at.isoformat(),
        "points": [
            {**position._asdict(), "recorded_at": position.recorded_at.isoformat()}
            for position in envoye.points
        ],
    }


async def capturer(app: FastAPI, joueur: OpenedSession, *lieux: Lieu) -> dict[str, Any]:
    """`marcher`, par la route, une minute après le lot précédent : le lot réveille les flux de la
    partie. L'horloge de l'application est celle de `horloge_utc`."""
    app.state.clock.instant += s(60)
    heure = app.state.clock.instant
    async with client_de(app) as client:
        reponse = await client.post(
            "/v1/positions",
            json=corps_de(lot(heure, *(point(heure, lieu) for lieu in lieux))),
            headers=autorisation(app.state.settings, joueur),
        )
    assert reponse.status_code == 200
    rendu: dict[str, Any] = reponse.json()
    return rendu
