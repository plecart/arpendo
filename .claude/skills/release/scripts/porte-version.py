"""Portes d'une version : ce qu'elle contiendrait, son brouillon avant le tag, son déploiement avant
la publication.

Usage :
    python porte-version.py matiere
    python porte-version.py brouillon <tag> <sha>
    python porte-version.py deploiement <tag>

Chaque sous-commande lit `gh` et `git`, n'écrit jamais rien, et porte sa condition dans son code de
sortie, pour se chaîner par `&&` :

- 0 : condition tenue — pour `matiere`, une PR touche autre chose que documentation et pipeline ;
- 1 : un ou plusieurs défauts, un par ligne — pour `matiere`, aucune version due ;
- 2 : « refus — <motif> » quand une lecture est impossible, appel mal formé, ou aide demandée.

**Deux versions de départ.** Un tag dont le déploiement échoue reste en place, sa page en brouillon.
Le numéro suivant se compte depuis le plus haut tag ; ce que la version contient et le « Depuis la »
de sa page partent de la plus haute version publiée.

**Ce qu'il ne prouve pas.** Il ne récupère rien : il lit les tags et `origin/main` que le dernier
`git fetch origin --tags` a laissés, à lancer d'abord. De la page, il juge la forme, jamais si elle
dit vrai. `matiere` attribue à une PR tout ce qui sépare son dernier commit de celui de la PR
précédente, un commit poussé sans PR compris.

Python 3.11 ou plus, bibliothèque standard seule ; `gh` authentifié et `git`, lancé depuis le dépôt.
"""

import argparse
import io
import json
import re
import subprocess
import sys
from collections.abc import Callable, Container, Iterator, Sequence
from contextlib import contextmanager
from typing import Any, NamedTuple

Run = Callable[[Sequence[str]], subprocess.CompletedProcess[bytes]]
# Ce que rend une sous-commande : la condition tenue ou non, et les lignes à imprimer.
Verdict = tuple[bool, list[str]]
Version = tuple[int, int, int]

# Nommée en entier : `origin/main` nu désignerait d'abord un tag ou une branche locale de ce nom.
MAIN = "refs/remotes/origin/main"
TAG = re.compile(r"v(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)")
FULL_SHA = re.compile(r"[0-9a-f]{40}")
PR_LIMIT = 1000
# `gh` rend les releases les plus récentes d'abord : tronquée, la liste ne perd que les anciennes.
RELEASE_LIMIT = 1000
# Le job de `ci.yml` qui publie les images que le déploiement tire.
PUBLICATION_JOB = "Publication des images sur ghcr.io"
# Documentation et pipeline : ce qui, changé seul, ne fait pas une version.
UNRELEASED_FOLDERS = ("documents/", ".claude/", ".github/", "essais/")
UNRELEASED_ROOT_FILES = {
    "justfile",
    "skills-lock.json",
    ".mcp.json",
    ".gitignore",
    ".gitattributes",
}
# Ce qu'un titre peut porter sans rien dire de la version.
BARE_TITLE = re.compile(r"arpendo|\bversion\b|\brelease\b|\bv?[0-9.]+|\bv\b|[\W_]", re.IGNORECASE)
PLAYERS = "**Pour les joueurs**"
SERVER = "**Côté serveur**"
NO_APK = re.compile(r"Pas d['’]APK\b")
DELIVERED = re.compile(r"Livré par #[0-9]+")
# Le pied de page, qui suit la dernière section sans en faire partie.
FOOTER = re.compile(rf"{NO_APK.pattern}|Livré par\b")


class Refusal(Exception):
    """Une sortie de `gh` ou de `git` inutilisable, ou une condition qui ne se juge pas ; le message
    est le motif, en une ligne."""


class Release(NamedTuple):
    """Une release de la forge, publiée ou en brouillon."""

    title: str
    body: str
    is_draft: bool
    is_prerelease: bool
    target: str
    has_apk: bool


def default_run(cmd: Sequence[str]) -> subprocess.CompletedProcess[bytes]:
    """Lance `cmd` et capture ses sorties en octets, hors de la page de code de la console."""
    return subprocess.run(list(cmd), capture_output=True, check=False)


def error_line(done: subprocess.CompletedProcess[bytes]) -> str:
    """La sortie d'erreur, ramenée à une ligne."""
    return " ".join(done.stderr.decode("utf-8", "replace").split())


