"""Le script de déploiement côté serveur, `infra/deployer.sh` (#47), joué par `sh`.

La clé de déploiement ne peut rien faire d'autre que lancer ce script, en root, avec **un argument
que le client choisit** : c'est une frontière de confiance. D'où la première table — tout ce qui
n'est pas un tag `vX.Y.Z` est refusé avant le moindre effet de bord. La seconde déroule le
déploiement contre de faux `git`, `docker`, `stat` et `install`, qui notent leurs arguments dans
un journal et échouent sur la ligne qu'on leur désigne : l'ordre est le contrat (ADR `backend-04`,
« Décision », 2.3 — la migration avant le redémarrage), tout échec avant `up` remet le clone et
`deploiement.env` en l'état, et seul un `up` réussi réinstalle le déployeur. Deux autres tables
tiennent le retour arrière : un tag plus ancien que celui de `deploiement.env` se déploie sans
migration, et un `deploiement.env` illisible arrête tout avant `git` ; leurs docstrings énumèrent
leurs formes, recomptées contre la table. Aucune fixture de `conftest.py` : ni base ni application
ici.

`sh` est celui que `just` exige déjà sur chaque poste ; en CI, le `dash` du runner Ubuntu. La
racine est relative au répertoire du test, pour que le journal attendu s'écrive en constantes.
"""

import re
import subprocess
from collections.abc import Callable
from pathlib import Path
from typing import Any

import pytest
import yaml
from scripts_infra import (
    DEPLOYEUR,
    IMAGES,
    RACINE_DU_DEPOT,
    RACINE_DU_SERVEUR,
    REGISTRE,
    faux,
    jouer,
    poser_faux,
)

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


def _designe(tag: str) -> str:
    """Le `deploiement.env` qu'écrit le déploiement de `tag` : ses deux images et sa version."""
    api, base_de_donnees = (f"{REGISTRE}/{image}:{tag}" for image in IMAGES)
    return f"ARPENDO_IMAGE={api}\nPOSTGRES_IMAGE={base_de_donnees}\nARPENDO_VERSION={tag}\n"


NOUVEAU = _designe(TAG)

FAUX = {
    "git": faux("git", f'case "$*" in *"rev-parse HEAD") echo {RETENU} ;; esac\n'),
    "docker": faux("docker"),
    "stat": faux("stat", 'echo "$DROITS"\n'),
    "install": faux("install"),
}

STAT = f"stat -c %U:%a {SECRETS}"
COURANT = f"git -C {DEPOT} rev-parse HEAD"
FETCH = f"git -C {DEPOT} fetch --force --tags origin"
COMPOSE = f"docker compose -f {DEPOT}/infra/compose.prod.yml --env-file {SECRETS}"
PULL = f"{COMPOSE} --env-file {CANDIDAT} pull"
BASE = f"{COMPOSE} --env-file {CANDIDAT} up --wait --wait-timeout 300 --no-recreate postgres"
MIGRATION = f"{COMPOSE} --env-file {CANDIDAT} run --rm --no-deps api alembic upgrade head"
UP = f"{COMPOSE} --env-file {DEPLOIEMENT} up --wait --wait-timeout 300"
REINSTALLE = f"install -m 755 {DEPOT}/infra/deployer.sh {DEPLOYEUR}"
REMIS = f"git -C {DEPOT} checkout --quiet --detach {RETENU}"


def _extraction(tag: str) -> list[str]:
    """Le tag vérifié dans le clone, puis extrait en tête détachée."""
    return [
        f"git -C {DEPOT} rev-parse --verify --quiet refs/tags/{tag}^{{commit}}",
        f"git -C {DEPOT} checkout --quiet --detach refs/tags/{tag}",
    ]


EXISTE, EXTRAIT = _extraction(TAG)


def _deploiement_de(tag: str, *, migre: bool = True) -> list[str]:
    """L'ordre du déploiement de `tag` : les droits du `.env`, le commit retenu, le tag, puis pull →
    la base démarrée sans être recréée → migration sans dépendances → up → le déployeur du tag
    réinstallé, à l'emplacement où l'amorçage l'a posé. Sans `migre`, ni la base ni la migration :
    le retour arrière."""
    return [
        STAT,
        COURANT,
        FETCH,
        *_extraction(tag),
        PULL,
        *([BASE, MIGRATION] if migre else []),
        UP,
        REINSTALLE,
    ]


NOMINAL = _deploiement_de(TAG)


