"""Tests du rangement d'un lot mergé (`.claude/skills/pr-paralleles/scripts/nettoie-lot.py`), sur
de vrais dépôts git jetables ; seul `gh` est simulé."""

import importlib.util
import json
import os
import shutil
import stat
import subprocess
import sys
from collections.abc import Callable, Iterator, Sequence
from pathlib import Path
from subprocess import CompletedProcess
from types import ModuleType

import pytest
from conftest import REPOSITORY_ROOT

SCRIPT = REPOSITORY_ROOT / ".claude" / "skills" / "pr-paralleles" / "scripts" / "nettoie-lot.py"

BRANCH = "feat/lot"
SCAFFOLD = "claude/echafaudage"

windows_only = pytest.mark.skipif(sys.platform != "win32", reason="limite de chemin de Windows")


def load_script() -> ModuleType:
    """Le script, importé par son chemin : son nom porte un tiret."""
    spec = importlib.util.spec_from_file_location("nettoie_lot", SCRIPT)
    assert spec and spec.loader
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


nettoie = load_script()


def git(cwd: Path, *args: str) -> str:
    done = subprocess.run(["git", *args], cwd=cwd, capture_output=True, check=True)
    return done.stdout.decode("utf-8").strip()


def commit(cwd: Path, name: str) -> None:
    (cwd / name).write_text(name, encoding="utf-8")
    git(cwd, "add", name)
    git(cwd, "commit", "--quiet", "-m", name)


def link(path: Path, target: Path) -> None:
    """Une jonction sous Windows, qui ne demande aucun privilège ; un lien symbolique ailleurs."""
    path.parent.mkdir(parents=True, exist_ok=True)
    if sys.platform == "win32":
        import _winapi

        _winapi.CreateJunction(str(target), str(path))
    else:
        path.symlink_to(target, target_is_directory=True)


def deep_file(folder: Path) -> str:
    """Un fichier de `folder` au-delà de 260 caractères, écrit par son chemin long."""
    parent = "\\\\?\\" + os.path.join(folder, *["d" * 50] * 5)
    os.makedirs(parent)
    path = os.path.join(parent, "fichier")
    Path(path).write_text("profond", encoding="utf-8")
    return path


class Lot:
    """Un clone, son `origin`, la branche d'une PR mergée par rebase, un échafaudage déjà dans
    `origin/main`, et le dossier du lot détaché sur la tête de la PR."""

    def __init__(self, root: Path, capsys: pytest.CaptureFixture[str]) -> None:
        self.clone = root / "clone"
        self.folder = self.clone / "worktrees" / "lot"
        self.capsys = capsys
        head = git(self.clone, "rev-parse", BRANCH)
        self.pr = {"state": "MERGED", "headRefName": BRANCH, "headRefOid": head}
        self.after_remove: Callable[[], int] | None = None
        git(self.clone, "worktree", "add", "--quiet", "--detach", str(self.folder), BRANCH)

    def run(self, cmd: Sequence[str]) -> CompletedProcess[bytes]:
        if cmd[0] == "gh":
            return CompletedProcess(cmd, 0, json.dumps(self.pr).encode(), b"")
        done: CompletedProcess[bytes] = nettoie.default_run(cmd)
        if self.after_remove and tuple(cmd[:3]) == ("git", "worktree", "remove"):
            assert done.returncode == 0
            return CompletedProcess(cmd, self.after_remove(), b"", b"error: failed to delete")
        return done

    def tidy(self, *argv: str) -> tuple[int, str]:
        """Le code de sortie et la sortie standard ; sans argument, le lot entier."""
        whole = ("--pr", "12", "--worktree", str(self.folder), SCAFFOLD)
        code = nettoie.main(argv or whole, self.run)
        return code, self.capsys.readouterr().out

    def has(self, branch: str) -> bool:
        return bool(git(self.clone, "branch", "--list", branch))

    def left(self) -> tuple[bool, bool, bool]:
        """Ce qui reste du dossier, de la branche et de l'échafaudage."""
        return os.path.lexists(self.folder), self.has(BRANCH), self.has(SCAFFOLD)


ALL_GONE = (False, False, False)
INTACT = (True, True, True)