def launch(run: Run, *cmd: str, codes: Container[int] = (0,)) -> subprocess.CompletedProcess[bytes]:
    """`cmd`, lancé et sorti sur l'un des `codes`.

    Raises:
        Refusal: la commande ne se lance pas, ou sort sur un autre code.
    """
    try:
        done = run(cmd)
    except OSError as error:
        raise Refusal(f"`{cmd[0]}` ne se lance pas : {error}") from error
    if done.returncode not in codes:
        raise Refusal(f"`{' '.join(cmd)}` a échoué ({done.returncode}) : {error_line(done)}")
    return done


def output(run: Run, *cmd: str) -> str:
    """La sortie standard de `cmd`, décodée en UTF-8. Refuse comme `launch`."""
    return launch(run, *cmd).stdout.decode("utf-8", "replace")


@contextmanager
def reading(what: str) -> Iterator[None]:
    """Refuse la réponse JSON de `what` quand le bloc n'y trouve pas la forme qu'il lit."""
    try:
        yield
    except (AttributeError, KeyError, TypeError, ValueError) as error:
        raise Refusal(
            f"`{what}` ne rend pas la forme attendue : {type(error).__name__} {error}"
        ) from error


def dotted(version: Version) -> str:
    """`X.Y.Z`, sans le « v » du tag."""
    return ".".join(map(str, version))


def parse_tag(tag: str) -> Version | None:
    """La version d'un tag `vX.Y.Z`, ou `None` s'il n'a pas cette forme."""
    match = TAG.fullmatch(tag)
    return (int(match[1]), int(match[2]), int(match[3])) if match else None


def tag_defects(tag: str) -> list[str]:
    """Le défaut d'un tag mal formé."""
    return [] if parse_tag(tag) else [f"tag {tag!r} : vX.Y.Z attendu, sans zéro en tête"]


def tagged_versions(run: Run) -> list[Version]:
    """Les versions taguées sur le trunk, une au moins.

    Raises:
        Refusal: aucune, ou `git` en échec.
    """
    tags = output(run, "git", "tag", "--no-column", "--merged", MAIN).split()
    versions = [version for version in map(parse_tag, tags) if version]
    if not versions:
        raise Refusal(f"aucun tag vX.Y.Z sur {MAIN}")
    return versions


def last_published(run: Run, tagged: Sequence[Version]) -> Version:
    """La plus haute des versions `tagged` dont la release est publiée.

    Raises:
        Refusal: aucune, `gh` en échec, ou une réponse d'une autre forme.
    """
    query = f"--exclude-drafts --limit {RELEASE_LIMIT} --json tagName"
    cmd = ("gh", "release", "list", *query.split())
    text = output(run, *cmd)
    with reading(" ".join(cmd)):
        published = {parse_tag(release["tagName"]) for release in json.loads(text)}
    versions = [version for version in tagged if version in published]
    if not versions:
        raise Refusal(f"aucune version publiée parmi les tags de {MAIN}")
    return max(versions)


def tag_commit(run: Run, tag: str) -> str:
    """Le commit que porte `tag`, annoté ou léger."""
    return output(run, "git", "rev-parse", "--verify", f"refs/tags/{tag}^{{commit}}").strip()


def is_ancestor(run: Run, older: str, newer: str) -> bool:
    """`older` est-il `newer` ou l'un de ses ancêtres ?"""
    done = launch(run, "git", "merge-base", "--is-ancestor", older, newer, codes=(0, 1))
    return done.returncode == 0


def merged_prs(run: Run) -> dict[str, str]:
    """« #<numéro> <titre> » de chaque PR mergée dans `main`, par son dernier commit réécrit.

    Raises:
        Refusal: `gh` en échec, ou une réponse d'une autre forme.
    """
    query = f"--state merged --base main --limit {PR_LIMIT} --json number,title,mergeCommit"
    cmd = ("gh", "pr", "list", *query.split())
    text = output(run, *cmd)
    with reading(" ".join(cmd)):
        return {
            pr["mergeCommit"]["oid"]: f"#{pr['number']} {pr['title']}" for pr in json.loads(text)
        }


def changed_files(run: Run, since: str, until: str) -> list[str]:
    """Les fichiers qui diffèrent de `since` à `until`, un renommage comptant ses deux noms.

    `git` plutôt que `gh pr list --json files`, qui s'arrête à 100 fichiers par PR. `diff-tree` et
    `-z` : ni la configuration de `diff` ni `core.quotePath` ne changent les noms rendus.
    """
    names = output(run, "git", "diff-tree", "-r", "-z", "--name-only", since, until)
    return names.split("\0")[:-1]


