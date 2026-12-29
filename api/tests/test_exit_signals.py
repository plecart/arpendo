"""L'arrêt de l'`api` : le signal d'arrêt finit les flux ouverts, sans quoi uvicorn les attendrait
jusqu'à sa borne (cadrage §13.9, règle 6)."""

import asyncio
import re
import signal
import sys
import time
from collections.abc import Iterator

import pytest
from conftest import carte_de, jeton_d_acces
from fastapi import FastAPI
from flux import BORNE, Flux
from httpx import AsyncClient

from arpendo_api.core.exit_signals import on_exit_signal
from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.sessions import OpenedSession
from arpendo_api.domains.partie.participation import ActiveGame


@pytest.fixture
def recus() -> Iterator[list[int]]:
    """Les SIGTERM que reçoit un gestionnaire déjà en place, comme celui d'uvicorn."""
    numeros: list[int] = []
    avant = signal.signal(signal.SIGTERM, lambda numero, _: numeros.append(numero))
    yield numeros
    signal.signal(signal.SIGTERM, avant)


async def test_le_signal_previent_puis_passe_au_gestionnaire_en_place(recus: list[int]) -> None:
    en_place, arret = signal.getsignal(signal.SIGTERM), asyncio.Event()

    with on_exit_signal(arret.set):
        signal.raise_signal(signal.SIGTERM)
        assert recus == [signal.SIGTERM]
        await asyncio.wait_for(arret.wait(), BORNE)

    assert signal.getsignal(signal.SIGTERM) is en_place


async def test_les_gestionnaires_reviennent_meme_apres_une_erreur(recus: list[int]) -> None:
    en_place = [signal.getsignal(numero) for numero in (signal.SIGTERM, signal.SIGINT)]

    with pytest.raises(RuntimeError), on_exit_signal(recus.clear):
        raise RuntimeError

    assert [signal.getsignal(numero) for numero in (signal.SIGTERM, signal.SIGINT)] == en_place


async def test_un_signal_que_personne_ne_gere_garde_son_effet() -> None:
    assert signal.getsignal(signal.SIGTERM) is signal.SIG_DFL, "témoin"

    with on_exit_signal(lambda: None):
        assert signal.getsignal(signal.SIGTERM) is signal.SIG_DFL


async def test_hors_du_fil_principal_rien_n_est_pose(recus: list[int]) -> None:
    en_place = signal.getsignal(signal.SIGTERM)

    def dans_un_autre_fil() -> bool:
        with on_exit_signal(recus.clear):
            return signal.getsignal(signal.SIGTERM) is en_place

    assert await asyncio.to_thread(dans_un_autre_fil)


BORNE_UVICORN = 20
"""Ce qu'uvicorn attendrait des flux qui ignoreraient l'arrêt."""

SERVEUR = f"""
import signal, sys, threading, uvicorn

def arreter():
    sys.stdin.readline()
    signal.raise_signal(signal.SIGTERM)

# uvicorn relance le signal une fois sorti : sans gestionnaire, il tuerait le processus.
signal.signal(signal.SIGTERM, lambda *_: None)
threading.Thread(target=arreter, daemon=True).start()
uvicorn.run("arpendo_api.main:create_app", factory=True, host="127.0.0.1", port=0,
            timeout_graceful_shutdown={BORNE_UVICORN})
"""
"""Le serveur du conteneur, qui s'envoie SIGTERM à la première ligne reçue : Windows ne sait pas
l'envoyer d'un processus à l'autre."""


async def test_a_l_arret_les_flux_ouverts_finissent_proprement(
    app: FastAPI,
    settings: Settings,
    moi: OpenedSession,
    alice: OpenedSession,
    commune: ActiveGame,
) -> None:
    curseur = (await carte_de(app, moi, commune)).curseur
    processus = await asyncio.create_subprocess_exec(
        *(sys.executable, "-c", SERVEUR),
        stdin=asyncio.subprocess.PIPE,
        stdout=asyncio.subprocess.PIPE,
        stderr=asyncio.subprocess.STDOUT,
    )
    assert processus.stdin is not None and processus.stdout is not None
    try:
        journal = b""
        async with asyncio.timeout(30):
            while (adresse := re.search(rb"http://127\.0\.0\.1:\d+", journal)) is None:
                ligne = await processus.stdout.readline()
                assert ligne, journal.decode(errors="replace")
                journal += ligne
        async with AsyncClient(base_url=adresse[0].decode(), timeout=None) as client:
            ouverts = []
            for joueur in (moi, moi, alice, alice):
                en_tetes = {
                    "Authorization": f"Bearer {jeton_d_acces(settings, joueur)}",
                    "Last-Event-ID": curseur,
                }
                chemin = f"/v1/partie/{commune.id}/flux"
                demande = client.build_request("GET", chemin, headers=en_tetes)
                ouverts.append(Flux(await client.send(demande, stream=True)))
            assert [flux.reponse.status_code for flux in ouverts] == [200] * 4

            debut = time.monotonic()
            processus.stdin.write(b"\n")
            suites = [await flux.reste() for flux in ouverts]
            sortie, _ = await asyncio.wait_for(processus.communicate(), BORNE_UVICORN + BORNE)
            duree = time.monotonic() - debut
    finally:
        if processus.returncode is None:
            processus.kill()
            await processus.wait()
    journal += sortie

    assert suites == [[]] * 4
    assert b"timeout graceful shutdown exceeded" not in journal
    assert b"Finished server process" in journal
    assert (processus.returncode, duree < BORNE_UVICORN / 2) == (0, True)
