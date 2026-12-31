"""Range un lot mergé : son dossier, la branche de sa PR et ses échafaudages, tout vérifié avant
la première suppression.

Usage :
    python nettoie-lot.py [--pr <N>] [--worktree <chemin>] [--source <ref>] [<échafaudage> …]

`--source`, `origin/main` par défaut, est ce sur quoi les échafaudages ont été coupés. Un
échafaudage s'appelle `claude/…` ou `worktree-agent-…`. La branche de la PR se lit sur la forge.

**Vérifié, sinon refus :**

- la PR est mergée ;
- la source existe ;
- le dossier est un worktree enregistré, ni le clone principal, ni celui où l'on se tient, et n'en
  contient pas un autre ;
- il est encore au lot : sur la tête mergée, détaché ou sur la branche de la PR ; sans `--pr`,
  détaché sur un commit que la source contient ;
- il n'a ni modification, ni fichier non suivi, ni lien (symbolique ou jonction) : un outil qui
  suivrait le lien viderait sa cible ;
- git accepte de le retirer, sans `--force` : un worktree verrouillé reste.

**Supprimé ensuite :** le dossier, y compris ce que git y laisse quand il échoue en route ; la
branche locale de la PR, si sa tête est celle qui a été mergée ; chaque échafaudage que la source
contient. Les autres sont gardés.

**Ce qu'il ne voit pas.** Les fichiers ignorés par git, et une modification masquée par
`git update-index --assume-unchanged` ou `--skip-worktree` : ils partent avec le dossier, sans être
nommés. Le programme qui tient un dossier. La branche distante, laissée à la forge.

Sortie : 0 tout est rangé, un dossier vide tenu par un programme compris ; 1 quelque chose est
gardé ou reste sur le disque, dit ligne par ligne ; 2 refus, « refus — <motif> » en une ligne, et
rien n'a été supprimé — ou appel mal formé, ou aide demandée. Python 3.11 ou plus, bibliothèque
standard seule ; `git` et, avec `--pr`, `gh` authentifié, lancé depuis le dépôt.
"""

import argparse
import io
import json
import os
import re
import shutil
import stat
import subprocess
import sys
from collections.abc import Callable, Container, Iterator, Sequence
from functools import partial
from pathlib import Path
from typing import Any, NamedTuple

Run = Callable[[Sequence[str]], subprocess.CompletedProcess[bytes]]
# Un geste : rien ne reste à faire, et la ligne qui le dit.
Outcome = tuple[bool, str]

SHA = re.compile(r"[0-9a-f]{40}")

# Le code de `die()`, par lequel `git worktree remove` refuse avant de toucher au dossier. Un
# effacement échoué en route sort sur un autre code.
GIT_DIES = 128

# Un lien que le système porte toujours : le détecteur doit le voir avant qu'on croie son « aucun ».
WITNESS = (
    os.path.join(os.environ.get("SystemDrive", "C:") + os.sep, "Documents and Settings")
    if sys.platform == "win32"
    else "/dev/stdin"
)


class Refusal(Exception):
    """Un rangement impossible, avant toute suppression ; le message est le motif, en une ligne."""


class Merged(NamedTuple):
    """Une PR mergée : le nom nu de sa branche et le SHA de sa tête."""

    branch: str
    head: str


def default_run(cmd: Sequence[str]) -> subprocess.CompletedProcess[bytes]:
    """Lance `cmd` dans le répertoire courant et capture ses sorties **en octets**."""
    return subprocess.run(list(cmd), capture_output=True, check=False)


def attempt(run: Run, *cmd: str) -> tuple[int, str, str]:
    """Le code de `cmd`, sa sortie standard, et le motif de son échec en une ligne, jamais vide.

    Ne lève rien : après la première suppression, un échec se dit, il ne refuse plus.
    """
    try:
        done = run(cmd)
    except OSError as error:
        return 127, "", f"`{cmd[0]}` ne se lance pas : {error}"
    motif = " ".join(done.stderr.decode("utf-8", "replace").split())
    return (
        done.returncode,
        done.stdout.decode("utf-8", "replace"),
        f"`{' '.join(cmd)}` ({done.returncode}) : {motif}",
    )


def read(run: Run, *cmd: str, accepted: Container[int] = (0,)) -> tuple[int, str]:
    """Le code de `cmd` et sa sortie standard ; un code hors de `accepted` est un refus."""
    code, out, motif = attempt(run, *cmd)
    if code not in accepted:
        raise Refusal(motif)
    return code, out


