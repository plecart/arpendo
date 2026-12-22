"""Le script de déploiement côté serveur, `infra/deployer.sh` (#47), joué par `sh`.

La clé de déploiement ne peut rien faire d'autre que lancer ce script, en root, avec **un argument
que le client choisit** : c'est une frontière de confiance. D'où la première table — tout ce qui
n'est pas un tag `vX.Y.Z` est refusé avant le moindre effet de bord. La seconde déroule le
déploiement contre de faux `git`, `docker`, `stat` et `install`, qui notent leurs arguments dans
un journal et échouent sur la ligne qu'on leur désigne : l'ordre est le contrat (ADR `backend-04`,
« Décision », 2.3 — la migration avant le redémarrage), tout échec avant `up` remet le clone et
`deploiement.env` en l'état, et seul un `up` réussi réinstalle le déployeur. Aucune fixture de
`conftest.py` : ni base ni application ici.

`sh` est celui que `just` exige déjà sur chaque poste ; en CI, le `dash` du runner Ubuntu. La
racine est relative au répertoire du test, pour que le journal attendu s'écrive en constantes.
"""

import os
import subprocess
from pathlib import Path

import pytest

DEPLOYER = Path(__file__).resolve().parents[2] / "infra" / "deployer.sh"

TAG = "v1.2.3"
RETENU = "0123abcd"
"""Le commit sur lequel se trouve le clone avant le déploiement — celui que le faux `git` rend."""

RACINE = "racine"
DEPOT = f"{RACINE}/depot"
SECRETS = f"{RACINE}/.env"
DEPLOIEMENT = f"{RACINE}/deploiement.env"
CANDIDAT = f"{DEPLOIEMENT}.candidat"

ANCIEN = "ARPENDO_VERSION=v1.2.2\n"
"""Le `deploiement.env` du déploiement précédent, qu'un échec avant `up` doit laisser intact."""

NOUVEAU = (
    f"ARPENDO_IMAGE=ghcr.io/plecart/arpendo-api:{TAG}\n"
    f"POSTGRES_IMAGE=ghcr.io/plecart/arpendo-postgres:{TAG}\n"
    f"ARPENDO_VERSION={TAG}\n"
)


def _faux(nom: str, suite: str = "") -> str:
    """Un `nom` qui note ses arguments, échoue sur la ligne `ECHEC` et interrompt sur `INTERROMPRE`.

    L'interruption envoie SIGTERM au script, comme un `kill` pendant le déploiement.
    """
    ligne = f'"{nom} $*"'
    return (
        f'#!/bin/sh\necho {ligne} >> "$JOURNAL"\n'
        f'if [ {ligne} = "${{ECHEC-}}" ]; then exit 1; fi\n'
        f'if [ {ligne} = "${{INTERROMPRE-}}" ]; then kill -TERM "$PPID"; fi\n'
        f"{suite}"
    )


FAUX = {
    "git": _faux("git", f'case "$*" in *"rev-parse HEAD") echo {RETENU} ;; esac\n'),
    "docker": _faux("docker"),
    "stat": _faux("stat", 'echo "$DROITS"\n'),
    "install": _faux("install"),
}

STAT = f"stat -c %U:%a {SECRETS}"
COURANT = f"git -C {DEPOT} rev-parse HEAD"
FETCH = f"git -C {DEPOT} fetch --force --tags origin"
EXISTE = f"git -C {DEPOT} rev-parse --verify --quiet refs/tags/{TAG}^{{commit}}"
EXTRAIT = f"git -C {DEPOT} checkout --quiet --detach refs/tags/{TAG}"
COMPOSE = f"docker compose -f {DEPOT}/infra/compose.prod.yml --env-file {SECRETS}"
PULL = f"{COMPOSE} --env-file {CANDIDAT} pull"
BASE = f"{COMPOSE} --env-file {CANDIDAT} up --wait --wait-timeout 300 --no-recreate postgres"
MIGRATION = f"{COMPOSE} --env-file {CANDIDAT} run --rm --no-deps api alembic upgrade head"
UP = f"{COMPOSE} --env-file {DEPLOIEMENT} up --wait --wait-timeout 300"
REINSTALLE = f"install -m 755 {DEPOT}/infra/deployer.sh /usr/local/sbin/arpendo-deployer"
REMIS = f"git -C {DEPOT} checkout --quiet --detach {RETENU}"

