"""Jouer un script `sh` d'`infra/` contre de faux binaires — `test_deployer.py`, `test_amorcage.py`.

Chaque faux note ses arguments dans un journal et échoue sur la ligne qu'on lui désigne : l'ordre
des appels est le contrat du script. **Module neutre, sans fixture** : les deux suites se rejouent
sous `dash` avec `--noconftest`.

Il porte aussi ce que les deux scripts et les workflows se partagent, écrit une fois ici pour que
leurs tests le tiennent égal partout.
"""

import os
import subprocess
from collections.abc import Mapping, Sequence
from pathlib import Path

RACINE_DU_DEPOT = Path(__file__).resolve().parents[2]

DEPLOYEUR = "/usr/local/sbin/arpendo-deployer"
"""Là où l'amorçage installe `infra/deployer.sh`, où la clé de déploiement le lance, et où il se
réinstalle après un déploiement réussi."""

RACINE_DU_SERVEUR = "/opt/arpendo"
"""Le répertoire que l'amorçage prépare — `.env`, clone du dépôt — et où le déployeur travaille."""

REGISTRE = "ghcr.io/plecart"
IMAGES = ("arpendo-api", "arpendo-postgres")
"""Les deux images que `ci.yml` publie, que `deploy.yml` réétiquette et que le déployeur désigne."""


def faux(nom: str, suite: str = "") -> str:
    """Un `nom` qui note ses arguments, échoue sur la ligne `ECHEC` et interrompt sur `INTERROMPRE`,
    avant de jouer le shell `suite`.

    L'interruption envoie SIGTERM au script, comme un `kill` pendant qu'il tourne.
    """
    ligne = f'"{nom} $*"'
    return (
        f'#!/bin/sh\necho {ligne} >> "$JOURNAL"\n'
        f'if [ {ligne} = "${{ECHEC-}}" ]; then exit 1; fi\n'
        f'if [ {ligne} = "${{INTERROMPRE-}}" ]; then kill -TERM "$PPID"; fi\n'
        f"{suite}"
    )


def poser_faux(repertoire: Path, binaires: Mapping[str, str]) -> None:
    """Écrit chaque faux, exécutable, dans `repertoire/bin`, que `jouer` met en tête du `PATH`."""
    (repertoire / "bin").mkdir()
    for nom, corps in binaires.items():
        (repertoire / "bin" / nom).write_text(corps, encoding="utf-8", newline="\n")
        (repertoire / "bin" / nom).chmod(0o755)


def jouer(
    script: str,
    repertoire: Path,
    arguments: Sequence[str],
    environnement: Mapping[str, str],
    prelude: str = "",
) -> tuple[subprocess.CompletedProcess[str], list[str] | None]:
    """Joue `infra/<script>` par `sh` depuis `repertoire`, après le shell `prelude` ; rend son
    issue et le journal des faux s'il existe.

    Les arguments passent par l'environnement : sous Windows, `sh` couperait en deux, à son saut de
    ligne, un argument reçu par la ligne de commande.
    """
    journal = repertoire / "journal"
    journal.unlink(missing_ok=True)
    passes = {f"ARGUMENT_{i}": argument for i, argument in enumerate(arguments)}
    fini = subprocess.run(
        ["sh", "-c", " ".join([f'{prelude}exec sh "$SCRIPT"', *(f'"${nom}"' for nom in passes)])],
        cwd=repertoire,
        env={
            **os.environ,
            **passes,
            "SCRIPT": (RACINE_DU_DEPOT / "infra" / script).as_posix(),
            "PATH": f"{repertoire / 'bin'}{os.pathsep}{os.environ['PATH']}",
            "JOURNAL": journal.as_posix(),
            **environnement,
        },
        capture_output=True,
        text=True,
        timeout=10,
    )
    appels = journal.read_text(encoding="utf-8").splitlines() if journal.exists() else None
    return fini, appels
