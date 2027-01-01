"""Le script de déploiement côté serveur, `infra/deployer.sh` (#47), joué par `sh`.

La clé de déploiement ne peut rien faire d'autre que lancer ce script, en root, avec **un argument
que le client choisit** : c'est une frontière de confiance. D'où la première table — tout ce qui
n'est pas un tag `vX.Y.Z` est refusé avant le moindre effet de bord. La seconde déroule le
déploiement contre de faux `git`, `docker`, `stat` et `install`, qui notent leurs arguments dans
un journal et échouent sur la ligne qu'on leur désigne : l'ordre est le contrat (ADR `backend-04`,
« Décision », 2.3 — la migration avant le redémarrage), tout échec avant `up` remet le clone et
`deploiement.env` en l'état, et seule une pile à jour, `Caddyfile` compris, réinstalle le
déployeur, puis retire les vieilles images. Deux autres tables tiennent le retour arrière : un tag
plus ancien que le plus haut tag migré, celui de `migration.env`, se déploie sans migration, et un
`migration.env` illisible arrête tout avant `git`. Une autre tient la garde des archives : aucune
base neuve sur l'archive d'une autre. Une dernière tient le `Caddyfile` que voit le conteneur de
`caddy`. Les docstrings énumèrent leurs formes, recomptées contre la table. Aucune
fixture de `conftest.py` : ni base ni application ici.

Les invariants de protocole de `.github/workflows/deploy.yml` sont gardés ici aussi : le retrait de
la règle du 22 après tout échec, les mêmes arguments à l'ajout et au retrait, la garde de la
référence, les trois secrets. Chacun s'éprouve sur une forme fautive construite en mémoire, le
fichier jamais affaibli.

`sh` est celui que `just` exige déjà sur chaque poste ; en CI, le `dash` du runner Ubuntu. Le cas
`interrompu-en-migration` ne discrimine que sous `dash` : sous un `sh` qui est `bash`, le piège
`EXIT` court aussi à la mort par un signal, et le retrait du piège des signaux reste vert (mesuré le
22 décembre 2026). La racine est relative au répertoire du test, pour que le journal attendu
s'écrive en constantes.
"""

import json
import os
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
MIGRE = f"{RACINE}/migration.env"
CADDYFILE = f"{DEPOT}/infra/Caddyfile"
CADDYFILE_VU = "caddyfile-vu"
"""Le `Caddyfile` que voit le conteneur : ce que le faux `docker` rend à `exec`. Absent, `exec`
échoue avec une ligne d'erreur, comme sur un conteneur qui manque ou qui redémarre."""

CONFIGURATION = "arpendo.fr {\n}\n"
"""Le contenu du `Caddyfile` du tag, dans le clone."""


def _version(tag: str) -> str:
    """Un `deploiement.env` qui ne porte que la version déployée."""
    return f"ARPENDO_VERSION={tag}\n"


def _migre(tag: str) -> str:
    """Le `migration.env` dont `tag` est le plus haut tag migré."""
    return f"ARPENDO_MIGRE={tag}\n"


ANCIEN = _version("v1.2.2")
"""Le `deploiement.env` du déploiement précédent, qu'un échec avant `up` doit laisser intact."""

ANCIEN_MIGRE = _migre("v1.2.2")
"""Le `migration.env` du déploiement précédent, qu'un échec de la migration doit laisser intact."""


def _designe(tag: str) -> str:
    """Le `deploiement.env` qu'écrit le déploiement de `tag` : ses deux images et sa version."""
    api, base_de_donnees = (f"{REGISTRE}/{image}:{tag}" for image in IMAGES)
    return f"ARPENDO_IMAGE={api}\nPOSTGRES_IMAGE={base_de_donnees}\nARPENDO_VERSION={tag}\n"


NOUVEAU = _designe(TAG)

FAUX = {
    "git": faux("git", f'case "$*" in *"rev-parse HEAD") echo {RETENU} ;; esac\n'),
    "docker": faux("docker", f'case "$*" in *" exec "*) cat {CADDYFILE_VU} ;; esac\n'),
    "stat": faux("stat", 'echo "$DROITS"\n'),
    "install": faux("install"),
}

