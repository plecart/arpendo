"""Tests des deux gardes du dépôt (`.github/scripts/gardes.py`), que le job `client` lance.

Chaque cas joue l'exécuteur lui-même sur un dépôt git jetable : la population des gardes vient de
git, et seul un vrai dépôt la produit. Chaque refus a son témoin vert, qui ne diffère que par ce qui
manque ; chaque cas d'évaporation — un filtre qui ne voit plus rien, un `.androidlib` mal reconnu,
une base qui ne laisse rien à comparer — rend un refus, jamais un vert vide.
"""

import os
import subprocess
import sys
from pathlib import Path

import pytest
from conftest import REPOSITORY_ROOT

SCRIPT = REPOSITORY_ROOT / ".github" / "scripts" / "gardes.py"
DEUX_MIO = 2 * 1024 * 1024


class Depot:
    """Un dépôt git jetable. La configuration du poste en est isolée : une clé globale ou système
    changerait ce que git rend (`.claude/rules/cleanup-verbatim.md`). `add --force` passe outre le
    fichier d'exclusions par défaut du poste (`~/.config/git/ignore`), que cette isolation laisse
    lu : un `*.tmp` ou un `*~` qui s'y trouverait viderait un cas sans le faire rougir."""

    def __init__(self, racine: Path) -> None:
        self.racine = racine / "depot"
        self.racine.mkdir()
        vide = racine / "gitconfig"
        vide.write_text("", encoding="utf-8")
        self.env = {
            **os.environ,
            "GIT_CONFIG_GLOBAL": str(vide),
            "GIT_CONFIG_NOSYSTEM": "1",
            "GIT_AUTHOR_NAME": "garde",
            "GIT_AUTHOR_EMAIL": "garde@example.invalid",
            "GIT_COMMITTER_NAME": "garde",
            "GIT_COMMITTER_EMAIL": "garde@example.invalid",
        }
        self.git("init", "--quiet")

    def git(self, *args: str) -> str:
        return subprocess.run(
            ["git", *args],
            cwd=self.racine,
            env=self.env,
            check=True,
            capture_output=True,
            text=True,
        ).stdout.strip()

    def ecrire(self, *chemins: str, octets: int = 1) -> None:
        for chemin in chemins:
            fichier = self.racine / chemin
            fichier.parent.mkdir(parents=True, exist_ok=True)
            fichier.write_bytes(b"x" * octets)

    def commit(self) -> str:
        self.git("add", "--all", "--force")
        self.git("commit", "--quiet", "--allow-empty", "-m", "etape")
        return self.git("rev-parse", "HEAD")

    def garde(self, *args: str) -> subprocess.CompletedProcess[str]:
        return subprocess.run(
            [sys.executable, str(SCRIPT), *args],
            cwd=self.racine,
            env=self.env,
            capture_output=True,
            text=True,
            encoding="utf-8",
        )


@pytest.fixture
def depot(tmp_path: Path) -> Depot:
    return Depot(tmp_path)


def verdict(resultat: subprocess.CompletedProcess[str]) -> str | None:
    """`None` pour un vert, la sortie d'erreur pour un refus."""
    return None if resultat.returncode == 0 else resultat.stderr


A = "client/Assets"
PAIRE = [f"{A}/A.cs", f"{A}/A.cs.meta"]
"""Une paire complète : le vert de base, qui garde un cas d'exemption de n'avoir rien à voir."""