def is_released(path: str) -> bool:
    """Le fichier est-il du produit, donc hors documentation et pipeline ?"""
    return not (
        path.startswith(UNRELEASED_FOLDERS) or path in UNRELEASED_ROOT_FILES or path.endswith(".md")
    )


def top_folders(files: Sequence[str]) -> str:
    """Les dossiers de premier niveau distincts des fichiers, triés."""
    folders = {path.partition("/")[0] if "/" in path else "racine" for path in files}
    return ", ".join(sorted(folders))


def matiere(run: Run, args: argparse.Namespace) -> Verdict:
    """`matiere` : les PR mergées depuis la dernière version publiée, et si l'une touche le produit.

    Raises:
        Refusal: une lecture impossible, ou une plage que les PR lues ne couvrent pas.
    """
    tagged = tagged_versions(run)
    highest, published = max(tagged), last_published(run, tagged)
    tag = f"v{dotted(published)}"
    since = f"refs/tags/{tag}"
    commits = output(run, "git", "rev-list", "--reverse", f"{since}..{MAIN}").split()
    prs = merged_prs(run)
    merges = [sha for sha in commits if sha in prs]
    if len(prs) >= PR_LIMIT and len(merges) == len(prs):
        raise Refusal(f"plus de {PR_LIMIT} PR depuis {tag} : la liste serait tronquée")
    if commits and commits[-1] not in prs:
        raise Refusal(f"{MAIN} porte des commits après la dernière PR lue, jusqu'à {commits[-1]}")
    lines = [f"{tag} {tag_commit(run, tag)}"]
    if highest > published:
        lines.append(
            f"v{dotted(highest)} taguée mais non publiée : si son déploiement est vert, la publier "
            "d'abord ; sinon son contenu est à reprendre, et le numéro suivant se compte d'elle"
        )
    released = 0
    for sha in merges:
        files = changed_files(run, since, sha)
        lines.append(f"{prs[sha]} — {top_folders(files)}")
        released += any(map(is_released, files))
        since = sha
    lines.append(
        f"à juger : {released} PR touchent le produit"
        if released
        else "aucune version due : documentation et pipeline seules"
    )
    return released > 0, lines


def latest_run(run: Run, workflow: str, *selector: str) -> dict[str, Any] | None:
    """Le run le plus récent de `workflow` que retient `selector`, ou `None`.

    Raises:
        Refusal: `gh` en échec, ou une réponse d'une autre forme.
    """
    fields = "databaseId,status,conclusion,createdAt,headSha"
    cmd = ("gh", "run", "list", "--workflow", workflow, *selector, "--json", fields)
    text = output(run, *cmd)
    with reading(" ".join(cmd)):
        runs = [{field: seen[field] for field in fields.split(",")} for seen in json.loads(text)]
        # GitHub rend `createdAt` en UTC à la seconde : l'ordre des chaînes est celui du temps.
        return max(runs, key=lambda seen: seen["createdAt"], default=None)


def run_defects(workflow: str, found: dict[str, Any] | None) -> list[str]:
    """Le défaut d'un run absent, en cours ou rouge."""
    if found is None:
        return [f"{workflow} : aucun run"]
    if (found["status"], found["conclusion"]) == ("completed", "success"):
        return []
    state = f"{found['status']} {found['conclusion']}".strip()
    return [f"{workflow} : run {found['databaseId']} {state}, completed success attendu"]


def publication_defects(run: Run, run_id: int) -> list[str]:
    """Le défaut d'un run de CI qui n'a pas publié les images.

    Raises:
        Refusal: `gh` en échec, ou une réponse d'une autre forme.
    """
    cmd = ("gh", "run", "view", str(run_id), "--json", "jobs")
    text = output(run, *cmd)
    with reading(" ".join(cmd)):
        jobs = {job["name"]: job["conclusion"] for job in json.loads(text)["jobs"]}
    conclusion = jobs.get(PUBLICATION_JOB, "absent")
    if conclusion == "success":
        return []
    return [f"ci.yml : run {run_id}, job « {PUBLICATION_JOB} » {conclusion}, success attendu"]