STAT = f"stat -c %U:%a {SECRETS}"
COURANT = f"git -C {DEPOT} rev-parse HEAD"
FETCH = f"git -C {DEPOT} fetch --force --tags origin"
COMPOSE = f"docker compose -f {DEPOT}/infra/compose.prod.yml --env-file {SECRETS}"
PULL = f"{COMPOSE} --env-file {CANDIDAT} pull"
GARDE_ARCHIVES = (
    '[ -s "$PGDATA/PG_VERSION" ] || { echo "aucune base en place, archive :" >&2;'
    " archives=$(wal-g backup-list);"
    ' case $archives in *base_*) echo "$archives" >&2; exit 1 ;; esac; }'
)
"""Ce que la garde des archives joue dans l'image `postgres` : sortie 1 quand aucune base n'est en
place et que l'archive porte une sauvegarde, ou ne se lit pas."""
GARDE = (
    f"{COMPOSE} --env-file {CANDIDAT} run --rm --no-deps --entrypoint sh postgres"
    f" -ec {GARDE_ARCHIVES}"
)
BASE = f"{COMPOSE} --env-file {CANDIDAT} up --wait --wait-timeout 300 --no-recreate postgres"
MIGRATION = f"{COMPOSE} --env-file {CANDIDAT} run --rm --no-deps api alembic upgrade head"
UP = f"{COMPOSE} --env-file {DEPLOIEMENT} up --wait --wait-timeout 300"
LIT_CADDYFILE = f"{COMPOSE} --env-file {DEPLOIEMENT} exec -T caddy cat /etc/caddy/Caddyfile"
RECREE_CADDY = f"{COMPOSE} --env-file {DEPLOIEMENT} up --detach --no-deps --force-recreate caddy"
REINSTALLE = f"install -m 755 {DEPOT}/infra/deployer.sh {DEPLOYEUR}"
RETIRE_LES_IMAGES = "docker image prune --all --force --filter until=336h"
REMIS = f"git -C {DEPOT} checkout --quiet --detach {RETENU}"


def _extraction(tag: str) -> list[str]:
    """Le tag vérifié dans le clone, puis extrait en tête détachée."""
    return [
        f"git -C {DEPOT} rev-parse --verify --quiet refs/tags/{tag}^{{commit}}",
        f"git -C {DEPOT} checkout --quiet --detach refs/tags/{tag}",
    ]


EXISTE, EXTRAIT = _extraction(TAG)


def _deploiement_de(tag: str, *, migre: bool = True, caddy_recree: bool = False) -> list[str]:
    """L'ordre du déploiement de `tag` : les droits du `.env`, le commit retenu, le tag, puis pull →
    la garde des archives → la base démarrée sans être recréée → migration sans dépendances → le
    `Caddyfile` que voit le conteneur relu → up → le déployeur du tag réinstallé, à l'emplacement
    où l'amorçage l'a posé → les vieilles images retirées. Sans `migre`, ni la base ni la
    migration : le retour arrière. Avec `caddy_recree`, `caddy` seul est recréé après la relecture,
    sans attendre sa santé."""
    return [
        STAT,
        COURANT,
        FETCH,
        *_extraction(tag),
        PULL,
        GARDE,
        *([BASE, MIGRATION] if migre else []),
        LIT_CADDYFILE,
        *([RECREE_CADDY] if caddy_recree else []),
        UP,
        REINSTALLE,
        RETIRE_LES_IMAGES,
    ]


NOMINAL = _deploiement_de(TAG)


def _deployer(
    tmp_path: Path,
    *arguments: str,
    environnement: dict[str, str] | None = None,
    secrets: bool = True,
    precedent: str | None = ANCIEN,
    migration: str | None = ANCIEN_MIGRE,
    caddyfile_vu: str | None = CONFIGURATION,
) -> tuple[subprocess.CompletedProcess[str], list[str] | None]:
    """Joue le script sur une racine temporaire ; rend son issue et le journal des faux s'il existe.

    La racine porte un clone réduit à son `Caddyfile`, sauf `secrets=False` un `.env`, et — écrits
    tels quels, sauf `None` — le `deploiement.env` du déploiement précédent et le `migration.env` de
    la base. `caddyfile_vu` est le `Caddyfile` que voit le conteneur, `None` s'il ne se lit pas.
    """
    poser_faux(tmp_path, FAUX)
    (tmp_path / CADDYFILE).parent.mkdir(parents=True)
    (tmp_path / CADDYFILE).write_text(CONFIGURATION, encoding="utf-8", newline="\n")
    if caddyfile_vu is not None:
        (tmp_path / CADDYFILE_VU).write_text(caddyfile_vu, encoding="utf-8", newline="\n")
    if secrets:
        (tmp_path / SECRETS).write_text("POSTGRES_PASSWORD=factice\n", encoding="utf-8")
    if precedent is not None:
        (tmp_path / DEPLOIEMENT).write_text(precedent, encoding="utf-8", newline="\n")
    if migration is not None:
        (tmp_path / MIGRE).write_text(migration, encoding="utf-8", newline="\n")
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