@pytest.fixture(scope="module")
def template(tmp_path_factory: pytest.TempPathFactory) -> Iterator[Path]:
    """Le clone et son `origin`, bâtis une fois ; chaque test en reçoit une copie."""
    root = tmp_path_factory.mktemp("modele")
    (root / "gitconfig").touch()
    with pytest.MonkeyPatch.context() as patch:
        # Un `GIT_DIR` hérité ferait agir ces tests sur le dépôt courant.
        for name in [name for name in os.environ if name.startswith("GIT_")]:
            patch.delenv(name)
        patch.setenv("GIT_CONFIG_GLOBAL", str(root / "gitconfig"))
        patch.setenv("GIT_CONFIG_NOSYSTEM", "1")
        git(root, "init", "--quiet", "--bare", "--template=", "-b", "main", "origin.git")
        git(root, "init", "--quiet", "--template=", "-b", "main", "clone")
        clone = root / "clone"
        git(clone, "config", "user.name", "Test")
        git(clone, "config", "user.email", "test@example.invalid")
        git(clone, "remote", "add", "origin", "../origin.git")
        (clone / ".gitignore").write_text("cache/\n", encoding="utf-8")
        git(clone, "add", ".gitignore")
        commit(clone, "base")
        git(clone, "branch", SCAFFOLD)
        git(clone, "switch", "--quiet", "-c", BRANCH)
        commit(clone, "lot")
        git(clone, "switch", "--quiet", "main")
        commit(clone, "autre")
        git(clone, "cherry-pick", BRANCH)
        git(clone, "push", "--quiet", "origin", "main")
        yield root


@pytest.fixture
def lot(
    template: Path,
    tmp_path: Path,
    monkeypatch: pytest.MonkeyPatch,
    capsys: pytest.CaptureFixture[str],
) -> Lot:
    root = tmp_path / "depots"
    shutil.copytree(template, root)
    # Relative, l'adresse ne se résoudrait que depuis le clone.
    git(root / "clone", "remote", "set-url", "origin", str(root / "origin.git"))
    monkeypatch.chdir(root / "clone")
    return Lot(root, capsys)


# ─── Ce qui part ─────────────────────────────────────────────────────────────────────────────────


def test_un_lot_merge_part_en_entier(lot: Lot) -> None:
    code, _ = lot.tidy()

    assert (code, lot.left()) == (0, ALL_GONE)


def test_un_dossier_reste_sur_la_branche_de_la_pr_part_aussi(lot: Lot) -> None:
    git(lot.folder, "switch", "--quiet", BRANCH)

    code, _ = lot.tidy()

    assert (code, lot.left()) == (0, ALL_GONE)


def test_sans_pr_un_dossier_detache_dans_la_source_part_seul(lot: Lot) -> None:
    git(lot.folder, "switch", "--quiet", "--detach", "origin/main")

    code, _ = lot.tidy("--worktree", str(lot.folder))

    assert (code, lot.left()) == (0, (False, True, True))


@pytest.mark.parametrize("name", ["claude/relais", "worktree-agent-x"])
def test_un_echafaudage_coupe_sur_la_branche_de_la_pr_part_avec_elle(lot: Lot, name: str) -> None:
    git(lot.clone, "branch", name, BRANCH)

    code, _ = lot.tidy("--pr", "12", "--source", BRANCH, name)

    assert (code, lot.has(BRANCH), lot.has(name)) == (0, False, False)


def test_ce_qui_est_deja_parti_n_est_pas_un_echec(lot: Lot) -> None:
    lot.tidy()

    code, out = lot.tidy("--pr", "12", SCAFFOLD)

    assert code == 0
    assert out.count("absente") == 2


# ─── Les refus : rien n'est supprimé ─────────────────────────────────────────────────────────────


def not_merged(lot: Lot) -> None:
    lot.pr["state"] = "OPEN"


def without_a_head(lot: Lot) -> None:
    del lot.pr["headRefOid"]


def with_an_empty_head(lot: Lot) -> None:
    lot.pr["headRefOid"] = ""


def modified(lot: Lot) -> None:
    (lot.folder / "lot").write_text("retouche", encoding="utf-8")


def untracked_but_hidden(lot: Lot) -> None:
    git(lot.clone, "config", "status.showUntrackedFiles", "no")
    (lot.folder / "oublie").touch()


def given_to_another_branch(lot: Lot) -> None:
    git(lot.folder, "switch", "--quiet", "-c", "feat/suivante")


def moved_on(lot: Lot) -> None:
    commit(lot.folder, "suite")


def locked(lot: Lot) -> None:
    git(lot.clone, "worktree", "lock", str(lot.folder))


def offline(lot: Lot) -> None:
    git(lot.clone, "remote", "set-url", "origin", "../disparu.git")


@pytest.mark.parametrize(
    ("spoil", "motif"),
    [
        (not_merged, "OPEN"),
        (without_a_head, "headRefOid"),
        (with_an_empty_head, "SHA"),
        (modified, "modifié"),
        (untracked_but_hidden, "modifié"),
        (given_to_another_branch, "feat/suivante"),
        (moved_on, "tête"),
        (locked, "git worktree remove"),
        (offline, "fetch"),
    ],
)
def test_un_lot_qui_n_est_pas_sur_est_refuse(
    lot: Lot, spoil: Callable[[Lot], None], motif: str
) -> None:
    spoil(lot)

    code, out = lot.tidy()

    assert (code, lot.left()) == (2, INTACT)
    assert out.startswith("refus — ") and out.count("\n") == 1
    assert motif in out


