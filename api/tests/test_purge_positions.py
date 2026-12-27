"""La purge des lots de positions (cadrage §12.3 ; étude 04, §2) : 72 h, chaque heure."""

import uuid
from datetime import UTC, datetime, timedelta

from conftest import fabrique_de
from fastapi import FastAPI
from sqlalchemy import insert, select, text

from arpendo_api.core.resources import open_resources
from arpendo_api.core.settings import Settings
from arpendo_api.domains.partie.models import PlayerGame
from arpendo_api.domains.territoire.models import PositionBatch
from arpendo_api.domains.territoire.purge import purge_batches
from arpendo_api.worker import TASKS

RETENTION = timedelta(hours=72)
SECONDE = timedelta(seconds=1)


async def recevoir(app: FastAPI, partie: uuid.UUID, *arrivees: datetime) -> None:
    """Un joueur dont un lot est arrivé à chacune de ces heures."""
    joueur = uuid.uuid4()
    async with fabrique_de(app)() as session:
        await session.execute(
            insert(PlayerGame).values(
                id=joueur, game_id=partie, color_id=1, joined_at=min(arrivees)
            )
        )
        for arrivee in arrivees:
            await session.execute(
                insert(PositionBatch).values(
                    player_game_id=joueur,
                    id=uuid.uuid4(),
                    sent_at=arrivee,
                    received_at=arrivee,
                    points=[{}],
                    outcome={},
                )
            )
        await session.commit()


async def restants(app: FastAPI) -> set[datetime]:
    async with fabrique_de(app)() as session:
        return set(await session.scalars(select(PositionBatch.received_at)))


async def test_la_purge_supprime_les_lots_recus_depuis_plus_de_72_heures(
    app: FastAPI, partie: uuid.UUID
) -> None:
    maintenant = datetime.now(UTC)
    terme = maintenant - RETENTION
    await recevoir(app, partie, terme - SECONDE, terme, terme + SECONDE)

    async with fabrique_de(app)() as session:
        await purge_batches(session, maintenant)
        await session.commit()

    assert await restants(app) == {terme, terme + SECONDE}


async def test_la_purge_laisse_un_lot_verrouille_au_tour_suivant_sans_l_attendre(
    app: FastAPI, partie: uuid.UUID
) -> None:
    """Une suppression de compte en cours tient ses lots : l'attendre pourrait interbloquer."""
    maintenant = datetime.now(UTC)
    tenu, libre = maintenant - RETENTION - 2 * SECONDE, maintenant - RETENTION - SECONDE
    await recevoir(app, partie, tenu, libre)

    async with fabrique_de(app)() as suppression, fabrique_de(app)() as session:
        await suppression.execute(
            select(PositionBatch.id).where(PositionBatch.received_at == tenu).with_for_update()
        )
        await session.execute(text("SET LOCAL lock_timeout = '1s'"))
        await purge_batches(session, maintenant)
        await session.commit()

    assert await restants(app) == {tenu}


async def test_la_purge_des_positions_est_une_tache_horaire_du_worker(
    app: FastAPI, partie: uuid.UUID, settings: Settings
) -> None:
    terme, minute = datetime.now(UTC) - RETENTION, timedelta(minutes=1)
    await recevoir(app, partie, terme - minute, terme + minute)
    intervalle, purger = TASKS["positions"]

    async with open_resources(settings) as ressources:
        await purger(ressources)

    assert intervalle == 3600
    assert await restants(app) == {terme + minute}