APRES = _migre(TAG)
"""Le `migration.env` d'une migration de `TAG` réussie."""


@pytest.mark.parametrize(
    ("echec", "appels", "deploiement", "migration"),
    [
        pytest.param({}, NOMINAL, NOUVEAU, APRES, id="nominal"),
        pytest.param(
            {"ECHEC": FETCH}, [*NOMINAL[:3], REMIS], ANCIEN, ANCIEN_MIGRE, id="fetch-en-echec"
        ),
        pytest.param(
            {"ECHEC": EXISTE}, [*NOMINAL[:4], REMIS], ANCIEN, ANCIEN_MIGRE, id="tag-absent"
        ),
        pytest.param(
            {"ECHEC": EXTRAIT},
            [*NOMINAL[:5], REMIS],
            ANCIEN,
            ANCIEN_MIGRE,
            id="extraction-en-echec",
        ),
        pytest.param(
            {"ECHEC": PULL}, [*NOMINAL[:6], REMIS], ANCIEN, ANCIEN_MIGRE, id="pull-en-echec"
        ),
        pytest.param(
            {"ECHEC": GARDE}, [*NOMINAL[:7], REMIS], ANCIEN, ANCIEN_MIGRE, id="archives-sans-base"
        ),
        pytest.param(
            {"ECHEC": BASE}, [*NOMINAL[:8], REMIS], ANCIEN, ANCIEN_MIGRE, id="base-en-echec"
        ),
        pytest.param(
            {"ECHEC": MIGRATION},
            [*NOMINAL[:9], REMIS],
            ANCIEN,
            ANCIEN_MIGRE,
            id="migration-en-echec",
        ),
        pytest.param(
            {"INTERROMPRE": MIGRATION},
            [*NOMINAL[:9], REMIS],
            ANCIEN,
            ANCIEN_MIGRE,
            id="interrompu-en-migration",
        ),
        pytest.param({"ECHEC": UP}, NOMINAL[:-2], NOUVEAU, APRES, id="up-en-echec"),
        pytest.param(
            {"ECHEC": REINSTALLE}, NOMINAL[:-1], NOUVEAU, APRES, id="reinstallation-en-echec"
        ),
    ],
)
def test_un_deploiement_migre_avant_de_redemarrer_et_ne_laisse_rien_d_un_echec_anterieur(
    tmp_path: Path, echec: dict[str, str], appels: list[str], deploiement: str, migration: str
) -> None:
    """Pull, garde des archives, base démarrée, migration éphémère, puis `up` — et un échec avant
    `up` ne le lance pas.

    Avant `up`, aucun conteneur existant n'est recréé : la base n'est démarrée que si elle manque
    (premier déploiement), et la migration ne touche pas aux dépendances de l'`api`.

    Jusqu'à la migration comprise, tout échec — ou une interruption — remet le clone sur le commit
    retenu, supprime le candidat et laisse `deploiement.env` intact, sans `up`. Après, le candidat
    est devenu `deploiement.env` : un `up` en échec se rattrape en redéployant le tag précédent,
    sans migration descendante (ADR `backend-04`, « Décision », 3). Un `up` en échec ne réinstalle
    pas le déployeur du tag : un tag dont la pile ne démarre pas ne le remplace pas. Et aucun échec
    ne retire d'image : le rattrapage peut en avoir besoin.

    `migration.env` ne change qu'après une migration réussie — `up` en échec compris : la base est
    alors au schéma du tag, et le rattrapage doit le savoir.
    """
    fini, journal = _deployer(tmp_path, TAG, environnement=echec)

    assert (fini.returncode == 0) is (not echec), f"sortie {fini.returncode} : {fini.stderr}"
    assert journal == appels
    assert (tmp_path / DEPLOIEMENT).read_text(encoding="utf-8") == deploiement
    assert (tmp_path / MIGRE).read_text(encoding="utf-8") == migration
    survivants = [c for c in (CANDIDAT, f"{MIGRE}.candidat") if (tmp_path / c).exists()]
    assert not survivants, f"candidats qui survivent au déploiement : {survivants}"


SAUVEGARDE = "echo base_000000010000000000000002"
ARCHIVES = [
    pytest.param("17", SAUVEGARDE, 0, id="base-en-place"),
    pytest.param(None, "true", 0, id="premier-deploiement"),
    pytest.param(None, SAUVEGARDE, 1, id="base-a-restaurer"),
    pytest.param("", SAUVEGARDE, 1, id="base-tronquee"),
    pytest.param(None, "exit 1", 1, id="archive-injoignable"),
]


