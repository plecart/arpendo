"""La purge des sessions mortes (ADR ``backend-09``, décision 6) : une tâche horaire du worker.

Une session révoquée ou expirée est gardée 90 jours — le critère 4 de « MVP fini » se mesure au
nombre de sessions créées par compte —, puis supprimée.
"""

from datetime import UTC, datetime, timedelta

from sqlalchemy import delete, or_
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.resources import Resources
from arpendo_api.domains.compte.models import AuthSession

RETENTION = timedelta(days=90)
"""Ce qu'une session morte reste en base, depuis sa révocation ou son expiration."""

PURGE_INTERVAL = 3600.0
"""Secondes entre deux purges : « la boucle horaire du ``worker`` »."""


async def purge_sessions(session: AsyncSession, now: datetime, idle_seconds: int) -> None:
    """Supprime les sessions révoquées, ou expirées, depuis plus de ``RETENTION``.

    Une session expire ``idle_seconds`` après son dernier rafraîchissement. **Ne commet pas** :
    l'appelant commet.
    """
    cutoff = now - RETENTION
    await session.execute(
        delete(AuthSession).where(
            or_(
                AuthSession.revoked_at < cutoff,
                AuthSession.last_refreshed_at < cutoff - timedelta(seconds=idle_seconds),
            )
        )
    )


async def purge_dead_sessions(resources: Resources) -> None:
    """Un tour de purge, à l'heure murale, sur l'inactivité des réglages du worker."""
    async with resources.sessionmaker() as session:
        await purge_sessions(
            session, datetime.now(UTC), resources.settings.auth_refresh_idle_seconds
        )
        await session.commit()