@windows_only
def test_un_fichier_non_suivi_au_dela_de_260_caracteres_est_refuse(lot: Lot) -> None:
    """Sans `core.longpaths`, `git status` ne le voit pas et rend un dossier propre."""
    path = deep_file(lot.folder)

    code, out = lot.tidy()

    assert (code, lot.left()) == (2, INTACT)
    assert "modifié" in out
    assert os.path.exists(path)


@pytest.mark.parametrize("to_ancestor", [False, True], ids=["ailleurs", "vers un ancêtre"])
def test_un_lien_dans_le_dossier_est_refuse_et_sa_cible_survit(
    lot: Lot, tmp_path: Path, to_ancestor: bool
) -> None:
    target = lot.clone if to_ancestor else tmp_path / "cible"
    target.mkdir(exist_ok=True)
    (target / "precieux").touch()
    link(lot.folder / "cache" / "lien", target)

    code, out = lot.tidy()

    assert (code, lot.left()) == (2, INTACT)
    assert out.count(os.path.join("cache", "lien")) == 1
    assert (target / "precieux").exists()


@pytest.mark.parametrize("witness", ["base", "absent"])
def test_un_detecteur_de_liens_aveugle_est_refuse(
    lot: Lot, monkeypatch: pytest.MonkeyPatch, witness: str
) -> None:
    monkeypatch.setattr(nettoie, "WITNESS", str(lot.clone / witness))

    code, out = lot.tidy()

    assert (code, lot.left()) == (2, INTACT)
    assert "aveugle" in out


@pytest.mark.parametrize(
    ("switch", "motif"),
    [((BRANCH,), "sur une branche"), (("--detach", BRANCH), "ne contient pas")],
    ids=["sur une branche", "tête hors de la source"],
)
def test_sans_pr_un_dossier_que_la_source_ne_couvre_pas_est_refuse(
    lot: Lot, switch: tuple[str, ...], motif: str
) -> None:
    git(lot.folder, "switch", "--quiet", *switch)

    code, out = lot.tidy("--worktree", str(lot.folder), SCAFFOLD)

    assert (code, lot.left()) == (2, INTACT)
    assert motif in out


def test_sans_pr_un_commit_local_au_dessus_de_la_source_est_refuse(lot: Lot) -> None:
    git(lot.folder, "switch", "--quiet", "--detach", "origin/main")
    commit(lot.folder, "suite")

    code, _ = lot.tidy("--worktree", str(lot.folder), SCAFFOLD)

    assert (code, lot.left()) == (2, INTACT)


def test_une_source_introuvable_est_refusee(lot: Lot) -> None:
    code, out = lot.tidy(
        "--pr", "12", "--worktree", str(lot.folder), "--source", "origin/disparue", SCAFFOLD
    )

    assert (code, lot.left()) == (2, INTACT)
    assert "origin/disparue" in out


def test_un_dossier_qui_contient_un_autre_worktree_est_refuse(lot: Lot) -> None:
    nested = lot.folder / "cache" / "imbrique"
    git(lot.clone, "worktree", "add", "--quiet", "--detach", str(nested), "origin/main")

    code, out = lot.tidy()

    assert (code, lot.left()) == (2, INTACT)
    assert nested.exists()
    assert "autre worktree" in out


@pytest.mark.parametrize(
    ("path", "motif"), [("worktrees/autre", "enregistré"), (".", "clone principal")]
)
def test_un_dossier_qui_n_est_pas_un_worktree_du_lot_est_refuse(
    lot: Lot, path: str, motif: str
) -> None:
    folder = lot.clone / path
    folder.mkdir(exist_ok=True)

    code, out = lot.tidy("--pr", "12", "--worktree", str(folder), SCAFFOLD)

    assert (code, lot.left()) == (2, INTACT)
    assert folder.exists()
    assert motif in out


def test_le_dossier_ou_l_on_se_tient_est_refuse(lot: Lot, monkeypatch: pytest.MonkeyPatch) -> None:
    inside = lot.folder / "cache"
    inside.mkdir()
    monkeypatch.chdir(inside)

    code, out = lot.tidy()

    assert (code, lot.left()) == (2, INTACT)
    assert "répertoire courant" in out


@pytest.mark.parametrize(
    "argv",
    [
        ["--help"],
        [],
        ["main"],
        [SCAFFOLD, "main"],
        ["--pr", "²"],
        ["--worktree", "", SCAFFOLD],
        ["--source=-x", SCAFFOLD],
    ],
)
def test_un_appel_mal_forme_ou_l_aide_ne_lance_rien(argv: list[str]) -> None:
    def run(cmd: Sequence[str]) -> CompletedProcess[bytes]:
        raise AssertionError(cmd)

    assert nettoie.main(argv, run) == 2