@pytest.mark.parametrize(("base", "wal_g", "sortie"), ARCHIVES)
def test_une_base_neuve_ne_nait_jamais_sur_l_archive_d_une_autre(
    tmp_path: Path, base: str | None, wal_g: str, sortie: int
) -> None:
    """Une base neuve repart à la timeline 1 : elle écraserait sans erreur les sauvegardes de même
    nom (#48). Le script de la garde est joué tel que `docker` le reçoit ; `wal-g backup-list` sort
    en 0 sans rien rendre sur une archive vide, en 1 sur une archive injoignable (v3.0.10).

    - `base-en-place` — acceptée sans lire l'archive.
    - `premier-deploiement` — ni base ni sauvegarde : acceptée.
    - `base-a-restaurer` — aucune base, une sauvegarde : refusée.
    - `base-tronquee` — un `PG_VERSION` vide ne vaut pas une base : refusée.
    - `archive-injoignable` — dans le doute, refusée.
    """
    poser_faux(tmp_path, {"wal-g": f"#!/bin/sh\n{wal_g}\n"})
    if base is not None:
        (tmp_path / "PG_VERSION").write_text(base, encoding="utf-8")

    fini = subprocess.run(
        ["sh", "-ec", GARDE_ARCHIVES],
        env={
            **os.environ,
            "PGDATA": tmp_path.as_posix(),
            "PATH": f"{tmp_path / 'bin'}{os.pathsep}{os.environ['PATH']}",
        },
        check=False,
    )

    assert fini.returncode == sortie


def test_une_base_a_restaurer_arrete_le_deploiement_et_dit_quoi_faire(tmp_path: Path) -> None:
    """Le refus renvoie à la restauration : c'est un jour de sinistre qu'il se lit."""
    fini, _ = _deployer(tmp_path, TAG, environnement={"ECHEC": GARDE}, migration=None)

    assert fini.returncode == 1
    assert "Restaurer la base" in fini.stderr and "Reconstruire la VM" in fini.stderr


def test_des_images_qui_ne_se_retirent_pas_laissent_le_deploiement_reussi(tmp_path: Path) -> None:
    """La pile sert déjà le tag : l'échec du ménage se dit, sans faire échouer le déploiement."""
    fini, journal = _deployer(tmp_path, TAG, environnement={"ECHEC": RETIRE_LES_IMAGES})

    assert fini.returncode == 0, f"sortie {fini.returncode} : {fini.stderr}"
    assert journal == NOMINAL
    assert "images" in fini.stderr, f"l'échec du ménage n'est pas dit : {fini.stderr}"


AUTRE = "arpendo.com {\n}\n"
"""Un `Caddyfile` d'un autre contenu que celui du tag."""

CADDYFILES = [
    pytest.param(CONFIGURATION, ANCIEN_MIGRE, None, id="identique"),
    pytest.param(AUTRE, ANCIEN_MIGRE, None, id="contenu-change"),
    pytest.param(CONFIGURATION.rstrip("\n"), ANCIEN_MIGRE, None, id="saut-de-ligne-final"),
    pytest.param(None, ANCIEN_MIGRE, None, id="illisible"),
    pytest.param(None, None, None, id="premier-deploiement"),
    pytest.param(AUTRE, _migre("v1.2.4"), None, id="retour-arriere"),
    pytest.param(None, _migre("v1.2.4"), None, id="retour-arriere-illisible"),
    pytest.param(AUTRE, ANCIEN_MIGRE, RECREE_CADDY, id="recreation-en-echec"),
]