def ci_defects(run: Run, sha: str) -> list[str]:
    """Le défaut de la CI du push de `sha` : pas verte, ou sans images publiées."""
    found = latest_run(run, "ci.yml", "--commit", sha, "--event", "push")
    defects = run_defects("ci.yml", found)
    if defects or found is None:
        return defects
    return publication_defects(run, found["databaseId"])


def read_release(run: Run, tag: str) -> Release | None:
    """La release de `tag`, brouillon compris, ou `None` si la forge n'en a pas.

    Raises:
        Refusal: `gh` en échec, ou une réponse d'une autre forme.
    """
    fields = "name,body,isDraft,isPrerelease,targetCommitish,assets"
    cmd = ("gh", "release", "view", tag, "--json", fields)
    done = launch(run, *cmd, codes=(0, 1))
    if done.returncode == 1:
        if error_line(done) == "release not found":
            return None
        raise Refusal(f"`{' '.join(cmd)}` a échoué (1) : {error_line(done)}")
    with reading(" ".join(cmd)):
        release = json.loads(done.stdout.decode("utf-8", "replace"))
        return Release(
            title=release["name"].strip(),
            body=release["body"],
            is_draft=release["isDraft"],
            is_prerelease=release["isPrerelease"],
            target=release["targetCommitish"],
            has_apk=any(asset["name"].lower().endswith(".apk") for asset in release["assets"]),
        )


def draft_defects(tag: str, release: Release, sha: str | None) -> list[str]:
    """Les défauts d'une release qui n'est plus en brouillon, ou vise un autre commit que `sha`."""
    defects = [] if release.is_draft else [f"release {tag} : déjà publiée, un brouillon attendu"]
    if sha is not None and release.target != sha:
        defects.append(f"release {tag} : vise {release.target}, pas {sha}")
    return defects


def title_defects(title: str, version: str) -> list[str]:
    """Les défauts du titre de la page."""
    defects = []
    if not re.search(rf"(?<![0-9.]){re.escape(version)}(?!\.?[0-9])", title):
        defects.append(f"titre « {title} » : ne porte pas {version}")
    if not BARE_TITLE.sub("", title):
        defects.append(f"titre « {title} » : réduit au numéro, dire ce que la version apporte")
    return defects


def section_defects(body: str, previous: str) -> list[str]:
    """Les sections de la page qui manquent, sont vides ou dans le désordre."""
    marks = {
        f"Depuis la {previous} :": rf".*\b(?i:depuis) la v?{re.escape(previous)}\s*:.*",
        PLAYERS: re.escape(PLAYERS),
        SERVER: re.escape(SERVER),
    }
    # Les lignes de chaque section, dans l'ordre de la page ; la première ligne qui l'ouvre compte.
    sections: dict[str, list[str]] = {}
    content: list[str] = []
    for line in map(str.strip, body.splitlines()):
        opened = (name for name, mark in marks.items() if re.fullmatch(mark, line))
        name = next((name for name in opened if name not in sections), None)
        if name:
            content = sections[name] = []
        elif not FOOTER.match(line):
            content.append(line)
    defects = [f"page : la ligne « {name} » manque" for name in marks if name not in sections]
    if list(sections) != [name for name in marks if name in sections]:
        defects.append(f"page : sections dans le désordre, attendu {' puis '.join(marks)}")
    defects += [
        f"page : la section « {name} » est vide"
        for name in (PLAYERS, SERVER)
        if name in sections and not re.search(r"\w", "".join(sections[name]))
    ]
    return defects


def page_defects(title: str, body: str, version: str, previous: str, has_apk: bool) -> list[str]:
    """Ce qui manque à la page de `version`, qui part de la version publiée `previous`, toutes deux
    sans « v »."""
    defects = title_defects(title, version)
    if not body.strip():
        return [*defects, "page vide"]
    defects += section_defects(body, previous)
    says_no_apk = any(NO_APK.match(line.strip()) for line in body.splitlines())
    if says_no_apk == has_apk:
        defects.append("page : un APK joint, ou la ligne « Pas d'APK », et un seul des deux")
    if not DELIVERED.search(body):
        defects.append("page : aucune mention « Livré par #N »")
    return defects


