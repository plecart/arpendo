"""Le flux SSE pour la suite : servir l'application pour de vrai, lire un flux, tenir une carte.

`ASGITransport` rend la réponse entière d'un coup : il ne voit pas un flux.
"""

import asyncio
import json
import uuid
from collections.abc import AsyncIterator, Callable
from contextlib import asynccontextmanager, suppress
from typing import Any, NamedTuple

import pytest
import uvicorn
from fastapi import FastAPI
from httpx import AsyncClient, Response
from sqlalchemy import func, select

from arpendo_api.core.journal import JOURNAL_CHANNEL

BORNE = 10.0
"""Secondes au-delà desquelles une attente fait échouer le test ; aucune ne l'atteint en vert."""


@asynccontextmanager
async def servir(app: FastAPI) -> AsyncIterator[str]:
    """Sert l'application, dont le cycle de vie tourne déjà, dans la boucle du test. Rend son
    adresse.

    `uvicorn.Server.startup`, sans `serve`, qui poserait ses gestionnaires de signaux sur la suite,
    ni `shutdown` : sous Windows, une connexion réinitialisée par le client fait attendre sans fin
    son `wait_closed` (`asyncio/proactor_events.py`, `_call_connection_lost`).
    """
    config = uvicorn.Config(app, host="127.0.0.1", port=0, lifespan="off", log_config=None)
    config.load()
    serveur = uvicorn.Server(config)
    serveur.lifespan = config.lifespan_class(config)
    await serveur.startup()
    try:
        yield f"http://127.0.0.1:{serveur.servers[0].sockets[0].getsockname()[1]}"
    finally:
        app.state.broadcaster.stop()
        serveur.servers[0].close()
        ouvertes, taches = serveur.server_state.connections, serveur.server_state.tasks
        for connexion in list(ouvertes):
            connexion.shutdown()
        await attendre(lambda: not ouvertes and not taches)


@asynccontextmanager
async def annonces_du_journal(app: FastAPI) -> AsyncIterator[asyncio.Queue[str]]:
    """Écoute `JOURNAL_CHANNEL` sur une connexion à soi. Rend la file des annonces délivrées."""
    annonces = asyncio.Queue[str]()

    def noter(_: object, __: int, ___: str, charge: object) -> None:
        annonces.put_nowait(str(charge))

    async with app.state.engine.connect() as connexion, asyncio.timeout(BORNE):
        ecouteur = (await connexion.get_raw_connection()).driver_connection
        await ecouteur.add_listener(JOURNAL_CHANNEL, noter)
        try:
            yield annonces
        finally:
            await ecouteur.remove_listener(JOURNAL_CHANNEL, noter)


class Message(NamedTuple):
    """Un événement SSE ; `id` est `None` s'il n'en porte pas."""

    type: str
    id: str | None
    data: Any


class Flux:
    """Une ouverture de flux, admise ou refusée."""

    def __init__(self, reponse: Response) -> None:
        self.reponse = reponse
        self._messages = self._lire()

    async def _lire(self) -> AsyncIterator[Message]:
        champs: dict[str, str] = {}
        async for ligne in self.reponse.aiter_lines():
            champ, _, valeur = ligne.partition(": ")
            if champ:
                champs[champ] = valeur
            elif not ligne and champs:
                yield Message(champs["event"], champs.get("id"), json.loads(champs["data"]))
                champs = {}

    async def suivant(self) -> Message:
        async with asyncio.timeout(BORNE):
            return await anext(self._messages)

    async def reste(self) -> list[Message]:
        """Tout jusqu'à la fin du flux. Une coupure au milieu de la réponse lève
        `httpx.RemoteProtocolError`."""
        async with asyncio.timeout(BORNE):
            return [message async for message in self._messages]


async def ouvrir_flux(client: AsyncClient, partie: object, jeton: str, curseur: str | None) -> Flux:
    """Ouvre un flux avec ce jeton et ce `Last-Event-ID` ; le corps d'un refus est déjà lu."""
    en_tetes = {b"Authorization": f"Bearer {jeton}".encode()}
    if curseur is not None:
        en_tetes[b"Last-Event-ID"] = curseur.encode()
    demande = client.build_request("GET", f"/v1/partie/{partie}/flux", headers=en_tetes)
    reponse = await client.send(demande, stream=True)
    if reponse.status_code != 200:
        await reponse.aread()
    return Flux(reponse)


class Carte:
    """Ce que tient un client : l'état complet, puis chaque message appliqué par-dessus."""

    def __init__(self, etat: dict[str, Any]) -> None:
        self.curseur: str = etat["curseur"]
        self.tuiles = {
            cell: joueur["player_game_id"] for joueur in etat["joueurs"] for cell in joueur["cells"]
        }
        self.joueurs = {
            joueur["player_game_id"]: {nom: joueur[nom] for nom in joueur if nom != "cells"}
            for joueur in etat["joueurs"]
        }

    def appliquer(self, message: Message) -> None:
        assert (message.type, message.id is None) == ("changements", False)
        self.curseur = message.id or ""
        for cell, proprietaire in message.data["cells"].items():
            self.tuiles[cell] = proprietaire
            if proprietaire is None:
                del self.tuiles[cell]
        for joueur in message.data["joueurs"]:
            self.joueurs[joueur["player_game_id"]] = joueur
        for parti in message.data["partis"]:
            self.joueurs.pop(parti, None)

    async def suivre(self, flux: Flux, curseur: str) -> list[Message]:
        """Applique les messages du flux jusqu'à celui de ce curseur ; les rend."""
        recus = []
        while self.curseur != curseur:
            recus.append(await flux.suivant())
            self.appliquer(recus[-1])
        return recus


async def annonces_entendues(app: FastAPI) -> None:
    """Attend que l'écoute soit ouverte et ait livré toute annonce commise jusqu'ici : PostgreSQL
    les délivre dans l'ordre des commits. Une annonce témoin, refaite tant que rien n'écoute."""
    diffuseur, temoin, entendue = app.state.broadcaster, uuid.uuid4(), asyncio.Event()
    reveiller = diffuseur.wake

    def noter(partie: uuid.UUID) -> None:
        reveiller(partie)
        if partie == temoin:
            entendue.set()

    with pytest.MonkeyPatch.context() as patch:
        patch.setattr(diffuseur, "wake", noter)
        async with asyncio.timeout(BORNE):
            while not entendue.is_set():
                async with app.state.sessionmaker.begin() as session:
                    await session.execute(select(func.pg_notify(JOURNAL_CHANNEL, str(temoin))))
                with suppress(TimeoutError):
                    await asyncio.wait_for(entendue.wait(), 0.05)


async def attendre(condition: Callable[[], bool]) -> None:
    async with asyncio.timeout(BORNE):
        while not condition():
            await asyncio.sleep(0.01)