META = {
    "fichier et son .meta": (PAIRE, None),
    "fichier sans .meta": ([f"{A}/A.cs"], f"{A}/A.cs : sans .meta"),
    ".meta orphelin": ([f"{A}/A.cs.meta"], f"{A}/A.cs.meta : orphelin"),
    "dossier et son .meta": ([f"{A}/D.meta", f"{A}/D/A.cs", f"{A}/D/A.cs.meta"], None),
    "dossier sans .meta": ([f"{A}/D/A.cs", f"{A}/D/A.cs.meta"], f"{A}/D : sans .meta"),
    ".meta d'un dossier sans fichier suivi": ([f"{A}/D.meta"], f"{A}/D.meta : orphelin"),
    "contenu d'un .androidlib, sans .meta": (
        [
            f"{A}/P.meta",
            f"{A}/P/X.androidlib.meta",
            f"{A}/P/X.androidlib/build.gradle",
            f"{A}/P/X.androidlib/src/main/K.kt",
        ],
        None,
    ),
    ".androidlib sans son .meta": (
        [f"{A}/X.androidlib/build.gradle"],
        f"{A}/X.androidlib : sans .meta",
    ),
    "dossier dont le nom continue après .androidlib": (
        [f"{A}/X.androidlib.bak.meta", f"{A}/X.androidlib.bak/build.gradle"],
        f"{A}/X.androidlib.bak/build.gradle : sans .meta",
    ),
    "dossier nommé androidlib, sans extension": (
        [f"{A}/androidlib.meta", f"{A}/androidlib/build.gradle"],
        f"{A}/androidlib/build.gradle : sans .meta",
    ),
    ".meta dans un .androidlib": (
        [f"{A}/X.androidlib.meta", f"{A}/X.androidlib/K.kt", f"{A}/X.androidlib/K.kt.meta"],
        f"{A}/X.androidlib/K.kt.meta : .meta dans un dossier .androidlib",
    ),
    ".meta au fond d'un .androidlib": (
        [
            f"{A}/X.androidlib.meta",
            f"{A}/X.androidlib/src/main/K.kt",
            f"{A}/X.androidlib/src/main/K.kt.meta",
        ],
        f"{A}/X.androidlib/src/main/K.kt.meta : .meta dans un dossier .androidlib",
    ),
    "fichier en point, sans .meta": ([*PAIRE, f"{A}/.gitkeep"], None),
    "témoin : le même nom sans le point": ([*PAIRE, f"{A}/gitkeep"], f"{A}/gitkeep : sans .meta"),
    "dossier en point, contenu sans .meta": ([*PAIRE, f"{A}/.D/B.cs"], None),
    "fichier en tilde, sans .meta": ([*PAIRE, f"{A}/B.cs~"], None),
    "témoin : le tilde en tête": ([*PAIRE, f"{A}/~B.cs"], f"{A}/~B.cs : sans .meta"),
    "dossier en tilde, contenu sans .meta": ([*PAIRE, f"{A}/D~/B.cs"], None),
    "dossier cvs, contenu sans .meta": ([*PAIRE, f"{A}/cvs/B.cs"], None),
    "dossier CVS, contenu sans .meta": ([*PAIRE, f"{A}/CVS/B.cs"], None),
    "témoin : un nom qui commence par cvs": ([*PAIRE, f"{A}/cvs.txt"], f"{A}/cvs.txt : sans .meta"),
    "fichier .tmp, sans .meta": ([*PAIRE, f"{A}/B.tmp"], None),
    "témoin : un dossier en .tmp": ([*PAIRE, f"{A}/D.tmp/B.cs"], f"{A}/D.tmp : sans .meta"),
    "fichier en point sous StreamingAssets": (
        [*PAIRE, f"{A}/StreamingAssets.meta", f"{A}/StreamingAssets/.x"],
        f"{A}/StreamingAssets/.x : sans .meta",
    ),
    "fichier en point sous un StreamingAssets imbriqué": (
        [*PAIRE, f"{A}/D.meta", f"{A}/D/StreamingAssets.meta", f"{A}/D/StreamingAssets/.x"],
        None,
    ),
    "dossier dont le seul contenu est ignoré, sans .meta": (
        [*PAIRE, f"{A}/D/.gitkeep"],
        f"{A}/D : sans .meta",
    ),
    "dossier dont le seul contenu est ignoré, et son .meta": (
        [*PAIRE, f"{A}/D.meta", f"{A}/D/.gitkeep"],
        None,
    ),
    ".meta d'un fichier ignoré": (
        [*PAIRE, f"{A}/.gitkeep", f"{A}/.gitkeep.meta"],
        f"{A}/.gitkeep.meta : orphelin",
    ),
    ".meta dans un dossier ignoré": (
        [*PAIRE, f"{A}/D~/B.cs", f"{A}/D~/B.cs.meta"],
        f"{A}/D~/B.cs.meta : orphelin",
    ),
    "seulement ce qu'Unity n'importe pas": (
        [f"{A}/.gitkeep", f"{A}/D~/B.cs"],
        f"aucun fichier suivi sous {A}/ qu'Unity importe",
    ),
    "fichier suivi hors de client/Assets/, sans .meta": (
        [*PAIRE, "client/ProjectSettings/X.asset"],
        None,
    ),
    "aucun fichier suivi sous client/Assets/": (
        ["client/ProjectSettings/X.asset"],
        f"aucun fichier suivi sous {A}/",
    ),
}
"""Par cas : les fichiers suivis, puis `None` pour un vert ou un fragment du motif du refus."""


@pytest.mark.parametrize(("suivis", "refus"), META.values(), ids=META.keys())
def test_la_garde_meta_juge_chaque_cas_refus_et_exemptions(
    depot: Depot, suivis: list[str], refus: str | None
) -> None:
    depot.ecrire(*suivis)
    depot.commit()

    resultat = verdict(depot.garde("meta"))

    assert resultat is None if refus is None else refus in (resultat or ""), resultat


def test_la_garde_meta_ignore_un_fichier_du_poste_que_git_ne_suit_pas(depot: Depot) -> None:
    """Le jeton Mapbox, sur le disque mais non suivi, sans `.meta` : hors de la population."""
    depot.ecrire(*PAIRE)
    depot.commit()
    depot.ecrire(f"{A}/Resources/Mapbox/MapboxConfiguration.txt")

    assert verdict(depot.garde("meta")) is None