@pytest.mark.parametrize(("vu", "migration", "echec"), CADDYFILES)
def test_caddy_est_recree_avant_up_quand_son_conteneur_ne_voit_pas_le_caddyfile_du_tag(
    tmp_path: Path, vu: str | None, migration: str | None, echec: str | None
) -> None:
    """Le `Caddyfile` est monté en fichier seul : `git checkout` le remplace par un nouvel inode, le
    conteneur garde l'ancien, et `up` ne voit rien à recréer. Le script compare donc, avant `up`, ce
    que voit le conteneur au fichier du clone : autre ou illisible, il recrée `caddy` seul et le
    dit. Après `up`, ce serait trop tard : un `caddy` malsain le ferait échouer, et le retour
    arrière avec lui. Recréé, et non retiré : si `up` échoue sur la base, `caddy` sert encore.
    L'erreur d'une lecture impossible ne s'affiche pas : elle est attendue au premier déploiement.

    - `identique` — `caddy` n'est pas touché.
    - `contenu-change` — recréé ; aussi le cas d'un `caddy` en marche mais malsain.
    - `saut-de-ligne-final` — recréé : une différence que `$(…)` seul effacerait.
    - `illisible` — `exec` échoue, `caddy` redémarrant en boucle par exemple : recréé.
    - `premier-deploiement` — aucun conteneur, `exec` échoue : créé.
    - `retour-arriere` — recréé, sans migration : le tag précédent rapporte son `Caddyfile`.
    - `retour-arriere-illisible` — le même, `caddy` redémarrant en boucle.
    - `recreation-en-echec` — sortie 1, `caddy` nommé, ni `up` ni réinstallation du déployeur.
    """
    fini, journal = _deployer(
        tmp_path,
        TAG,
        environnement={"ECHEC": echec} if echec else None,
        migration=migration,
        caddyfile_vu=vu,
    )

    recree = vu != CONFIGURATION
    appels = _deploiement_de(TAG, migre=migration in (None, ANCIEN_MIGRE), caddy_recree=recree)
    assert journal == (appels[: appels.index(echec) + 1] if echec else appels)
    assert fini.returncode == (1 if echec else 0), f"sortie {fini.returncode} : {fini.stderr}"
    assert ("Caddyfile" in fini.stdout) is recree, fini.stdout
    assert ("caddy" in fini.stderr) is (echec is not None), fini.stderr


COMPARAISONS = [
    pytest.param(None, None, TAG, True, TAG, id="premier-deploiement"),
    pytest.param(TAG, TAG, TAG, True, TAG, id="egal"),
    pytest.param("v1.2.2", "v1.2.2", TAG, True, TAG, id="plus-recent-par-le-correctif"),
    pytest.param("v1.1.9", "v1.1.9", TAG, True, TAG, id="plus-recent-par-le-mineur"),
    pytest.param("v1.9.9", "v1.9.9", "v2.0.0", True, "v2.0.0", id="plus-recent-par-le-majeur"),
    pytest.param("v1.9.0", "v1.9.0", "v1.10.0", True, "v1.10.0", id="plus-recent-en-nombres"),
    pytest.param("v1.2.4", "v1.2.4", TAG, False, "v1.2.4", id="plus-ancien-par-le-correctif"),
    pytest.param("v1.3.0", "v1.3.0", TAG, False, "v1.3.0", id="plus-ancien-par-le-mineur"),
    pytest.param("v2.0.0", "v2.0.0", "v1.9.9", False, "v2.0.0", id="plus-ancien-par-le-majeur"),
    pytest.param("v10.0.0", "v10.0.0", "v2.0.0", False, "v10.0.0", id="plus-ancien-en-nombres"),
    pytest.param(TAG, "v1.2.4", TAG, False, "v1.2.4", id="meme-tag-apres-un-retour-arriere"),
    pytest.param(
        "v1.1.0", "v1.3.0", "v1.2.0", False, "v1.3.0", id="tag-intermediaire-apres-deux-retours"
    ),
    pytest.param(TAG, "v1.2.4", "v1.2.4", True, "v1.2.4", id="retour-en-avant"),
]