# ─── Ce qui est gardé : sortie 1 ─────────────────────────────────────────────────────────────────


def ahead(lot: Lot) -> None:
    git(lot.clone, "switch", "--quiet", BRANCH)
    commit(lot.clone, "en avance")
    git(lot.clone, "switch", "--quiet", "main")


def checked_out(lot: Lot) -> None:
    git(lot.clone, "switch", "--quiet", BRANCH)


def scaffold_with_a_commit(lot: Lot) -> None:
    git(lot.clone, "switch", "--quiet", SCAFFOLD)
    commit(lot.clone, "a lui")
    git(lot.clone, "switch", "--quiet", "main")


@pytest.mark.parametrize(
    ("spoil", "source", "left", "motif"),
    [
        (ahead, "origin/main", (False, True, False), "tête"),
        (checked_out, "origin/main", (False, True, False), "git branch -D"),
        (
            scaffold_with_a_commit,
            "origin/main",
            (False, False, True),
            f"..{SCAFFOLD}`",
        ),
    ],
    ids=["branche en avance", "branche extraite", "échafaudage avec un commit"],
)
def test_ce_qui_porterait_une_perte_est_garde_et_le_reste_part(
    lot: Lot,
    spoil: Callable[[Lot], None],
    source: str,
    left: tuple[bool, bool, bool],
    motif: str,
) -> None:
    spoil(lot)

    code, out = lot.tidy("--pr", "12", "--worktree", str(lot.folder), "--source", source, SCAFFOLD)

    assert (code, lot.left()) == (1, left)
    assert motif in out


def test_un_echafaudage_que_git_ne_sait_pas_comparer_est_garde(lot: Lot) -> None:
    def run(cmd: Sequence[str]) -> CompletedProcess[bytes]:
        if tuple(cmd[1:3]) == ("merge-base", "--is-ancestor"):
            return CompletedProcess(cmd, 128, b"", b"fatal: illisible")
        return lot.run(cmd)

    code = nettoie.main(["--pr", "12", "--worktree", str(lot.folder), SCAFFOLD], run)

    assert (code, lot.left()) == (1, (False, False, True))
    assert "illisible" in lot.capsys.readouterr().out


# ─── Un retrait que git laisse à moitié ──────────────────────────────────────────────────────────


@pytest.mark.parametrize(
    ("with_file", "purged", "code", "said"),
    [
        (True, True, 0, " : supprimé\n"),
        (False, False, 0, "dossier vide, tenu par un programme"),
        (True, False, 1, "1 fichier"),
    ],
    ids=["reste en lecture seule", "reste vide indélébile", "reste avec un fichier"],
)
def test_le_reste_d_un_retrait_en_echec_est_purge_ou_dit(
    lot: Lot,
    monkeypatch: pytest.MonkeyPatch,
    with_file: bool,
    purged: bool,
    code: int,
    said: str,
) -> None:
    def leave() -> int:
        (lot.folder / "cache").mkdir(parents=True)
        if with_file:
            rest = lot.folder / "cache" / "reste"
            rest.touch()
            rest.chmod(stat.S_IREAD)
        return 255

    lot.after_remove = leave
    if not purged:
        monkeypatch.setattr(nettoie, "purge", lambda folder: None)

    result, out = lot.tidy()

    assert (result, lot.left()) == (code, (not purged, False, False))
    assert said in out


def test_un_retrait_en_echec_sans_liste_lisible_ne_se_dit_pas_un_refus(lot: Lot) -> None:
    """Le dossier est peut-être déjà désenregistré : « refus » dirait que rien n'est parti."""

    def break_the_list() -> int:
        (lot.clone / ".git" / "HEAD").rename(lot.clone / ".git" / "HEAD.cassé")
        return 255

    lot.after_remove = break_the_list

    code, out = lot.tidy()

    assert code == 1
    assert "refus" not in out


def test_un_retrait_entame_sur_un_dossier_encore_enregistre_ne_se_dit_pas_un_refus(
    lot: Lot,
) -> None:
    """Un effacement échoué en route a pu emporter des fichiers, même sans désenregistrer."""

    def register_again() -> int:
        git(lot.clone, "worktree", "add", "--quiet", "--detach", str(lot.folder), "origin/main")
        return 255

    lot.after_remove = register_again

    code, out = lot.tidy()

    assert (code, lot.folder.exists()) == (1, True)
    assert "peut-être entamé" in out


@windows_only
def test_un_chemin_de_plus_de_260_caracteres_part_aussi(lot: Lot) -> None:
    deep_file(lot.folder / "cache")

    code, _ = lot.tidy()

    assert (code, lot.left()) == (0, ALL_GONE)
