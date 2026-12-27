"""`attendre_un_verrou`, dont dépend chaque test de course sur un verrou."""

import asyncio
import uuid

from conftest import attendre_un_verrou, fabrique_de
from fastapi import FastAPI
from sqlalchemy import select

from arpendo_api.domains.partie.models import Game


async def test_un_verrou_demande_apres_la_premiere_lecture_est_vu(
    app: FastAPI, partie: uuid.UUID
) -> None:
    """Sur un poste chargé, l'attente commence à lire avant que la transaction ne se bloque."""
    fabrique = fabrique_de(app)
    verrou = select(Game.id).where(Game.id == partie).with_for_update()

    async def demander_plus_tard() -> None:
        await asyncio.sleep(0.5)
        async with fabrique() as attente:
            await attente.execute(verrou)

    async with fabrique() as occupante:
        await occupante.execute(verrou)
        tache = asyncio.create_task(demander_plus_tard())
        try:
            await attendre_un_verrou(app, tache)
        finally:
            await occupante.rollback()
            await tache