# ─── Vérifier ────────────────────────────────────────────────────────────────────────────────────


def merged_pr(run: Run, number: str) -> Merged:
    """La PR `number`, mergée, sinon refus."""
    fields = ("state", "headRefName", "headRefOid")
    _, out = read(run, "gh", "pr", "view", number, "--json", ",".join(fields))
    try:
        document = json.loads(out)
        state, branch, head = (str(document[name]) for name in fields)
    except (ValueError, KeyError, TypeError) as error:
        raise Refusal(f"réponse de `gh` inutilisable pour la PR {number} : {error!r}") from error
    if state != "MERGED":
        raise Refusal(f"la PR {number} n'est pas mergée ({state})")
    if not SHA.fullmatch(head):
        raise Refusal(f"la tête de la PR {number} n'est pas un SHA : {head!r}")
    return Merged(branch, head)


def worktrees(run: Run) -> list[dict[str, str]]:
    """Les worktrees enregistrés, le clone principal en tête : `worktree`, `HEAD`, puis `branch` ou
    `detached`."""
    _, out = read(run, "git", "worktree", "list", "--porcelain", "-z")
    return [
        {key: value for key, _, value in (line.partition(" ") for line in entry.split("\0"))}
        for entry in out.split("\0\0")
        if entry
    ]


def normal(path: str) -> str:
    """`path` sous la forme où deux écritures du même dossier sont égales."""
    return os.path.normcase(os.path.realpath(path))


def at(path: str, listed: Sequence[dict[str, str]]) -> dict[str, str] | None:
    """Le worktree de `listed` qui est à `path`. Jamais `git -C <path>` : un dossier non enregistré,
    sous le dépôt, y répondrait pour le clone principal."""
    wanted = normal(path)
    return next((entry for entry in listed if normal(entry["worktree"]) == wanted), None)


def long_path(path: str) -> str:
    """`path` sous la forme que Windows ne borne pas à 260 caractères."""
    return ("\\\\?\\" if sys.platform == "win32" else "") + os.path.abspath(path)


def is_link(path: str) -> bool:
    """`path` est un lien symbolique ou, sous Windows, une jonction — que `S_ISLNK` ne voit pas."""
    status = os.lstat(path)
    attributes = getattr(status, "st_file_attributes", 0)
    return stat.S_ISLNK(status.st_mode) or bool(attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT)


def detector_sees() -> bool:
    """Le détecteur reconnaît le témoin."""
    try:
        return is_link(WITNESS)
    except OSError:
        return False


def links(folder: str) -> list[str]:
    """Les liens de `folder`, relatifs à lui, sans jamais descendre dans l'un d'eux.

    Raises:
        OSError: une partie de `folder` ne se lit pas.
    """

    def unreadable(error: OSError) -> None:
        raise error

    root = long_path(folder)
    if is_link(root):
        return [folder]
    found: list[str] = []
    for parent, dirs, files in os.walk(root, onerror=unreadable):
        here = {name for name in (*dirs, *files) if is_link(os.path.join(parent, name))}
        found += [os.path.relpath(os.path.join(parent, name), root) for name in sorted(here)]
        dirs[:] = [name for name in dirs if name not in here]
    return found


def check_identity(run: Run, entry: dict[str, str], pr: Merged | None, source: str) -> None:
    """Refuse un dossier qui n'est plus au lot : l'outil qui l'a créé a pu le redonner."""
    head, branch = entry["HEAD"], entry.get("branch")
    if pr is None:
        if branch is not None:
            raise Refusal(f"sans `--pr`, le dossier est sur une branche : {branch}")
        if read(run, "git", "merge-base", "--is-ancestor", head, source, accepted=(0, 1))[0]:
            raise Refusal(f"`{source}` ne contient pas la tête du dossier, {head[:7]}")
        return
    if branch not in (None, f"refs/heads/{pr.branch}"):
        raise Refusal(f"le dossier est sur une autre branche que `{pr.branch}` : {branch}")
    if head != pr.head:
        raise Refusal(f"la tête du dossier, {head[:7]}, n'est pas la tête mergée, {pr.head[:7]}")