NOMINAL = [STAT, COURANT, FETCH, EXISTE, EXTRAIT, PULL, BASE, MIGRATION, UP, REINSTALLE]
"""L'ordre du déploiement : les droits du `.env`, le commit retenu, le tag, puis pull → la base
démarrée sans être recréée → migration sans dépendances → up → le déployeur du tag réinstallé, à
l'emplacement où l'amorçage l'a posé."""


def _deployer(
    tmp_path: Path,
    *arguments: str,
    environnement: dict[str, str] | None = None,
    secrets: bool = True,
) -> tuple[subprocess.CompletedProcess[str], list[str] | None]:
    """Joue le script sur une racine temporaire ; rend son issue et le journal des faux s'il existe.

    La racine porte un clone vide, le `deploiement.env` du déploiement précédent et, sauf
    `secrets=False`, un `.env`.
    """
    binaires = tmp_path / "bin"
    binaires.mkdir()
    for nom, corps in FAUX.items():
        (binaires / nom).write_text(corps, encoding="utf-8", newline="\n")
        (binaires / nom).chmod(0o755)
    (tmp_path / DEPOT).mkdir(parents=True)
    if secrets:
        (tmp_path / SECRETS).write_text("POSTGRES_PASSWORD=factice\n", encoding="utf-8")
    (tmp_path / DEPLOIEMENT).write_text(ANCIEN, encoding="utf-8", newline="\n")
    journal = tmp_path / "journal"
    # Les arguments passent par l'environnement : sous Windows, `sh` couperait en deux, à son saut
    # de ligne, un argument reçu par la ligne de commande.
    passes = {f"ARGUMENT_{i}": argument for i, argument in enumerate(arguments)}
    fini = subprocess.run(
        ["sh", "-c", " ".join(['exec sh "$DEPLOYER"', *(f'"${nom}"' for nom in passes)])],
        cwd=tmp_path,
        env={
            **os.environ,
            **passes,
            "DEPLOYER": DEPLOYER.as_posix(),
            "PATH": f"{binaires}{os.pathsep}{os.environ['PATH']}",
            "ARPENDO_RACINE": RACINE,
            "JOURNAL": journal.as_posix(),
            "DROITS": "root:600",
            **(environnement or {}),
        },
        capture_output=True,
        text=True,
        timeout=10,
    )
    appels = journal.read_text(encoding="utf-8").splitlines() if journal.exists() else None
    return fini, appels


@pytest.mark.parametrize(
    "arguments",
    [
        pytest.param([], id="aucun-argument"),
        pytest.param([TAG, "v1.2.4"], id="deux-arguments"),
        pytest.param([""], id="vide"),
        pytest.param(["1.2.3"], id="sans-v"),
        pytest.param(["V1.2.3"], id="v-majuscule"),
        pytest.param(["v"], id="v-seul"),
        pytest.param(["v1.2"], id="deux-nombres"),
        pytest.param(["v1.2.3.4"], id="quatre-nombres"),
        pytest.param(["v1..3"], id="nombre-vide"),
        pytest.param(["v.1.2"], id="point-en-tete"),
        pytest.param(["v1.2."], id="point-en-queue"),
        pytest.param(["v1.2.3-rc.1"], id="pre-version"),
        pytest.param(["v1.2.3 "], id="espace-en-queue"),
        pytest.param([" v1.2.3"], id="espace-en-tete"),
        pytest.param(["v1.2.3;touch pwned"], id="point-virgule"),
        pytest.param(["v1.2.$(touch pwned)"], id="substitution"),
        pytest.param([f"{TAG}\nv1.2.4"], id="saut-de-ligne"),
    ],
)
def test_un_argument_qui_n_est_pas_un_tag_est_refuse_avant_tout_effet(
    tmp_path: Path, arguments: list[str]
) -> None:
    """Sortie 2, un message, aucune commande lancée, rien d'écrit — et la charge jamais évaluée.

    Le saut de ligne vise un contrôle par `grep`, qui lirait le tag ligne par ligne.
    """
    fini, appels = _deployer(tmp_path, *arguments)

    assert fini.returncode == 2, f"sortie {fini.returncode} : {fini.stderr}"
    assert fini.stderr, "le refus ne dit rien sur la sortie d'erreur"
    assert appels is None, f"commandes lancées malgré le refus : {appels}"
    assert (tmp_path / DEPLOIEMENT).read_text(encoding="utf-8") == ANCIEN
    assert not (tmp_path / CANDIDAT).exists()
    assert not (tmp_path / "pwned").exists(), "l'argument a été évalué par un shell"