def test_le_vert_de_la_garde_meta_denombre_ce_qu_elle_garde_et_ce_qu_elle_exempte(
    depot: Depot,
) -> None:
    depot.ecrire(
        *PAIRE,
        f"{A}/D.meta",
        f"{A}/D/.gitkeep",
        f"{A}/E~/B.cs",
        f"{A}/X.androidlib.meta",
        f"{A}/X.androidlib/build.gradle",
        f"{A}/X.androidlib/src/K.kt",
    )
    depot.commit()

    resultat = depot.garde("meta")

    assert resultat.returncode == 0, resultat.stderr
    assert resultat.stdout.strip() == (
        f"meta : 1 fichiers et 2 dossiers suivis sous {A}/ ont leur .meta ; 2 fichiers et "
        "1 dossiers exemptés qu'Unity n'importe pas ; 2 fichiers exemptés dans un dossier "
        ".androidlib"
    )


TAILLE = {
    "ajouté de 2 Mio et un octet": ({}, {"gros.bin": DEUX_MIO + 1}, "gros.bin : 2097153 octets"),
    "ajouté de 2 Mio pile": ({}, {"gros.bin": DEUX_MIO}, None),
    "modifié jusqu'à 2 Mio et un octet": (
        {"gros.bin": 1},
        {"gros.bin": DEUX_MIO + 1},
        "gros.bin : 2097153 octets",
    ),
    "gros dans la base, non modifié": ({"gros.bin": DEUX_MIO + 1}, {"petit.txt": 1}, None),
}
"""Par cas : les fichiers de la base, ceux que la tête ajoute ou modifie (chemin → taille), puis
`None` pour un vert ou un fragment du motif du refus."""


@pytest.mark.parametrize(("base", "tete", "refus"), TAILLE.values(), ids=TAILLE.keys())
def test_la_garde_de_taille_refuse_un_fichier_ajoute_ou_modifie_au_dela_de_2_mio(
    depot: Depot, base: dict[str, int], tete: dict[str, int], refus: str | None
) -> None:
    for chemin, octets in base.items():
        depot.ecrire(chemin, octets=octets)
    depart = depot.commit()
    for chemin, octets in tete.items():
        depot.ecrire(chemin, octets=octets)
    depot.commit()

    resultat = verdict(depot.garde("taille", depart))

    assert resultat is None if refus is None else refus in (resultat or ""), resultat


def test_le_refus_de_taille_dit_le_seuil_exact(depot: Depot) -> None:
    depart = depot.commit()
    depot.ecrire("gros.bin", octets=DEUX_MIO + 1)
    depot.commit()

    assert "2 * 1024 * 1024" in (verdict(depot.garde("taille", depart)) or "")


def test_la_garde_de_taille_ignore_un_fichier_supprime_ou_non_suivi(depot: Depot) -> None:
    depot.ecrire("supprime.bin", octets=DEUX_MIO + 1)
    depart = depot.commit()
    depot.git("rm", "--quiet", "supprime.bin")
    depot.ecrire("petit.txt")
    depot.commit()
    depot.ecrire("non-suivi.bin", octets=DEUX_MIO + 1)

    assert verdict(depot.garde("taille", depart)) is None


@pytest.mark.parametrize("base", ["HEAD", "suivant"])
def test_la_garde_de_taille_refuse_une_base_qui_ne_laisse_rien_a_comparer(
    depot: Depot, base: str
) -> None:
    """La tête déjà dans la base : aucun fichier ne pourrait être vu, le vert serait vide."""
    depot.ecrire("petit.txt")
    tete = depot.commit()
    depot.ecrire("autre.txt")
    suivant = depot.commit()
    depot.git("checkout", "--quiet", tete)

    resultat = verdict(depot.garde("taille", {"HEAD": tete, "suivant": suivant}[base]))

    assert "rien à comparer" in (resultat or ""), resultat


ERREURS_DE_GIT = {
    "meta hors d'un dépôt": (("meta",), {"GIT_DIR": "absent"}, "git ls-files : "),
    "taille sur une base inconnue": (("taille", "inconnue"), {}, "git merge-base : "),
}
"""Par cas : les arguments de la garde, l'environnement qui fait échouer git, puis le début du
motif — chaque garde par son premier appel à git."""


@pytest.mark.parametrize(
    ("args", "env", "debut"), ERREURS_DE_GIT.values(), ids=ERREURS_DE_GIT.keys()
)
def test_une_erreur_de_git_rend_un_refus_d_une_ligne_qui_la_nomme(
    depot: Depot, args: tuple[str, ...], env: dict[str, str], debut: str
) -> None:
    """Le motif de git, que `capture_output` cacherait derrière une trace Python."""
    depot.ecrire(*PAIRE)
    depot.commit()
    depot.env.update(env)

    resultat = verdict(depot.garde(*args)) or ""

    assert resultat.startswith(debut) and len(resultat.splitlines()) == 1, resultat