def brouillon(run: Run, args: argparse.Namespace) -> Verdict:
    """`brouillon <tag> <sha>` : le tag, le commit, sa CI et la page, avant de poser le tag.

    Raises:
        Refusal: une lecture impossible.
    """
    tag, sha = args.tag, args.sha
    version = parse_tag(tag)
    defects = tag_defects(tag)
    if not FULL_SHA.fullmatch(sha):
        defects.append(f"commit {sha!r} : 40 hexadécimaux attendus")
    if version is None or defects:
        return False, defects
    tagged = tagged_versions(run)
    major, minor, patch = highest = max(tagged)
    highest_tag = f"v{dotted(highest)}"
    steps = [(major, minor, patch + 1), (major, minor + 1, 0), (major + 1, 0, 0)]
    if version not in steps:
        expected = ", ".join(f"v{dotted(step)}" for step in steps)
        defects.append(f"tag {tag} : ne suit pas {highest_tag}, attendu {expected}")
    if not is_ancestor(run, sha, MAIN):
        defects.append(f"commit {sha} : pas un ancêtre de {MAIN}")
    # Un déploiement raté pour une cause passagère se relance, il ne se retague pas.
    highest_commit = tag_commit(run, highest_tag)
    if sha == highest_commit or not is_ancestor(run, highest_commit, sha):
        defects.append(f"commit {sha} : ne descend pas de {highest_tag}, un commit de plus attendu")
    defects += ci_defects(run, sha)
    release = read_release(run, tag)
    if release is None:
        defects.append(f"release {tag} : absente")
    else:
        defects += draft_defects(tag, release, sha)
        if release.is_prerelease != (version[0] == 0):
            defects.append(f"release {tag} : préversion si et seulement si X vaut 0")
        previous = dotted(last_published(run, tagged))
        defects += page_defects(
            release.title, release.body, dotted(version), previous, release.has_apk
        )
    return not defects, defects or [f"{tag} : brouillon en ordre sur {sha}"]


def deploiement(run: Run, args: argparse.Namespace) -> Verdict:
    """`deploiement <tag>` : le run de déploiement du tag, avant de publier la release.

    Raises:
        Refusal: une lecture impossible.
    """
    tag = args.tag
    if defects := tag_defects(tag):
        return False, defects
    found = latest_run(run, "deploy.yml", "--branch", tag)
    defects = run_defects("deploy.yml", found)
    # Un retour arrière a pu suivre ce run : le serveur sert alors une autre version.
    current = latest_run(run, "deploy.yml", "--status", "success")
    if not defects:
        defects = run_defects("deploy.yml", current)
    if not defects and found and current and current["databaseId"] != found["databaseId"]:
        defects.append(f"tag {tag} : plus en service, run {current['databaseId']} déployé depuis")
    release = read_release(run, tag)
    if release is None:
        defects.append(f"release {tag} : absente")
    else:
        defects += draft_defects(tag, release, found["headSha"] if found else None)
    if defects or found is None:
        return False, defects
    return True, [f"{tag} : déployée par le run {found['databaseId']} sur {found['headSha']}"]


def build_parser() -> argparse.ArgumentParser:
    """Les sous-commandes ; chacune pose sa porte, `gate`."""
    parser = argparse.ArgumentParser(
        prog="porte-version.py",
        description=__doc__,
        formatter_class=argparse.RawDescriptionHelpFormatter,
    )
    commands = parser.add_subparsers(required=True)
    commands.add_parser("matiere").set_defaults(gate=matiere)
    draft_parser = commands.add_parser("brouillon")
    draft_parser.add_argument("tag", metavar="<tag>")
    draft_parser.add_argument("sha", metavar="<sha>")
    draft_parser.set_defaults(gate=brouillon)
    deployment_parser = commands.add_parser("deploiement")
    deployment_parser.add_argument("tag", metavar="<tag>")
    deployment_parser.set_defaults(gate=deploiement)
    return parser


def main(argv: Sequence[str], run: Run = default_run) -> int:
    """Point d'entrée ; voir le module pour les sous-commandes et les sorties."""
    try:
        args = build_parser().parse_args(argv)
    except SystemExit:
        # L'aide sort en 2 comme un appel mal formé : en 0, `… --help && git push …` pousserait.
        return 2
    try:
        held, lines = args.gate(run, args)
    except Refusal as refusal:
        print(f"refus — {refusal}")
        return 2
    print("\n".join(lines))
    return 0 if held else 1


if __name__ == "__main__":
    # Sous une page de code cp1252, Python écrirait les accents d'un tube dans cet encodage.
    for stream in (sys.stdout, sys.stderr):
        if isinstance(stream, io.TextIOWrapper):
            stream.reconfigure(encoding="utf-8")
    sys.exit(main(sys.argv[1:]))