def _deployer(
    tmp_path: Path,
    *arguments: str,
    environnement: dict[str, str] | None = None,
    secrets: bool = True,
    precedent: str | None = ANCIEN,
) -> tuple[subprocess.CompletedProcess[str], list[str] | None]:
    """Joue le script sur une racine temporaire ; rend son issue et le journal des faux s'il existe.

    La racine porte un clone vide, sauf `secrets=False` un `.env`, et sauf `precedent=None` le
    `deploiement.env` du déploiement précédent, écrit tel quel.
    """
    poser_faux(tmp_path, FAUX)
    (tmp_path / DEPOT).mkdir(parents=True)
    if secrets:
        (tmp_path / SECRETS).write_text("POSTGRES_PASSWORD=factice\n", encoding="utf-8")
    if precedent is not None:
        (tmp_path / DEPLOIEMENT).write_text(precedent, encoding="utf-8", newline="\n")
    return jouer(
        "deployer.sh",
        tmp_path,
        arguments,
        {"ARPENDO_RACINE": RACINE, "DROITS": "root:600", **(environnement or {})},
    )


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


def _version(tag: str) -> str:
    """Un `deploiement.env` qui ne porte que la version déployée."""
    return f"ARPENDO_VERSION={tag}\n"


COMPARAISONS = [
    pytest.param(None, TAG, True, id="premier-deploiement"),
    pytest.param(_version(TAG), TAG, True, id="egal"),
    pytest.param(_version("v1.2.2"), TAG, True, id="plus-recent"),
    pytest.param(_version("v1.9.9"), "v2.0.0", True, id="plus-recent-par-le-majeur"),
    pytest.param(_version("v1.9.0"), "v1.10.0", True, id="plus-recent-en-nombres"),
    pytest.param(_version("v1.2.4"), TAG, False, id="plus-ancien-par-le-correctif"),
    pytest.param(_version("v1.3.0"), TAG, False, id="plus-ancien-par-le-mineur"),
    pytest.param(_version("v2.0.0"), "v1.9.9", False, id="plus-ancien-par-le-majeur"),
    pytest.param(_version("v10.0.0"), "v2.0.0", False, id="plus-ancien-en-nombres"),
]


@pytest.mark.parametrize(("precedent", "tag", "migre"), COMPARAISONS)
def test_un_tag_plus_ancien_que_le_tag_deploye_se_deploie_sans_migration(
    tmp_path: Path, precedent: str | None, tag: str, migre: bool
) -> None:
    """Le retour arrière redéploie un tag plus ancien que celui de `deploiement.env` : sa migration
    sortirait en erreur sur une révision qu'il ne connaît pas, et le tag ne se redéploierait jamais.
    Il saute la base et la migration — sans migration descendante, « étendre, puis contracter »
    garantissant que N − 1 tourne sur le schéma N (ADR `backend-04`, « Décision », 3) —, et le dit.
    Tout autre tag migre. La comparaison se fait nombre par nombre, jamais caractère par caractère.

    - `premier-deploiement` — pas de `deploiement.env` : migre.
    - `egal` — v1.2.3 sur v1.2.3, un redéploiement : migre, sans effet.
    - `plus-recent` — v1.2.3 sur v1.2.2 : migre.
    - `plus-recent-par-le-majeur` — v2.0.0 sur v1.9.9 : migre ; la suite ne compte plus.
    - `plus-recent-en-nombres` — v1.10.0 sur v1.9.0 : migre ; en caractères, il serait plus ancien.
    - `plus-ancien-par-le-correctif` — v1.2.3 sur v1.2.4 : saute.
    - `plus-ancien-par-le-mineur` — v1.2.3 sur v1.3.0 : saute.
    - `plus-ancien-par-le-majeur` — v1.9.9 sur v2.0.0 : saute.
    - `plus-ancien-en-nombres` — v2.0.0 sur v10.0.0 : saute ; en caractères, il serait plus récent.
    """
    fini, journal = _deployer(tmp_path, tag, precedent=precedent)

    assert fini.returncode == 0, f"sortie {fini.returncode} : {fini.stderr}"
    assert journal == _deploiement_de(tag, migre=migre)
    assert ("sans migration" in fini.stdout) is not migre, f"journal du script : {fini.stdout}"
    assert (tmp_path / DEPLOIEMENT).read_text(encoding="utf-8") == _designe(tag)


ILLISIBLES = [
    pytest.param("", id="fichier-vide"),
    pytest.param(f"ARPENDO_IMAGE={REGISTRE}/{IMAGES[0]}:v1.2.2\n", id="ligne-absente"),
    pytest.param(ANCIEN * 2, id="ligne-en-double"),
    pytest.param(f"{ANCIEN}ARPENDO_VERSION=\n", id="ligne-en-double-vide-en-second"),
    pytest.param("ARPENDO_VERSION=\n", id="valeur-vide"),
    pytest.param("ARPENDO_VERSION=1.2.2\n", id="valeur-qui-n-est-pas-un-tag"),
    pytest.param("ARPENDO_VERSION=v1.2.$(touch pwned)\n", id="substitution"),
]