@pytest.mark.parametrize(
    ("echec", "appels", "deploiement"),
    [
        pytest.param({}, NOMINAL, NOUVEAU, id="nominal"),
        pytest.param({"ECHEC": FETCH}, [*NOMINAL[:3], REMIS], ANCIEN, id="fetch-en-echec"),
        pytest.param({"ECHEC": EXISTE}, [*NOMINAL[:4], REMIS], ANCIEN, id="tag-absent"),
        pytest.param({"ECHEC": EXTRAIT}, [*NOMINAL[:5], REMIS], ANCIEN, id="extraction-en-echec"),
        pytest.param({"ECHEC": PULL}, [*NOMINAL[:6], REMIS], ANCIEN, id="pull-en-echec"),
        pytest.param({"ECHEC": BASE}, [*NOMINAL[:7], REMIS], ANCIEN, id="base-en-echec"),
        pytest.param({"ECHEC": MIGRATION}, [*NOMINAL[:8], REMIS], ANCIEN, id="migration-en-echec"),
        pytest.param(
            {"INTERROMPRE": MIGRATION}, [*NOMINAL[:8], REMIS], ANCIEN, id="interrompu-en-migration"
        ),
        pytest.param({"ECHEC": UP}, NOMINAL[:-1], NOUVEAU, id="up-en-echec"),
        pytest.param({"ECHEC": REINSTALLE}, NOMINAL, NOUVEAU, id="reinstallation-en-echec"),
    ],
)
def test_un_deploiement_migre_avant_de_redemarrer_et_ne_laisse_rien_d_un_echec_anterieur(
    tmp_path: Path, echec: dict[str, str], appels: list[str], deploiement: str
) -> None:
    """Pull, base démarrée, migration éphémère, puis `up` — et un échec avant `up` ne le lance pas.

    Avant `up`, aucun conteneur existant n'est recréé : la base n'est démarrée que si elle manque
    (premier déploiement), et la migration ne touche pas aux dépendances de l'`api`.

    Jusqu'à la migration comprise, tout échec — ou une interruption — remet le clone sur le commit
    retenu, supprime le candidat et laisse `deploiement.env` intact, sans `up`. Après, le candidat
    est devenu `deploiement.env` : un `up` en échec se rattrape en redéployant le tag précédent,
    sans migration descendante (ADR `backend-04`, « Décision », 3). Seul un `up` réussi réinstalle
    le déployeur du tag, pour le déploiement suivant : un tag dont la pile ne démarre pas ne le
    remplace pas.
    """
    fini, journal = _deployer(tmp_path, TAG, environnement=echec)

    assert (fini.returncode == 0) is (not echec), f"sortie {fini.returncode} : {fini.stderr}"
    assert journal == appels
    assert (tmp_path / DEPLOIEMENT).read_text(encoding="utf-8") == deploiement
    assert not (tmp_path / CANDIDAT).exists(), "le candidat survit au déploiement"


@pytest.mark.parametrize(
    ("secrets", "droits", "appels"),
    [
        pytest.param(False, "root:600", None, id="absent"),
        pytest.param(True, "root:644", [STAT], id="lisible-par-tous"),
        pytest.param(True, "arpendo:600", [STAT], id="pas-a-root"),
    ],
)
def test_un_env_absent_ou_mal_protege_arrete_le_deploiement_avant_git(
    tmp_path: Path, secrets: bool, droits: str, appels: list[str] | None
) -> None:
    """Les secrets vivent dans le `.env` du serveur, en `root 600` (ADR `backend-04`, « Décision »,
    5) : absent, ou ouvert à un autre que root, rien ne se lance."""
    fini, journal = _deployer(tmp_path, TAG, environnement={"DROITS": droits}, secrets=secrets)

    assert fini.returncode == 1, f"sortie {fini.returncode} : {fini.stderr}"
    assert SECRETS in fini.stderr, f"le refus ne nomme pas le `.env` : {fini.stderr}"
    assert journal == appels


def test_sans_surcharge_la_racine_est_celle_du_serveur(tmp_path: Path) -> None:
    """`/opt/arpendo`, que l'amorçage prépare — `ARPENDO_RACINE` vide ou absente y ramène."""
    fini, journal = _deployer(tmp_path, TAG, environnement={"ARPENDO_RACINE": ""})

    assert fini.returncode == 1, f"sortie {fini.returncode} : {fini.stderr}"
    assert "/opt/arpendo/.env" in fini.stderr, f"le refus ne nomme pas le `.env` : {fini.stderr}"
    assert journal is None
