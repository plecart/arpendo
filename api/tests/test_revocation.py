"""Le script d'administration qui révoque les sessions d'un compte (ADR `backend-09`, décision 2 ;
cadrage §12.6 : pas de back-office)."""

import json
import os
import secrets
import subprocess
import sys
from datetime import UTC, datetime

import pytest
from conftest import Ouvrir, fabrique_de, lire_session
from fastapi import FastAPI

from arpendo_api.domains.compte import revocation
from arpendo_api.domains.compte.revocation import revoke_account_sessions
from arpendo_api.domains.compte.sessions import OpenedSession

MODULE = "arpendo_api.domains.compte.revocation"


async def _raison(app: FastAPI, ouverte: OpenedSession) -> str | None:
    lue = await lire_session(app, ouverte)
    assert lue is not None
    return lue.revoked_reason


async def test_le_service_ferme_les_sessions_vivantes_du_compte_et_d_aucun_autre(
    app: FastAPI, ouvrir: Ouvrir
) -> None:
    """Raison `logout` : la contrainte de `revoked_reason` n'admet que `logout` et `replaced`. Une
    session déjà remplacée garde sa raison."""
    sub = str(secrets.randbits(70))
    remplacee, vivante, voisine = await ouvrir(sub), await ouvrir(sub), await ouvrir()
    instant = datetime.now(UTC)

    async with fabrique_de(app)() as session:
        revoquees = await revoke_account_sessions(session, vivante.account_id, instant)
        await session.commit()

    assert revoquees == 1
    assert [await _raison(app, ouverte) for ouverte in (remplacee, voisine)] == ["replaced", None]
    fermee = await lire_session(app, vivante)
    assert fermee is not None
    assert (fermee.revoked_at, fermee.revoked_reason) == (instant, "logout")


async def test_le_point_d_entree_revoque_les_sessions_du_compte_nomme(
    app: FastAPI, ouvrir: Ouvrir
) -> None:
    """La commande telle que `api/README.md` la fait taper, dans un processus à part, sur la base de
    la suite — que l'environnement hérité désigne."""
    ouverte = await ouvrir()

    execution = subprocess.run(
        [sys.executable, "-m", MODULE, str(ouverte.account_id)],
        capture_output=True,
        text=True,
        encoding="utf-8",
        env=os.environ,
        timeout=60,
        check=False,
    )

    assert execution.returncode == 0, execution.stderr
    (ligne,) = [json.loads(sortie) for sortie in execution.stdout.splitlines() if sortie]
    assert (ligne["event"], ligne["account_id"], ligne["sessions"]) == (
        "auth.sessions_revoquees",
        str(ouverte.account_id),
        1,
    )
    assert await _raison(app, ouverte) == "logout"


def test_un_identifiant_qui_n_est_pas_un_uuid_est_refuse_avant_tout(
    capsys: pytest.CaptureFixture[str],
) -> None:
    with pytest.raises(SystemExit) as sortie:
        revocation.account_id_from(["pas-un-uuid"])

    assert sortie.value.code == 2
    assert "account_id" in capsys.readouterr().err