@pytest.mark.parametrize("precedent", ILLISIBLES)
def test_un_deploiement_env_illisible_arrete_le_deploiement_avant_git(
    tmp_path: Path, precedent: str
) -> None:
    """`deploiement.env` est écrit par le déployeur lui-même : une ligne `ARPENDO_VERSION=` qui ne
    se lit plus est une anomalie, pas un retour arrière. Sortie 1 avant tout effet, le fichier
    intact — lu ligne à ligne, jamais sourcé.

    - `fichier-vide` — aucune ligne.
    - `ligne-absente` — d'autres clés, pas `ARPENDO_VERSION`.
    - `ligne-en-double` — deux lignes, la même version.
    - `ligne-en-double-vide-en-second` — une version, puis une ligne vide de valeur.
    - `valeur-vide` — `ARPENDO_VERSION=` sans tag.
    - `valeur-qui-n-est-pas-un-tag` — un tag sans `v`.
    - `substitution` — une charge qu'un fichier sourcé exécuterait.
    """
    fini, journal = _deployer(tmp_path, TAG, precedent=precedent)

    assert fini.returncode == 1, f"sortie {fini.returncode} : {fini.stderr}"
    assert DEPLOIEMENT in fini.stderr, f"le refus ne nomme pas `deploiement.env` : {fini.stderr}"
    assert journal == [STAT]
    assert (tmp_path / DEPLOIEMENT).read_text(encoding="utf-8") == precedent
    assert not (tmp_path / "pwned").exists(), "`deploiement.env` a été évalué par un shell"


@pytest.mark.parametrize(
    ("test", "table"),
    [
        pytest.param(
            test_un_tag_plus_ancien_que_le_tag_deploye_se_deploie_sans_migration,
            COMPARAISONS,
            id="comparaisons",
        ),
        pytest.param(
            test_un_deploiement_env_illisible_arrete_le_deploiement_avant_git,
            ILLISIBLES,
            id="illisibles",
        ),
    ],
)
def test_le_denombrement_des_formes_est_celui_de_leur_table(
    test: Callable[..., None], table: list[Any]
) -> None:
    """La docstring d'un test paramétré énumère ses formes, une ligne par forme : elle est recomptée
    contre la table — une forme ajoutée sans être dite, une table vidée, rougit ici."""
    dites = re.findall(r"^\s*- `([^`]+)` — ", test.__doc__ or "", re.M)
    assert dites == [forme.id for forme in table], f"formes dites : {dites}"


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
    assert f"{RACINE_DU_SERVEUR}/.env" in fini.stderr, (
        f"le refus ne nomme pas le `.env` : {fini.stderr}"
    )
    assert journal is None


def test_le_deployeur_designe_les_images_que_la_ci_publie_et_que_deploy_reetiquette() -> None:
    """Un registre et deux noms d'images, écrits dans trois fichiers : `ci.yml` les pousse sous
    l'empreinte du commit, `deploy.yml` les réétiquette au tag, et le déployeur les désigne dans
    `deploiement.env` — ce que tient `NOUVEAU`. Un nom qui diverge ferait échouer le déploiement au
    réétiquetage ou au `pull`, jamais à la relecture."""
    workflows = RACINE_DU_DEPOT / ".github" / "workflows"
    ci = yaml.safe_load((workflows / "ci.yml").read_text(encoding="utf-8"))
    deploy = yaml.safe_load((workflows / "deploy.yml").read_text(encoding="utf-8"))
    job = deploy["jobs"]["deploy"]

    assert ci["env"]["REGISTRE"] == job["env"]["REGISTRE"] == REGISTRE, (
        f"registres : ci.yml {ci['env']['REGISTRE']}, deploy.yml {job['env']['REGISTRE']}"
    )
    publiees = tuple(ci["env"][cle].partition(":")[0] for cle in ("IMAGE_API", "IMAGE_POSTGRES"))
    assert publiees == IMAGES, f"ci.yml publie {publiees}, le déployeur désigne {IMAGES}"
    reetiquetages = [e["run"] for e in job["steps"] if "imagetools create" in e.get("run", "")]
    assert len(reetiquetages) == 1, f"{len(reetiquetages)} pas de réétiquetage, un seul attendu"
    assert f"for image in {' '.join(IMAGES)}; do" in reetiquetages[0], (
        f"deploy.yml ne réétiquette pas {IMAGES} : {reetiquetages[0]}"
    )