@pytest.mark.parametrize(("deploye", "migre", "tag", "migre_ici", "migre_apres"), COMPARAISONS)
def test_un_tag_plus_ancien_que_le_plus_haut_tag_migre_se_deploie_sans_migration(
    tmp_path: Path,
    deploye: str | None,
    migre: str | None,
    tag: str,
    migre_ici: bool,
    migre_apres: str,
) -> None:
    """Le retour arrière redéploie un tag plus ancien que le plus haut tag migré, celui de
    `migration.env` : sa migration sortirait en erreur sur une révision qu'il ne connaît pas, et le
    tag ne se redéploierait jamais. Il saute la base et la migration — sans migration descendante,
    « étendre, puis contracter » garantissant que N − 1 tourne sur le schéma N (ADR `backend-04`,
    « Décision », 3) —, et le dit. Tout autre tag migre, puis devient le plus haut tag migré. La
    comparaison se fait nombre par nombre, jamais caractère par caractère, et jamais contre le
    dernier tag déployé : après un retour arrière, celui-ci est en retard sur la base.

    Chaque forme : dernier tag déployé, plus haut tag migré, tag demandé → issue.

    - `premier-deploiement` — aucun, aucun, v1.2.3 : migre.
    - `egal` — v1.2.3, v1.2.3, v1.2.3, un redéploiement : migre, sans effet.
    - `plus-recent-par-le-correctif` — v1.2.2, v1.2.2, v1.2.3 : migre.
    - `plus-recent-par-le-mineur` — v1.1.9, v1.1.9, v1.2.3 : migre ; la suite ne compte plus.
    - `plus-recent-par-le-majeur` — v1.9.9, v1.9.9, v2.0.0 : migre.
    - `plus-recent-en-nombres` — v1.9.0, v1.9.0, v1.10.0 : migre ; en caractères, plus ancien.
    - `plus-ancien-par-le-correctif` — v1.2.4, v1.2.4, v1.2.3, le retour arrière : saute.
    - `plus-ancien-par-le-mineur` — v1.3.0, v1.3.0, v1.2.3 : saute.
    - `plus-ancien-par-le-majeur` — v2.0.0, v2.0.0, v1.9.9 : saute.
    - `plus-ancien-en-nombres` — v10.0.0, v10.0.0, v2.0.0 : saute ; en caractères, plus récent.
    - `meme-tag-apres-un-retour-arriere` — v1.2.3, v1.2.4, v1.2.3 : saute.
    - `tag-intermediaire-apres-deux-retours` — v1.1.0, v1.3.0, v1.2.0 : saute.
    - `retour-en-avant` — v1.2.3, v1.2.4, v1.2.4 : migre, sans effet.
    """
    fini, journal = _deployer(
        tmp_path,
        tag,
        precedent=_version(deploye) if deploye else None,
        migration=_migre(migre) if migre else None,
    )

    assert fini.returncode == 0, f"sortie {fini.returncode} : {fini.stderr}"
    assert journal == _deploiement_de(tag, migre=migre_ici)
    assert ("sans migration" in fini.stdout) is not migre_ici, f"journal du script : {fini.stdout}"
    assert (tmp_path / DEPLOIEMENT).read_text(encoding="utf-8") == _designe(tag)
    assert (tmp_path / MIGRE).read_text(encoding="utf-8") == _migre(migre_apres)


ILLISIBLES = [
    pytest.param("", id="fichier-vide"),
    pytest.param(ANCIEN, id="ligne-absente"),
    pytest.param(ANCIEN_MIGRE * 2, id="ligne-en-double"),
    pytest.param(f"{ANCIEN_MIGRE}ARPENDO_MIGRE=\n", id="ligne-en-double-vide-en-second"),
    pytest.param("ARPENDO_MIGRE=\n", id="valeur-vide"),
    pytest.param("ARPENDO_MIGRE=1.2.2\n", id="valeur-qui-n-est-pas-un-tag"),
    pytest.param("ARPENDO_MIGRE=v1.2.$(touch pwned)\n", id="substitution"),
]


@pytest.mark.parametrize("migration", ILLISIBLES)
def test_un_migration_env_illisible_arrete_le_deploiement_avant_git(
    tmp_path: Path, migration: str
) -> None:
    """`migration.env` est écrit par le déployeur lui-même : une ligne `ARPENDO_MIGRE=` qui ne se
    lit plus est une anomalie, pas un retour arrière. Sortie 1 avant tout effet, les fichiers
    intacts — lu ligne à ligne, jamais sourcé.

    - `fichier-vide` — aucune ligne.
    - `ligne-absente` — une autre clé, pas `ARPENDO_MIGRE`.
    - `ligne-en-double` — deux lignes, le même tag.
    - `ligne-en-double-vide-en-second` — un tag, puis une ligne vide de valeur.
    - `valeur-vide` — `ARPENDO_MIGRE=` sans tag.
    - `valeur-qui-n-est-pas-un-tag` — un tag sans `v`.
    - `substitution` — une charge qu'un fichier sourcé exécuterait.
    """
    fini, journal = _deployer(tmp_path, TAG, migration=migration)

    assert fini.returncode == 1, f"sortie {fini.returncode} : {fini.stderr}"
    assert MIGRE in fini.stderr, f"le refus ne nomme pas `migration.env` : {fini.stderr}"
    assert journal == [STAT]
    assert (tmp_path / MIGRE).read_text(encoding="utf-8") == migration
    assert (tmp_path / DEPLOIEMENT).read_text(encoding="utf-8") == ANCIEN
    assert not (tmp_path / "pwned").exists(), "`migration.env` a été évalué par un shell"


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


def _workflow(nom: str) -> dict[str, Any]:
    """Un workflow de `.github/workflows/`, tel que `yaml.safe_load` le rend — chargé à neuf."""
    workflow: dict[str, Any] = yaml.safe_load(
        (RACINE_DU_DEPOT / ".github" / "workflows" / nom).read_text(encoding="utf-8")
    )
    return workflow


