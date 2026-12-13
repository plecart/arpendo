"""La surveillance des sauvegardes : quand le `worker` alerte, et quand il se tait.

ADR `backend-03`, décision 2 : une alerte Sentry si l'archivage échoue, ou si la dernière
sauvegarde de base a plus de 26 h. La décision est une fonction pure des relevés et de l'heure,
éprouvée ici à l'horloge injectée ; la lecture réelle de `pg_stat_archiver` tourne sur le
PostgreSQL de la suite, dont `archive_mode` vaut `off` — comme celui de la CI.
"""

import os
from collections.abc import Callable
from datetime import UTC, datetime, timedelta
from pathlib import Path
from typing import Any

import pytest
import sentry_sdk
from conftest import COMPOSE_PROD, document_yaml

from arpendo_api.core.resources import open_resources
from arpendo_api.core.sentry import ALERT
from arpendo_api.core.settings import Settings
from arpendo_api.worker import TASKS, backups
from arpendo_api.worker.backups import (
    ARCHIVING_FAILED,
    BACKUP_STALE,
    Archiver,
    alerts,
    backup_time,
    read_archiver,
    watch_backups,
)

MAINTENANT = datetime(2026, 12, 13, 12, 0, tzinfo=UTC)
"""L'heure injectée : la décision ne lit jamais l'horloge elle-même."""

ARCHIVAGE_SAIN = Archiver("on", last_archived=MAINTENANT - timedelta(minutes=1), last_failed=None)
"""Un archivage qui a réussi il y a une minute et n'a jamais échoué."""


def _marqueur(age: timedelta | None) -> Callable[[], datetime | None]:
    """Un lecteur de marqueur qui rend une sauvegarde de cet âge — ou aucune."""
    return lambda: None if age is None else MAINTENANT - age


def _jamais_lu() -> datetime | None:
    raise AssertionError("le marqueur a été lu alors que l'archivage est désactivé")


@pytest.fixture
def emis(monkeypatch: pytest.MonkeyPatch) -> list[dict[str, Any]]:
    """Les événements remis au SDK Sentry, dans l'ordre — `capture_event` est doublé.

    Doublure d'une **frontière du système**, comme `init` dans `test_sentry.py` : ce qu'on éprouve
    ici est ce que la tâche remet au SDK. Ce que le SDK en fait — l'échantillonneur qui ne tire
    jamais une alerte — est éprouvé sur le vrai client dans `test_sentry.py`, et là seulement : un
    `init` réel installe l'intégration ASGI pour le reste du processus.
    """
    remis: list[dict[str, Any]] = []
    monkeypatch.setattr(sentry_sdk, "capture_event", lambda evenement: remis.append(evenement))
    return remis


@pytest.mark.parametrize(
    ("archiver", "marqueur", "causes"),
    [
        pytest.param(
            ARCHIVAGE_SAIN._replace(last_failed=MAINTENANT),
            _marqueur(timedelta(hours=1)),
            [ARCHIVING_FAILED],
            id="echec-posterieur-au-dernier-archivage",
        ),
        pytest.param(
            Archiver("on", last_archived=None, last_failed=MAINTENANT),
            _marqueur(timedelta(hours=1)),
            [ARCHIVING_FAILED],
            id="echec-sans-aucun-archivage",
        ),
        pytest.param(
            Archiver("on", last_archived=None, last_failed=None),
            _marqueur(timedelta(hours=1)),
            [],
            id="base-neuve-rien-d-archive-rien-d-echoue",
        ),
        pytest.param(
            ARCHIVAGE_SAIN._replace(last_failed=MAINTENANT - timedelta(hours=2)),
            _marqueur(timedelta(hours=1)),
            [],
            id="echec-puis-reprise",
        ),
        pytest.param(
            ARCHIVAGE_SAIN,
            _marqueur(timedelta(hours=26, minutes=1)),
            [BACKUP_STALE],
            id="sauvegarde-de-26h01",
        ),
        pytest.param(
            ARCHIVAGE_SAIN, _marqueur(timedelta(hours=25, minutes=59)), [], id="sauvegarde-de-25h59"
        ),
        pytest.param(ARCHIVAGE_SAIN, _marqueur(None), [BACKUP_STALE], id="marqueur-absent"),
        pytest.param(
            Archiver("on", last_archived=None, last_failed=MAINTENANT),
            _marqueur(None),
            [ARCHIVING_FAILED, BACKUP_STALE],
            id="deux-causes-deux-alertes",
        ),
        pytest.param(
            Archiver("off", last_archived=None, last_failed=MAINTENANT),
            _jamais_lu,
            [],
            id="archivage-desactive",
        ),
    ],
)
def test_la_surveillance_alerte_une_fois_par_cause(
    archiver: Archiver, marqueur: Callable[[], datetime | None], causes: list[str]
) -> None:
    """Une alerte par cause présente, aucune sinon — `archive_mode = off` ne lit pas le marqueur.

    `off` est le poste et la CI : sans archivage, il n'y a ni archive à surveiller ni sauvegarde à
    attendre, et le marqueur n'est même pas lu.
    """
    assert [alerte.cause for alerte in alerts(archiver, marqueur, MAINTENANT)] == causes