def check_content(run: Run, folder: str) -> None:
    """Refuse un dossier modifié ou qui porte un lien."""
    # Sans `core.longpaths`, git avertit et passe sur un fichier non suivi au-delà de 260
    # caractères : le dossier se lirait propre.
    status = ("status", "--porcelain", "--untracked-files=normal", "--ignore-submodules=none")
    if read(run, "git", "-c", "core.longpaths=true", "-C", folder, *status)[1]:
        raise Refusal(f"dossier modifié, ou avec un fichier non suivi : {folder}")
    if not detector_sees():
        raise Refusal(f"détecteur de liens aveugle : il ne voit pas {WITNESS}")
    try:
        found = links(folder)
    except OSError as error:
        raise Refusal(f"dossier illisible : {error}") from error
    if found:
        raise Refusal(f"liens à retirer d'abord — le lien, pas sa cible : {', '.join(found)}")


def checked_folder(run: Run, asked: str, pr: Merged | None, source: str) -> str:
    """Le chemin enregistré du dossier `asked`, toutes vérifications passées, sinon refus."""
    listed = worktrees(run)
    entry = at(asked, listed)
    if entry is None:
        raise Refusal(f"aucun worktree enregistré à {asked}")
    folder = entry["worktree"]
    if entry is listed[0]:
        raise Refusal(f"{folder} est le clone principal")
    if Path(normal(os.getcwd())).is_relative_to(normal(folder)):
        raise Refusal(f"le répertoire courant est dans {folder}")
    # Sous un dossier ignoré, git emporterait un worktree imbriqué et son travail sans le dire.
    root = Path(normal(folder))
    nested = [e["worktree"] for e in listed if root in Path(normal(e["worktree"])).parents]
    if nested:
        raise Refusal(f"{folder} contient un autre worktree : {', '.join(nested)}")
    check_identity(run, entry, pr, source)
    check_content(run, folder)
    return folder


# ─── Supprimer ───────────────────────────────────────────────────────────────────────────────────


def purge(folder: str) -> None:
    """Supprime ce qui peut l'être de `folder`, en chemin long et sans lever."""

    def force(function: Callable[[str], object], path: str, _: object) -> None:
        # Un fichier en lecture seule ne se supprime pas sous Windows. Les autres échecs se lisent
        # sur ce qui reste.
        if function in (os.unlink, os.rmdir):
            try:
                os.chmod(path, stat.S_IRWXU)
                function(path)
            except OSError:
                pass

    handler: dict[str, Any] = {"onexc" if sys.version_info >= (3, 12) else "onerror": force}
    shutil.rmtree(long_path(folder), **handler)


def leftover(folder: str) -> Outcome:
    """Ce qui reste de `folder` sur le disque ; un dossier illisible compte pour un fichier."""
    root = long_path(folder)
    if not os.path.lexists(root):
        return True, f"dossier {folder} : supprimé"
    rest: list[object] = []
    for _, _, files in os.walk(root, onerror=rest.append):
        rest += files
    if rest:
        return False, f"dossier {folder} : {len(rest)} fichier(s) restent sur le disque"
    return True, f"dossier {folder} : retiré ; reste un dossier vide, tenu par un programme"


def remove_folder(run: Run, folder: str) -> Outcome:
    """Retire le worktree `folder`, puis finit ce que git a laissé.

    Raises:
        Refusal: git a refusé le retrait avant d'y toucher : un worktree verrouillé, par exemple.
    """
    code, _, motif = attempt(run, "git", "worktree", "remove", folder)
    if code:
        try:
            refused = at(folder, worktrees(run)) is not None
        except Refusal as unreadable:
            return False, f"dossier {folder} : état inconnu — {motif} ; {unreadable}"
        if refused and code == GIT_DIES:
            raise Refusal(motif)
        if refused:
            return False, f"dossier {folder} : encore enregistré, peut-être entamé — {motif}"
        # Désenregistré, git échoue encore sur un chemin trop long ou un fichier tenu.
        purge(folder)
    return leftover(folder)


def not_merged(merged: str, head: str) -> str:
    """Pourquoi garder une branche en `head` quand la forge a mergé `merged` ; vide si rien."""
    return "" if head == merged else f"sa tête, {head[:7]}, n'est pas la tête mergée, {merged[:7]}"


def not_in_source(run: Run, source: str, scaffold: str, head: str) -> str:
    """Pourquoi garder l'échafaudage `scaffold`, en `head` ; vide si `source` le contient."""
    code, _, motif = attempt(run, "git", "merge-base", "--is-ancestor", head, source)
    if code == 1:
        return f"commits hors de la source : `git log --oneline {source}..{scaffold}`"
    return motif if code else ""