def test_le_deployeur_designe_les_images_que_la_ci_publie_et_que_deploy_reetiquette() -> None:
    """Un registre et deux noms d'images, écrits dans trois fichiers : `ci.yml` les pousse sous
    l'empreinte du commit, `deploy.yml` les réétiquette au tag, et le déployeur les désigne dans
    `deploiement.env` — ce que tient `NOUVEAU`. Un nom qui diverge ferait échouer le déploiement au
    réétiquetage ou au `pull`, jamais à la relecture."""
    ci = _workflow("ci.yml")
    job = _workflow("deploy.yml")["jobs"]["deploy"]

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


REGLE_DU_RUNNER = '$REGLE_22 --source-ips "$SOURCE_22" "$PARE_FEU"'
"""Les arguments de la règle du 22, les mêmes à l'ajout et au retrait : `delete-rule` ne retire que
la règle égale en tout point (commentaire de `REGLE_22`, `deploy.yml`)."""

SECRETS_DU_WORKFLOW = {"DEPLOY_SSH_KEY", "HCLOUD_TOKEN", "DEPLOY_KNOWN_HOSTS"}
"""Les trois secrets d'Actions du déploiement, et eux seuls (ADR `backend-04`, « Décision », 5)."""

TAG_DE_VERSION = r"^v[0-9]+\.[0-9]+\.[0-9]+$"
"""Le motif que le premier pas de `deploy.yml` exige de la référence — celui du déployeur."""


def _pas_lancant(workflow: dict[str, Any], commande: str) -> list[dict[str, Any]]:
    """Les pas du job `deploy` dont le script commence par `commande`."""
    pas: list[dict[str, Any]] = workflow["jobs"]["deploy"]["steps"]
    return [un_pas for un_pas in pas if str(un_pas.get("run", "")).startswith(commande)]


def _ouverture(workflow: dict[str, Any]) -> dict[str, Any]:
    """Le pas qui ajoute la règle du 22."""
    return _pas_lancant(workflow, "hcloud firewall add-rule ")[0]


def _retrait(workflow: dict[str, Any]) -> dict[str, Any]:
    """Le pas qui retire la règle du 22."""
    return _pas_lancant(workflow, "hcloud firewall delete-rule ")[0]


def _premier_pas(workflow: dict[str, Any]) -> dict[str, Any]:
    """Le premier pas du job `deploy`, celui qui garde la référence."""
    premier: dict[str, Any] = workflow["jobs"]["deploy"]["steps"][0]
    return premier


def _protocole_rompu(workflow: dict[str, Any]) -> set[str]:
    """Les invariants de protocole que rompt `workflow` — aucun pour `deploy.yml` tel qu'il est.

    - `regle` — un seul ajout et un seul retrait de la règle du 22, aux mêmes arguments ;
    - `ouverture` — le pas d'ajout porte un `id` ;
    - `retrait` — le pas de retrait court `always()`, conditionné sur cet `id` ;
    - `reference` — le premier pas exige un tag `vX.Y.Z` ;
    - `secrets` — les trois secrets du déploiement, et eux seuls.
    """
    ajouts = _pas_lancant(workflow, "hcloud firewall add-rule ")
    retraits = _pas_lancant(workflow, "hcloud firewall delete-rule ")
    ouverture = ajouts[0].get("id") if ajouts else None
    condition = str(retraits[0].get("if", "")) if retraits else ""
    secrets = set(re.findall(r"\bsecrets\.(\w+)", json.dumps(workflow)))
    rompus = {
        "regle": [p["run"] for p in ajouts] != [f"hcloud firewall add-rule {REGLE_DU_RUNNER}"]
        or [p["run"] for p in retraits] != [f"hcloud firewall delete-rule {REGLE_DU_RUNNER}"],
        "ouverture": not ouverture,
        "retrait": "always()" not in condition or f"steps.{ouverture}." not in condition,
        "reference": TAG_DE_VERSION not in str(_premier_pas(workflow).get("run", "")),
        "secrets": secrets != SECRETS_DU_WORKFLOW,
    }
    return {invariant for invariant, rompu in rompus.items() if rompu}


def test_deploy_yml_tient_son_protocole() -> None:
    """Le témoin des formes fautives ci-dessous : le workflow du dépôt ne rompt aucun invariant."""
    rompus = _protocole_rompu(_workflow("deploy.yml"))
    assert rompus == set(), f"invariants rompus par deploy.yml : {rompus}"