async def test_la_lecture_de_l_archivage_tourne_sur_le_postgresql_de_la_suite(
    settings: Settings,
) -> None:
    """`archive_mode` et `pg_stat_archiver`, lus pour de vrai — `off` ici comme en CI."""
    async with open_resources(settings) as ressources, ressources.sessionmaker() as session:
        lu = await read_archiver(session)

    assert lu.mode == "off"
    assert all(date is None or date.tzinfo for date in (lu.last_archived, lu.last_failed))


async def test_sur_une_base_sans_archivage_la_tache_ne_dit_rien(
    settings: Settings, tmp_path: Path, monkeypatch: pytest.MonkeyPatch, emis: list[dict[str, Any]]
) -> None:
    """Le tour réel, sur la base de la suite : marqueur absent, et pourtant aucune alerte."""
    monkeypatch.setattr(backups, "BACKUP_MARKER", tmp_path / "absent")

    async with open_resources(settings) as ressources:
        await watch_backups(ressources)

    assert emis == []


async def test_chaque_cause_part_vers_sentry_en_erreur_sous_sa_propre_empreinte(
    settings: Settings, tmp_path: Path, monkeypatch: pytest.MonkeyPatch, emis: list[dict[str, Any]]
) -> None:
    """Le câblage du tour : relevés → décision → une alerte Sentry par cause.

    Le relevé de `pg_stat_archiver` est doublé : une base qui archive et échoue ne se monte pas
    dans la suite (frontière du système — `archive_mode` ne change qu'au redémarrage du serveur).
    Le marqueur, lui, est un vrai fichier, vieilli de 27 h.
    """
    marqueur = tmp_path / "marqueur"
    marqueur.touch()
    vieux = (datetime.now(UTC) - timedelta(hours=27)).timestamp()
    os.utime(marqueur, (vieux, vieux))
    monkeypatch.setattr(backups, "BACKUP_MARKER", marqueur)

    async def archivage_en_echec(_: object) -> Archiver:
        return Archiver("on", last_archived=None, last_failed=datetime.now(UTC))

    monkeypatch.setattr(backups, "read_archiver", archivage_en_echec)

    async with open_resources(settings) as ressources:
        await watch_backups(ressources)

    assert [evenement["fingerprint"] for evenement in emis] == [
        [ALERT, ARCHIVING_FAILED],
        [ALERT, BACKUP_STALE],
    ]
    assert {evenement["level"] for evenement in emis} == {"error"}


def test_le_marqueur_se_lit_a_sa_date_et_son_absence_vaut_aucune_sauvegarde(
    tmp_path: Path, monkeypatch: pytest.MonkeyPatch
) -> None:
    """La date de modification du fichier, en UTC ; pas de fichier, pas de sauvegarde."""
    marqueur = tmp_path / "marqueur"
    monkeypatch.setattr(backups, "BACKUP_MARKER", marqueur)
    assert backup_time() is None

    marqueur.touch()
    os.utime(marqueur, (0, 86400))
    assert backup_time() == datetime(1970, 1, 2, tzinfo=UTC)


def test_la_surveillance_est_une_tache_horaire_du_worker() -> None:
    """Une entrée de la table des tâches, toutes les heures — « chaque heure », dit l'ADR."""
    assert TASKS["sauvegardes"] == (3600.0, watch_backups)


def test_le_worker_lit_le_marqueur_que_pg_backup_date() -> None:
    """Un même chemin des deux côtés : la constante du `worker`, le `BACKUP_MARKER` du compose.

    Le compose monte le volume au même répertoire dans les deux services (gardé par
    `test_compose_prod.py`) ; ce test tient le fichier lui-même.
    """
    services = document_yaml(COMPOSE_PROD)["services"]
    marqueur = services["pg-backup"]["environment"]["BACKUP_MARKER"]
    assert backups.BACKUP_MARKER.as_posix() == marqueur