def delete_branch(run: Run, branch: str, objection: Callable[[str], str]) -> Outcome:
    """Supprime la branche locale `branch`, sauf si `objection` rend, pour sa tête, un motif de la
    garder."""
    # Le nom entier : `branch` seul désignerait d'abord un tag homonyme.
    ref = f"refs/heads/{branch}"
    code, out, reason = attempt(run, "git", "rev-parse", "--verify", "--quiet", ref)
    if code == 1:
        return True, f"branche {branch} : absente en local"
    head = out.strip()
    if code == 0:
        reason = objection(head)
    if not reason:
        code, _, reason = attempt(run, "git", "branch", "-D", branch)
        if code == 0:
            return True, f"branche {branch} : supprimée (était {head[:7]})"
    return False, f"branche {branch} : gardée — {reason}"


def tidy(
    run: Run, number: str | None, asked: str | None, source: str, scaffolds: Sequence[str]
) -> Iterator[Outcome]:
    """Les gestes, un par un, au fur et à mesure.

    Raises:
        Refusal: une vérification ne tient pas ; toujours avant le premier geste rendu.
    """
    read(run, "git", "fetch", "--quiet", "origin")
    # Un SHA : la source peut nommer la branche de la PR, que le rangement supprime.
    commit = ("git", "rev-parse", "--verify", f"{source}^{{commit}}")
    source = read(run, *commit)[1].strip()
    pr = merged_pr(run, number) if number else None
    if asked:
        yield remove_folder(run, checked_folder(run, asked, pr, source))
    if pr:
        yield delete_branch(run, pr.branch, partial(not_merged, pr.head))
    for scaffold in scaffolds:
        yield delete_branch(run, scaffold, partial(not_in_source, run, source, scaffold))


# ─── Appeler ─────────────────────────────────────────────────────────────────────────────────────


def shaped(pattern: str, expected: str) -> Callable[[str], str]:
    """Type argparse : une valeur entière de la forme `pattern`, dite `expected` dans l'erreur."""

    def check(value: str) -> str:
        if not re.fullmatch(pattern, value):
            raise argparse.ArgumentTypeError(f"{expected} attendu, pas {value!r}")
        return value

    return check


def build_parser() -> argparse.ArgumentParser:
    """La PR, le dossier, la source, puis les échafaudages."""
    parser = argparse.ArgumentParser(
        prog="nettoie-lot.py",
        description=__doc__,
        formatter_class=argparse.RawDescriptionHelpFormatter,
    )
    parser.add_argument("--pr", type=shaped("[0-9]+", "numéro de PR"), metavar="<N>")
    # Vide, il serait passé sous silence, et le reste supprimé.
    parser.add_argument("--worktree", type=shaped(".+", "chemin"), metavar="<chemin>")
    parser.add_argument(
        "--source",
        type=shaped("[^-].*", "référence git"),
        default="origin/main",
        metavar="<ref>",
    )
    # Tout autre nom est refusé : la source contient `main`, qui partirait.
    scaffold = shaped("(claude/|worktree-agent-).+", "nom d'échafaudage")
    parser.add_argument("scaffolds", nargs="*", type=scaffold, metavar="<échafaudage>")
    return parser


def main(argv: Sequence[str], run: Run = default_run) -> int:
    """Point d'entrée ; voir le module pour les sorties."""
    parser = build_parser()
    try:
        args = parser.parse_args(argv)
        if not (args.pr or args.worktree or args.scaffolds):
            parser.error("rien à ranger : --pr, --worktree ou un échafaudage")
    except SystemExit:
        # L'aide sort en 2 comme un appel mal formé : elle n'a rien rangé.
        return 2
    tidied = True
    try:
        for done, line in tidy(run, args.pr, args.worktree, args.source, args.scaffolds):
            tidied = tidied and done
            print(line, flush=True)
    except Refusal as refusal:
        print(f"refus — {refusal}")
        return 2
    return 0 if tidied else 1


if __name__ == "__main__":
    # Sur un poste dont la page de code est cp1252, Python écrit un tube dans cet encodage.
    for stream in (sys.stdout, sys.stderr):
        if isinstance(stream, io.TextIOWrapper):
            stream.reconfigure(encoding="utf-8")
    sys.exit(main(sys.argv[1:]))