PROTOCOLES_ROMPUS = [
    pytest.param(
        lambda w: _retrait(w).update({"if": "steps.ouverture.outcome != 'skipped'"}),
        {"retrait"},
        id="retrait-sans-always",
    ),
    pytest.param(
        lambda w: _retrait(w).update({"if": "failure()"}), {"retrait"}, id="retrait-sur-echec"
    ),
    pytest.param(lambda w: _retrait(w).pop("if"), {"retrait"}, id="retrait-sans-condition"),
    pytest.param(
        lambda w: _retrait(w).update({"if": "always()"}), {"retrait"}, id="retrait-sans-ouverture"
    ),
    pytest.param(
        lambda w: _retrait(w).update({"run": 'hcloud firewall delete-rule $REGLE_22 "$PARE_FEU"'}),
        {"regle"},
        id="retrait-d-une-autre-regle",
    ),
    pytest.param(
        lambda w: _ouverture(w).update(
            {"run": 'hcloud firewall add-rule $REGLE_22 --source-ips 0.0.0.0/0 "$PARE_FEU"'}
        ),
        {"regle"},
        id="ouverture-d-une-autre-regle",
    ),
    pytest.param(
        lambda w: _ouverture(w).pop("id"), {"ouverture", "retrait"}, id="ouverture-sans-id"
    ),
    pytest.param(
        lambda w: w["jobs"]["deploy"]["steps"].pop(0),
        {"reference"},
        id="garde-de-reference-retiree",
    ),
    pytest.param(
        lambda w: _premier_pas(w).update({"run": '[ "$TYPE_DE_REF" = tag ]'}),
        {"reference"},
        id="garde-de-reference-sans-motif",
    ),
    pytest.param(
        lambda w: _ouverture(w)["env"].update({"AUTRE": "${{ secrets.AUTRE }}"}),
        {"secrets"},
        id="quatrieme-secret",
    ),
    pytest.param(
        lambda w: _pas_lancant(w, "umask 077")[0]["env"].pop("KNOWN_HOSTS"),
        {"secrets"},
        id="secret-retire",
    ),
]


@pytest.mark.parametrize(("rompre", "rompus"), PROTOCOLES_ROMPUS)
def test_chaque_forme_fautive_de_deploy_yml_rompt_son_invariant(
    rompre: Callable[[dict[str, Any]], object], rompus: set[str]
) -> None:
    """Le workflow chargé, puis altéré en mémoire — le fichier n'est jamais affaibli : chaque forme
    rompt l'invariant qu'elle vise, et lui seul. Un retrait sans `always()` laisserait le 22 ouvert
    après un échec, CI verte.

    - `retrait-sans-always` — le retrait ne court plus après un échec.
    - `retrait-sur-echec` — `if: failure()` : plus après un succès.
    - `retrait-sans-condition` — le `if:` du retrait retiré.
    - `retrait-sans-ouverture` — `always()` seul, sans l'`id` du pas d'ouverture.
    - `retrait-d-une-autre-regle` — le retrait ne vise plus la règle ajoutée.
    - `ouverture-d-une-autre-regle` — l'ajout ouvre le 22 à tout le monde.
    - `ouverture-sans-id` — le retrait ne peut plus s'y conditionner.
    - `garde-de-reference-retiree` — une branche se déploierait.
    - `garde-de-reference-sans-motif` — un tag qui n'est pas `vX.Y.Z` passerait.
    - `quatrieme-secret` — un secret de plus que les trois.
    - `secret-retire` — `DEPLOY_KNOWN_HOSTS` n'est plus lu.
    """
    workflow = _workflow("deploy.yml")
    rompre(workflow)

    lus = _protocole_rompu(workflow)
    assert lus == rompus, f"invariants rompus : {lus}, attendus : {rompus}"


@pytest.mark.parametrize(
    ("test", "table"),
    [
        pytest.param(
            test_une_base_neuve_ne_nait_jamais_sur_l_archive_d_une_autre,
            ARCHIVES,
            id="archives",
        ),
        pytest.param(
            test_caddy_est_recree_avant_up_quand_son_conteneur_ne_voit_pas_le_caddyfile_du_tag,
            CADDYFILES,
            id="caddyfiles",
        ),
        pytest.param(
            test_un_tag_plus_ancien_que_le_plus_haut_tag_migre_se_deploie_sans_migration,
            COMPARAISONS,
            id="comparaisons",
        ),
        pytest.param(
            test_un_migration_env_illisible_arrete_le_deploiement_avant_git,
            ILLISIBLES,
            id="illisibles",
        ),
        pytest.param(
            test_chaque_forme_fautive_de_deploy_yml_rompt_son_invariant,
            PROTOCOLES_ROMPUS,
            id="protocoles-rompus",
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
