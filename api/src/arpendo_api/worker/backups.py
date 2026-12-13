"""La surveillance des sauvegardes : l'archivage continu des WAL, et la dernière sauvegarde de base.

ADR `backend-03`, décision 2 : une alerte Sentry si l'archivage échoue — `pg_stat_archiver`, lu
chaque heure par le worker — ou si la dernière sauvegarde de base a plus de 26 h. Le moyen du second
contrôle est le **marqueur** de `pg-backup` : un fichier dont la date est celle de la dernière
sauvegarde réussie (`infra/postgres/pg-backup.sh`).

La décision est une fonction pure des relevés et de l'heure (``alerts``) ; la tâche
(``watch_backups``) ne fait que relever, décider, puis émettre une alerte par cause.
"""

from collections.abc import Callable
from datetime import UTC, datetime, timedelta
from pathlib import Path
from typing import NamedTuple

from sqlalchemy import text
from sqlalchemy.ext.asyncio import AsyncSession

from arpendo_api.core.resources import Resources
from arpendo_api.core.sentry import capture_alert

BACKUP_MARKER = Path("/var/lib/arpendo-sauvegarde/marqueur")
"""Le marqueur que `pg-backup` date après chaque sauvegarde réussie, vu du worker.

Monté en lecture seule depuis le volume que `pg-backup` écrit (`infra/compose.prod.yml`, où le
même chemin est son `BACKUP_MARKER`) : le worker en lit la date, il ne peut pas la poser.
"""

BACKUP_MAX_AGE = timedelta(hours=26)
"""L'âge au-delà duquel la dernière sauvegarde de base alerte : 24 h de cycle, 2 h de marge."""

WATCH_INTERVAL = 3600.0
"""Secondes entre deux tours : « chaque heure », dit l'ADR."""

ARCHIVING_FAILED = "archivage-en-echec"
"""La cause d'une alerte d'archivage : le dernier échec est postérieur au dernier succès."""

BACKUP_STALE = "sauvegarde-trop-ancienne"
"""La cause d'une alerte de sauvegarde : le marqueur a plus de 26 h, ou il manque."""


class Archiver(NamedTuple):
    """Le relevé d'archivage du serveur : `archive_mode`, et deux dates de `pg_stat_archiver`."""

    mode: str
    last_archived: datetime | None
    last_failed: datetime | None


class Alert(NamedTuple):
    """Une alerte à émettre : sa cause, qui fait l'empreinte, et le message du moment."""

    cause: str
    message: str


def alerts(
    archiver: Archiver, backup_time: Callable[[], datetime | None], now: datetime
) -> list[Alert]:
    """Les alertes que ces relevés justifient à cette heure — au plus une par cause.

    Args:
        archiver: le relevé du serveur. `archive_mode = off` (le poste, la CI) ne surveille rien :
            sans archivage, ni archive à vérifier ni sauvegarde à attendre.
        backup_time: lit la date du marqueur, ou `None` s'il manque — appelé seulement si
            l'archivage est actif. Une alerte au tout premier démarrage, avant la première
            sauvegarde, est acceptée (décision 5 de #153).
        now: l'heure de référence, avec son fuseau.

    Returns:
        Les alertes, archivage d'abord ; vide quand tout va bien.
    """
    if archiver.mode == "off":
        return []
    found = []
    if archiver.last_failed is not None and (
        archiver.last_archived is None or archiver.last_failed > archiver.last_archived
    ):
        depuis = archiver.last_failed.isoformat(timespec="minutes")
        found.append(Alert(ARCHIVING_FAILED, f"archivage en échec depuis {depuis}"))
    backup = backup_time()
    if backup is None:
        found.append(Alert(BACKUP_STALE, "sauvegarde trop ancienne : aucun marqueur de pg-backup"))
    elif now - backup > BACKUP_MAX_AGE:
        heures = (now - backup) // timedelta(hours=1)
        found.append(Alert(BACKUP_STALE, f"sauvegarde trop ancienne : la dernière a {heures} h"))
    return found


async def read_archiver(session: AsyncSession) -> Archiver:
    """Le relevé d'archivage du serveur, en une requête."""
    releve = await session.execute(
        text(
            "SELECT current_setting('archive_mode'), last_archived_time, last_failed_time"
            " FROM pg_stat_archiver"
        )
    )
    mode, last_archived, last_failed = releve.one()
    return Archiver(mode, last_archived, last_failed)


def backup_time() -> datetime | None:
    """La date de modification du marqueur, en UTC — `None` s'il n'existe pas encore."""
    try:
        return datetime.fromtimestamp(BACKUP_MARKER.stat().st_mtime, UTC)
    except FileNotFoundError:
        return None


async def watch_backups(resources: Resources) -> None:
    """Un tour de surveillance : relever, décider, émettre une alerte par cause."""
    async with resources.sessionmaker() as session:
        archiver = await read_archiver(session)
    for alert in alerts(archiver, backup_time, datetime.now(UTC)):
        capture_alert(alert.cause, alert.message)
