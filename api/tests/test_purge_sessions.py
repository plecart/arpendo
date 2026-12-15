"""La purge des sessions (ADR `backend-09`, décision 6) : révoquées ou expirées depuis plus de 90
jours, supprimées par la boucle horaire du worker."""

from collections.abc import Callable
from datetime import UTC, datetime, timedelta

import pytest
from conftest import Ouvrir, fabrique_de, lire_session, modifier_session
from fastapi import FastAPI

from arpendo_api.core.resources import open_resources
from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.purge import purge_sessions
from arpendo_api.worker import TASKS

JOUR = timedelta(days=1)

Dater = Callable[[datetime, timedelta], dict[str, object]]
"""Les colonnes d'une session à cet instant, sous cette inactivité."""


def _revoquee(jours: int) -> Dater:
    return lambda maintenant, _: {
        "revoked_at": maintenant - jours * JOUR,
        "revoked_reason": "logout",
    }


def _expiree(jours: int) -> Dater:
    return lambda maintenant, inactivite: {
        "last_refreshed_at": maintenant - inactivite - jours * JOUR
    }


CAS: dict[str, tuple[Dater, bool]] = {
    "revoquee-il-y-a-91-jours": (_revoquee(91), True),
    "revoquee-il-y-a-90-jours-pile": (_revoquee(90), False),
    "revoquee-il-y-a-89-jours": (_revoquee(89), False),
    "expiree-depuis-91-jours": (_expiree(91), True),
    "expiree-depuis-90-jours-pile": (_expiree(90), False),
    "expiree-depuis-89-jours": (_expiree(89), False),
    "vivante": (lambda maintenant, _: {"last_refreshed_at": maintenant}, False),
}
"""Chaque état d'une session, et si la purge la supprime : « depuis **plus de** 90 jours »."""


@pytest.mark.parametrize(("dater", "purgee"), CAS.values(), ids=CAS)
async def test_la_purge_supprime_ce_qui_est_mort_depuis_plus_de_90_jours(
    app: FastAPI, ouvrir: Ouvrir, settings: Settings, dater: Dater, purgee: bool
) -> None:
    maintenant = datetime.now(UTC)
    inactivite = timedelta(seconds=settings.auth_refresh_idle_seconds)
    ouverte = await ouvrir()
    await modifier_session(app, ouverte, **dater(maintenant, inactivite))

    async with fabrique_de(app)() as session:
        await purge_sessions(session, maintenant, settings.auth_refresh_idle_seconds)
        await session.commit()

    assert (await lire_session(app, ouverte) is None) is purgee


async def test_la_purge_est_une_tache_horaire_du_worker(
    app: FastAPI, ouvrir: Ouvrir, settings: Settings
) -> None:
    """La tâche lit l'inactivité dans les réglages que le worker a ouverts, et commet : expirée
    depuis 91 jours, une session part ; depuis 89, elle reste."""
    maintenant = datetime.now(UTC)
    inactivite = timedelta(seconds=settings.auth_refresh_idle_seconds)
    partie, restee = await ouvrir(), await ouvrir()
    await modifier_session(app, partie, **_expiree(91)(maintenant, inactivite))
    await modifier_session(app, restee, **_expiree(89)(maintenant, inactivite))
    intervalle, purger = TASKS["sessions"]

    async with open_resources(settings) as ressources:
        await purger(ressources)

    assert intervalle == 3600
    assert (await lire_session(app, partie) is None, await lire_session(app, restee) is None) == (
        True,
        False,
    )
