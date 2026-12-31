"""Porte de merge vers le trunk : le trunk que le run a réellement fusionné, la conversation de
la PR depuis le relevé du verdict d'avant-go, et la fiche de la PR.

Usage :
    python porte-merge.py trunk <run> <base> <tête>
    python porte-merge.py conversation <PR> [--releve]
    python porte-merge.py fiche <PR>

`cycle-pr` Étape 7, « Le go, puis le merge » : en vague, une PR change pendant l'attente du go,
entre autres par le trunk et par la conversation. Chaque sous-commande est un **prédicat** :
son code de sortie porte la condition, et `&&` la rend bloquante (`references/merge.md`, « Une
porte est une commande dont le code de sortie porte la condition »). `gh` et `git` sont lus en
octets, décodés en UTF-8 explicitement, jamais par la page de code de la console.

Sortie, commune aux sous-commandes : 0 à jour / inchangée / en ordre ; 1 périmé / changée /
défaut ; 2 refus, « refus — <motif> » en une ligne sur la sortie standard, appel mal formé, usage
sur la sortie d'erreur, ou aide demandée — l'aide n'est pas un verdict : `… --help && gh pr merge …`
ne merge pas.

**Les entrées que l'appelant tape**, et ce qui lie chacune à l'artefact qu'elle désigne. Une
entrée que rien ne lie fait passer la porte sur une valeur mal tapée ou périmée : c'est la classe
d'un constat de relecture. Dénombrées avant son
correctif, sur `8a6332a`, dans l'usage de `trunk` et `conversation` : 6 entrées, 4 liées à rien —
`trunk <run>`, dont le `headSha` n'était comparé qu'à sa propre trace, jamais à la tête que la
porte merge ; `-h` de chaque sous-commande, qui sortait en 0 ; `--releve`, qui sort en 0 sans
juger. Depuis, 9, que recompte `.claude/tests/test_porte_merge.py` :

- `trunk <run>` : son `headSha` doit égaler `<tête>` ;
- `trunk <tête>` : 40 hexadécimaux, la valeur même que la porte passe à `--match-head-commit` — ce
  dernier lien est à l'appelant, qui passe le même SHA à `trunk` puis à `gh pr merge` (`cycle-pr`
  Étape 7) ;
- `trunk <base>` : `origin/<base>` doit égaler le trunk que chaque job a fusionné, et n'avoir pas
  changé `.github/workflows/` depuis le trunk du déclenchement ; son nom n'est pas confronté à la
  base de la PR, qu'aucun des 17 champs de `gh run view --json` ne rend (gh 2.94.0, relevé le
  2026-10-29) ;
- `conversation <PR>` : le relevé se lit dans le body de cette même PR ;
- `fiche <PR>` : liée par l'appelant, qui passe le même numéro à `gh pr merge` ;
- `-h` de chaque sous-commande, comme du script : sort en 2 ;
- `conversation --releve` : un mode, pas un verdict, qui sort en 0 sans juger — liée à rien, à
  dessein : elle ne se chaîne jamais par `&&`.

**`trunk <run> <base> <tête>`** — le trunk que chaque job a fusionné à la tête visée, et la
définition du workflow que le run a jouée. Il lit `gh run
view <run> --json status,headSha,jobs`, puis `gh run view <run> --log`, une ligne
`<job>\\t<step>\\t<horodatage> <texte>` par ligne de journal — les 2 358 lignes du run 40769309165
ont cette forme (relevé le 2026-10-29, gh 2.94.0) —, et `git rev-parse --verify
refs/remotes/origin/<base>`. La référence de suivi se nomme en entier : `origin/<base>` nu
désignerait d'abord une étiquette ou une branche locale du même nom s'il en existait
(gitrevisions(7), « <refname> », git 2.47.1). Il refuse un run qui n'est pas `completed`, dont le
`headSha` n'est pas `<tête>` — un run sur la tête A ne prouve rien d'un merge de la tête B, poussée
depuis —, ou dont aucun job n'a tourné. Pour chaque job dont la conclusion n'est pas `skipped`, il
cherche dans son journal la ligne de fusion, que chaque job d'un run de PR écrit après avoir
fusionné la tête au trunk courant :

    Fusion explicite : <commit> Merge <tête> into <trunk> (workflow <sha>)

— quatre SHA complets : le commit construit ; son second parent, la tête de la PR ; son premier
parent, le trunk fusionné, le **trunk éprouvé** ; le `GITHUB_SHA` du run, la référence de fusion
que la forge a calculée au déclenchement, dont le run a lu la définition du workflow. Relevée sur
le run 42515735475 d'une PR jetable (job Back, tentative 1, le 2026-11-08) :

    Fusion explicite : d5fcf7a5d87e20efde7ca0c5a32fdce58791a8a2 Merge ddacc6fb537a5fe77f4a99993d217bc4f95b95e1 into a580599b224424c1a2c1a1253e74cf1ba0f0f9cb (workflow 353b5a0b6ea5501c7c2d0941f5ed8a3a421da7c0)

La ligne se
cherche par job, quel que soit son step : `gh` range le journal entier d'un job sous
`UNKNOWN STEP` quand il ne sait pas l'associer à ses steps (`erreurs-ci.py`, « Le journal entier
d'un job ») ;
l'horodatage ôté, le préfixe se teste sur le texte débarrassé de ses blancs. Il refuse un job qui a
tourné sans ligne de fusion — arrêté avant son pas de fusion, run d'un `push`, qui ne fusionne
rien, ou d'un workflow d'avant la fusion explicite, dont le journal ne porte que la ligne de
checkout de la forge, `HEAD is now at <court> Merge <tête> into <trunk>`, et que seule une
fermeture-réouverture relance sous la fusion explicite —, ou avec
plusieurs ; une ligne d'une autre forme, un SHA abrégé compris ; une tête autre que le `headSha`
du run ; des jobs qui nomment des workflows différents, quand un run n'a qu'un `GITHUB_SHA`.

La définition se juge sur le trunk du déclenchement, le premier parent du workflow, lu par
`gh api repos/{owner}/{repo}/commits/<sha>`, champ `parents` — pour `009f459`, la référence de
fusion qu'a extraite le run 40769309165, le trunk `3e24919…` puis la tête `8d0200c…` (relevé le
2026-11-08, gh 2.94.0) —, puis par `git diff --quiet <ce parent> <origin/<base>> --
.github/workflows/` : 0 sans changement, 1 avec, 128 sur un objet inconnu, un autre code que 0 ou 1
refusé (mesuré le 2026-11-08, git 2.47.1 ; ni `diff.external` ni un pilote de diff ne changent ce
code). Un `gh run rerun` garde le `GITHUB_SHA` du déclenchement, donc sa définition (doc GitHub
« Re-running workflows and jobs » et « Workflows », lues le 2026-11-08) : si le trunk a changé
`.github/workflows/` depuis, la sortie 1 nomme la fermeture-réouverture comme relance.

Sortie 0 si le trunk de chaque job égale `origin/<base>` et si la définition est à jour, 1 sinon,
trunks différents entre jobs compris — chaque job fusionne le trunk de son propre démarrage. Il
rend une ligne par job, `<job> : construit <commit>, trunk <sha> — à jour|périmé`, une ligne de la
définition, `workflow <sha>, déclenché sur le trunk <sha> : <à jour, ou la relance à faire>`, puis
`trunk éprouvé <sha> — run <run>, workflow <sha> : à jour|périmé (origin/<base> = <sha>)`, qui
nomme chaque trunk distinct quand les jobs divergent.

**`conversation <PR> [--releve]`** — la conversation n'a pas bougé depuis le relevé. Il lit
`gh pr view <PR> --json body,comments,reviews` et compte chaque commentaire, daté par `createdAt`,
et chaque revue **soumise**, datée par `submittedAt` : `gh` exporte chaque revue, en attente
comprise, `submittedAt` alors à `null`, et pagine les deux listes (cli/cli v2.94.0, lu le
2026-10-29 : `api/export_pr.go`, champ `reviews` ; `api/queries_pr_review.go`,
`SubmittedAt *time.Time`, et `DisplayableReviews`, qui écarte les `PENDING` de l'affichage
seulement ; `pkg/cmd/pr/shared/finder.go`, `preloadPrComments` et `preloadPrReviews`). Un
horodatage a la forme que GitHub rend, `2026-10-14T17:52:41Z` — relevée le 2026-10-29 —,
fraction de seconde admise ; il se compare en `datetime`, jamais en chaîne.

`--releve` imprime la ligne de relevé, et sort en 0 :

    Conversation : <k> commentaires et revues, dernier <horodatage le plus récent | aucun>

C'est cette ligne, copiée telle quelle aux Notes du body, que la porte relit : même règle de compte
des deux côtés. Sans `--releve`, il lit la **dernière** ligne du body qui s'ouvre par `Conversation
: ` — des verdicts successifs s'y empilent —, et refuse si elle manque ou n'a pas cette forme. 1 si
le compte actuel diffère de `<k>` ou si un élément est postérieur à `dernier`, chacun nommé, du plus
ancien au plus récent, `commentaire|revue de <login> à <horodatage> : <première ligne>` — une revue
de commentaires en ligne n'a pas de texte, et sa ligne renvoie alors à `gh api --paginate
repos/{owner}/{repo}/pulls/<n>/comments`, qui les porte (10 revues sans texte, 10
commentaires en ligne de 10 revues distinctes, relevé le 2026-10-29) ; 0 sinon. Puis `PR <n> :
inchangée|changée depuis « <relevé> » — actuel : <k> commentaires et revues, dernier <horodatage |
aucun>`.

Le relevé se lit dans l'artefact, jamais dans un argument retapé : une lecture suivie d'une
seconde commande n'est pas une porte (`references/merge.md`, même section), et la valeur retapée
serait celle que la session croit, pas celle que le verdict a vue. L'incident d'origine :
une PR, verdict d'avant-go vers 17:35 UTC à 0 commentaire ; à 17:52:41 UTC, la passe
`repercussions` du merge d'une autre PR y dépose un « à ajuster » ; merge à 17:58:31 UTC derrière
`git merge-base --is-ancestor … && gh pr merge …`, qui ne le voyait pas — le texte contesté est
entré dans `main`.

**`fiche <PR>`** — aucune case vide sans suite au body, et des métadonnées conformes à
`.claude/pipeline.config.md`, « Métadonnées d'une PR ». Il lit `gh pr view <PR> --json`, puis `gh
api repos/{owner}/{repo}/issues/<N>`, qui rend aussi une PR, pour chaque issue que la PR ferme ou à
qui une case est reportée. Une case `- [ ]` hors bloc de code est admise si son texte, lignes de
suite comprises, finit par l'une de ces formes :

    — reportée à #<N>
    — écartée : <raison>

`#<N>` est ouverte, cite la PR dans son corps, et n'est ni la PR ni une issue qu'elle ferme : le
merge l'emporterait avec la case. Une ligne par défaut, tous rendus, puis `PR <n> : fiche en ordre`
ou `PR <n> : <k> défaut(s)`. La PR d'un bot est exemptée.

**Ce qu'il ne prouve pas.** `trunk` ne relance rien, et ne récupère pas `origin/<base>` : il
compare à la référence de suivi que le dernier `git fetch origin` a laissée, à lancer d'abord
(`cycle-pr` Étape 7). Un `gh run rerun` refait la fusion sur le trunk du moment, et
`gh run view <run> --log` rend la **dernière tentative** du run relancé — run 39559119382,
tentative 2 : mêmes octets qu'avec `--attempt 2`, et `--attempt 1` en rend d'autres (relevé le
2026-11-08, gh 2.94.0) ; une relance partielle y laisse aux jobs non relancés le journal de la
tentative précédente, donc leur ancien trunk. Que `--json jobs` rende la même tentative est **non
vérifié**. De la définition du workflow, il ne compare au trunk courant que
`.github/workflows/`. `conversation` ne juge pas ce que dit un
commentaire — un écart renvoie à sa lecture —, ne lit d'un élément que sa date de création ou de
soumission, si bien que l'édition d'un commentaire existant lui échappe, et ne prouve pas que le
relevé a été pris à l'heure du verdict, seulement qu'il est inscrit. `fiche` ne juge ni si le
milestone est celui des fichiers touchés, ni ce que vaut la raison d'une case écartée, ni si une
case cochée l'est à raison, ni le label d'état d'une issue fermée, qui se retire après le merge ;
un bloc de code qui mêle sa clôture à une citation (`>`) peut lui cacher une case.

Python 3.11 ou plus, bibliothèque standard seule ; `gh` authentifié et `git`, lancé depuis le
dépôt.
"""

import argparse
import io
import json
import re
import subprocess
import sys
import textwrap
from collections.abc import Callable, Container, Iterable, Sequence
from datetime import datetime
from pathlib import Path
from typing import Any, NamedTuple

Run = Callable[[Sequence[str]], subprocess.CompletedProcess[bytes]]
# Ce que rend une sous-commande : la condition tenue ou non, et les lignes à imprimer.
Verdict = tuple[bool, list[str]]

# `str.isdigit` accepte « ² » : un numéro, qui entre dans une commande, se lit en ASCII.
NUMBER = re.compile(r"[0-9]+")
# La forme que la forge rend d'un `headSha`, et que `--match-head-commit` reçoit.
FULL_SHA = re.compile(r"[0-9a-f]{40}")
FUSION = "Fusion explicite : "
# La ligne de fusion d'un job de PR (voir le module) : `<commit> Merge <tête> into <trunk>
# (workflow <sha>)`, quatre SHA complets.
FUSION_LINE = re.compile(
    rf"{FUSION}({FULL_SHA.pattern}) Merge ({FULL_SHA.pattern}) into ({FULL_SHA.pattern})"
    rf" \(workflow ({FULL_SHA.pattern})\)"
)
# Ce que la définition d'un run lit à son `GITHUB_SHA`, et qu'un `gh run rerun` rejoue tel quel.
WORKFLOWS = ".github/workflows/"
FRESHNESS = {True: "à jour", False: "périmé"}
STAMP = re.compile(r"[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}(?:\.[0-9]+)?Z")
RECORD = "Conversation : "
NO_ELEMENT = "aucun"
RECORD_LINE = re.compile(
    rf"{RECORD}([0-9]+) commentaires et revues, dernier ({NO_ELEMENT}|{STAMP.pattern})"
)
STABILITY = {True: "inchangée", False: "changée"}
CONFIG = Path(__file__).resolve().parents[3] / "pipeline.config.md"
# Le rôle de catégorie de chaque type conventional commit ; son label se lit dans `CONFIG`.
CATEGORY_OF_TYPE = {
    "feat": "enhancement",
    "chore": "enhancement",
    "refactor": "enhancement",
    "ci": "enhancement",
    "test": "enhancement",
    "fix": "bug",
    "docs": "documentation",
}
TITLE = re.compile(r"([a-z]+)(?:\([^)]+\))?!?: ")
LIST_ITEM = re.compile(r"(?:[-*+]|[0-9]+[.)])(?:\s+|$)")
EMPTY_BOX = re.compile(r"\[\s\](?:\s+|$)")
HEADING = re.compile(r"#{1,6}(?:\s|$)")
# Des accents graves suivis d'un autre sur la ligne sont du code en ligne, pas une clôture.
FENCE = re.compile(r"(`{3,})[^`]*$|(~{3,})")
DEFERRED = re.compile(r"— reportée à #([0-9]+)\.?$")
DISMISSED = re.compile(r"— écartée : .*\w")
BOX_FORMS = (
    "une case vide finit par « — reportée à #<N> », ouverte et qui cite la PR, ou par "
    "« — écartée : <raison> »"
)


class Refusal(Exception):
    """Une sortie de `gh` ou de `git` inutilisable, ou une condition qui ne se juge pas ; le message
    est le motif, en une ligne."""


class Fusion(NamedTuple):
    """Ce qu'un job a fusionné, lu sur sa ligne de fusion : le commit construit, son premier parent,
    et le commit dont le run a lu la définition du workflow."""

    job: str
    commit: str
    trunk: str
    workflow: str


class Element(NamedTuple):
    """Un commentaire ou une revue soumise de la PR."""

    kind: str
    login: str
    stamp: str
    at: datetime
    first_line: str


class Issue(NamedTuple):
    """Une issue que la PR ferme, ou à qui une case est reportée."""

    is_open: bool
    body: str
    labels: list[str]
    has_milestone: bool


class Sheet(NamedTuple):
    """La fiche d'une PR."""

    title: str
    body: str
    author: str
    by_bot: bool
    assignees: list[str]
    labels: list[str]
    has_milestone: bool
    closes: list[int]


def default_run(cmd: Sequence[str]) -> subprocess.CompletedProcess[bytes]:
    """Lance `cmd` et capture ses sorties **en octets** : ni le mode texte ni la page de code de
    la console ne touchent ce qui sort."""
    return subprocess.run(list(cmd), capture_output=True, check=False)


def launch(run: Run, *cmd: str, codes: Container[int] = (0,)) -> subprocess.CompletedProcess[bytes]:
    """`cmd`, lancé et sorti sur l'un des `codes`.

    Raises:
        Refusal: la commande ne se lance pas, ou sort sur un autre code — sa sortie d'erreur fait
            le motif, ramenée à une ligne.
    """
    try:
        done = run(cmd)
    except OSError as error:
        raise Refusal(f"`{cmd[0]}` ne se lance pas : {error}") from error
    if done.returncode not in codes:
        motif = " ".join(done.stderr.decode("utf-8", "replace").split())
        raise Refusal(f"`{' '.join(cmd)}` a échoué ({done.returncode}) : {motif}")
    return done


def output(run: Run, *cmd: str) -> str:
    """La sortie standard de `cmd`, décodée en UTF-8.

    Raises:
        Refusal: comme `launch`, la commande sortie autrement qu'en 0.
    """
    return launch(run, *cmd).stdout.decode("utf-8", "replace")


def json_output(run: Run, *cmd: str) -> Any:
    """La sortie JSON de `cmd`.

    Raises:
        Refusal: comme `output`, ou une sortie qui n'est pas du JSON.
    """
    try:
        return json.loads(output(run, *cmd))
    except json.JSONDecodeError as error:
        raise Refusal(f"`{' '.join(cmd)}` ne rend pas du JSON : {error}") from error


def shape_refusal(cmd: Sequence[str], error: Exception) -> Refusal:
    """Le refus d'une réponse JSON qui n'a pas la forme lue."""
    return Refusal(
        f"`{' '.join(cmd)}` ne rend pas la forme attendue : {type(error).__name__} {error}"
    )


def distinct(values: Iterable[str]) -> str:
    """Les valeurs distinctes, dans leur ordre d'arrivée."""
    return ", ".join(dict.fromkeys(values))


def read_run(run: Run, run_id: str) -> tuple[str, str, list[str]]:
    """Le statut du run, son `headSha`, et le nom de chacun de ses jobs qui a tourné.

    Raises:
        Refusal: `gh` en échec, ou une réponse d'une autre forme.
    """
    cmd = ("gh", "run", "view", run_id, "--json", "status,headSha,jobs")
    document = json_output(run, *cmd)
    try:
        ran = [job["name"] for job in document["jobs"] if job["conclusion"] != "skipped"]
        return document["status"], document["headSha"], ran
    except (KeyError, TypeError) as error:
        raise shape_refusal(cmd, error) from error


def fusion_lines(log: str) -> dict[str, list[str]]:
    """Les lignes de fusion de `gh run view --log`, horodatage ôté, rangées par job."""
    found: dict[str, list[str]] = {}
    for line in log.split("\n"):
        job, _, rest = line.partition("\t")
        text = rest.partition("\t")[2].partition(" ")[2].strip()
        if text.startswith(FUSION):
            found.setdefault(job, []).append(text)
    return found


def fusion(job: str, lines: Sequence[str], head: str) -> Fusion:
    """Ce que `job` a fusionné, lu sur sa ligne de fusion.

    Raises:
        Refusal: aucune ligne ou plusieurs, une ligne d'une autre forme, ou une tête fusionnée
            autre que `head`.
    """
    if not lines:
        raise Refusal(
            f"job « {job} » : aucune ligne `{FUSION}…` au journal — job arrêté avant sa fusion, run "
            "d'un `push`, ou d'un workflow d'avant la fusion explicite, à relancer par "
            "fermeture-réouverture"
        )
    if len(lines) > 1:
        raise Refusal(f"job « {job} » : {len(lines)} lignes `{FUSION}…` au journal, une attendue")
    match = FUSION_LINE.fullmatch(lines[0])
    if match is None:
        raise Refusal(
            f"job « {job} » : ligne hors de la forme `{FUSION}<commit> Merge <tête> into <trunk> "
            f"(workflow <sha>)`, en SHA complets — {lines[0]}"
        )
    commit, merged, trunk, workflow = match.groups()
    if merged != head:
        raise Refusal(f"job « {job} » : a fusionné la tête {merged}, pas le headSha du run {head}")
    return Fusion(job, commit, trunk, workflow)


def run_workflow(run_id: str, fusions: Sequence[Fusion]) -> str:
    """Le workflow que nomment les lignes de fusion des jobs du run.

    Raises:
        Refusal: les jobs en nomment plusieurs, quand un run n'a qu'un `GITHUB_SHA`.
    """
    workflows = {seen.workflow for seen in fusions}
    if len(workflows) > 1:
        raise Refusal(
            f"les jobs du run {run_id} nomment plusieurs workflows : "
            f"{distinct(seen.workflow for seen in fusions)}"
        )
    return workflows.pop()


def triggering_trunk(run: Run, workflow: str) -> str:
    """Le premier parent de `workflow`, la référence de fusion du déclenchement : le trunk d'alors.

    Raises:
        Refusal: `gh` en échec, ou une réponse d'une autre forme — un parent qui n'est pas un SHA
            complet compris : il entre dans une commande `git`.
    """
    cmd = ("gh", "api", f"repos/{{owner}}/{{repo}}/commits/{workflow}")
    document = json_output(run, *cmd)
    try:
        parent = document["parents"][0]["sha"]
        if not FULL_SHA.fullmatch(parent):
            raise ValueError(f"premier parent hors de la forme d'un SHA complet : {parent!r}")
    except (IndexError, KeyError, TypeError, ValueError) as error:
        raise shape_refusal(cmd, error) from error
    return parent


def workflows_changed(run: Run, since: str, until: str) -> bool:
    """`.github/workflows/` diffère-t-il de `since` à `until` ?

    Raises:
        Refusal: `git diff` ne se lance pas, ou sort autrement qu'en 0 ou 1.
    """
    cmd = ("git", "diff", "--quiet", since, until, "--", WORKFLOWS)
    return launch(run, *cmd, codes=(0, 1)).returncode == 1


def definition_line(workflow: str, triggered: str, current: bool, base: str) -> str:
    """La ligne de la définition du workflow : à jour, ou la relance qu'elle demande."""
    verdict = (
        f"définition à jour, `{WORKFLOWS}` inchangé jusqu'à origin/{base}"
        if current
        else f"le trunk a changé `{WORKFLOWS}` depuis le déclenchement : `gh run rerun` "
        "rejouerait l'ancienne définition — relancer par fermeture-réouverture"
    )
    return f"workflow {workflow}, déclenché sur le trunk {triggered} : {verdict}"


def trunk(run: Run, args: argparse.Namespace) -> Verdict:
    """`trunk <run> <base> <tête>` : le trunk que chaque job du run a fusionné à `<tête>`, comparé
    à `origin/<base>`, et la définition du workflow que le run a jouée.

    Raises:
        Refusal: voir le module.
    """
    run_id, base = args.run, args.base
    status, head, jobs = read_run(run, run_id)
    if status != "completed":
        raise Refusal(
            f"run {run_id} pas terminé (status {status}) : l'attendre par `attente-ci.py`"
        )
    if head != args.head:
        raise Refusal(
            f"le run {run_id} a éprouvé la tête {head}, pas la tête visée {args.head} : "
            "lire le dernier run de la tête visée"
        )
    if not jobs:
        raise Refusal(f"aucun job du run {run_id} n'a tourné : il n'a rien extrait")
    found = fusion_lines(output(run, "gh", "run", "view", run_id, "--log"))
    fusions = [fusion(job, found.get(job, []), head) for job in jobs]
    workflow = run_workflow(run_id, fusions)
    triggered = triggering_trunk(run, workflow)
    origin = output(run, "git", "rev-parse", "--verify", f"refs/remotes/origin/{base}").strip()
    current = not workflows_changed(run, triggered, origin)
    lines = [
        f"{seen.job} : construit {seen.commit}, trunk {seen.trunk} — "
        f"{FRESHNESS[seen.trunk == origin]}"
        for seen in fusions
    ]
    lines.append(definition_line(workflow, triggered, current, base))
    held = current and all(seen.trunk == origin for seen in fusions)
    lines.append(
        f"trunk éprouvé {distinct(seen.trunk for seen in fusions)} — run {run_id}, workflow "
        f"{workflow} : {FRESHNESS[held]} (origin/{base} = {origin})"
    )
    return held, lines


def moment(stamp: str) -> datetime:
    """L'instant d'un horodatage de la forme que GitHub rend (`STAMP`).

    Raises:
        TypeError, ValueError: autre chose qu'une chaîne de cette forme, ou une date impossible.
    """
    if not STAMP.fullmatch(stamp):
        raise ValueError(f"horodatage hors de la forme AAAA-MM-JJTHH:MM:SSZ : {stamp!r}")
    return datetime.fromisoformat(stamp)


def element(kind: str, item: Any, stamp: Any) -> Element:
    """Un commentaire ou une revue de `gh pr view --json`, daté par `stamp`."""
    first_line = (item["body"].strip().splitlines() or [""])[0]
    return Element(kind, item["author"]["login"], stamp, moment(stamp), first_line)


def read_pr(run: Run, number: str) -> tuple[str, list[Element]]:
    """Le body de la PR, et ses commentaires et revues soumises, du plus ancien au plus récent.

    Raises:
        Refusal: `gh` en échec, ou une réponse d'une autre forme.
    """
    cmd = ("gh", "pr", "view", number, "--json", "body,comments,reviews")
    pr = json_output(run, *cmd)
    try:
        items = [element("commentaire", item, item["createdAt"]) for item in pr["comments"]]
        items += [
            element("revue", item, item["submittedAt"])
            for item in pr["reviews"]
            if item["submittedAt"] is not None
        ]
        body = pr["body"]
        if not isinstance(body, str):
            raise TypeError(f"body de type {type(body).__name__}")
    except (AttributeError, KeyError, TypeError, ValueError) as error:
        raise shape_refusal(cmd, error) from error
    return body, sorted(items, key=lambda item: item.at)


def record_line(items: Sequence[Element]) -> str:
    """La ligne de relevé (voir le module) ; `items` va du plus ancien au plus récent."""
    last = items[-1].stamp if items else NO_ELEMENT
    return f"{RECORD}{len(items)} commentaires et revues, dernier {last}"


def recorded(body: str) -> tuple[int, datetime | None, str]:
    """Le compte et l'instant du dernier élément que porte la dernière ligne de relevé du body, et
    cette ligne.

    Raises:
        Refusal: aucune ligne de relevé, ou la dernière mal formée.
    """
    lines = [line.strip() for line in body.splitlines() if line.strip().startswith(RECORD)]
    if not lines:
        raise Refusal(
            f"le body ne porte aucune ligne « {RECORD}… » : la relever par "
            "`porte-merge.py conversation <PR> --releve`"
        )
    match = RECORD_LINE.fullmatch(lines[-1])
    try:
        if match is None:
            raise ValueError(lines[-1])
        return int(match[1]), None if match[2] == NO_ELEMENT else moment(match[2]), lines[-1]
    except ValueError as error:
        raise Refusal(f"dernière ligne de relevé mal formée : {lines[-1]}") from error


def conversation(run: Run, args: argparse.Namespace) -> Verdict:
    """`conversation <PR> [--releve]` : le relevé de la conversation, ou sa comparaison au dernier
    relevé du body.

    Raises:
        Refusal: voir le module.
    """
    body, items = read_pr(run, args.pr)
    current = record_line(items)
    if args.releve:
        return True, [current]
    count, last, line = recorded(body)
    later = [item for item in items if last is None or item.at > last]
    unchanged = not later and len(items) == count
    # Une revue sans texte — de commentaires en ligne, ou une approbation nue — renvoie à ses
    # commentaires en ligne, s'il y en a.
    inline = (
        "sans texte — ses commentaires en ligne, s'il y en a : "
        f"gh api --paginate repos/{{owner}}/{{repo}}/pulls/{args.pr}/comments"
    )
    lines = [
        f"{item.kind} de {item.login} à {item.stamp} : {item.first_line or inline}"
        for item in later
    ]
    lines.append(
        f"PR {args.pr} : {STABILITY[unchanged]} depuis « {line} » — actuel : "
        f"{current.removeprefix(RECORD)}"
    )
    return unchanged, lines


def category_labels() -> dict[str, str]:
    """Le label de chaque rôle de catégorie, lu dans `CONFIG`, section « Mapping labels ».

    Raises:
        Refusal: fichier illisible, ou rôle absent de la section.
    """
    try:
        config = CONFIG.read_text(encoding="utf-8")
    except (OSError, UnicodeDecodeError) as error:
        raise Refusal(f"`{CONFIG}` ne se lit pas : {error}") from error
    section = config.partition("\n## Mapping labels")[2].partition("\n## ")[0]
    mapping = dict(re.findall(r"^- (\S+) → `([^`]+)`", section, re.MULTILINE))
    try:
        return {role: mapping[role] for role in CATEGORY_OF_TYPE.values()}
    except KeyError as error:
        raise Refusal(f"`{CONFIG}`, « Mapping labels » : pas de rôle {error}") from error


def read_sheet(run: Run, number: str) -> Sheet:
    """La fiche de la PR.

    Raises:
        Refusal: `gh` en échec, ou une réponse d'une autre forme.
    """
    fields = "title,body,author,assignees,labels,milestone,closingIssuesReferences"
    cmd = ("gh", "pr", "view", number, "--json", fields)
    pr = json_output(run, *cmd)
    try:
        return Sheet(
            title=pr["title"].strip(),
            body=pr["body"].strip(),
            author=pr["author"]["login"],
            by_bot=pr["author"]["is_bot"],
            assignees=[assignee["login"] for assignee in pr["assignees"]],
            labels=[label["name"] for label in pr["labels"]],
            has_milestone=pr["milestone"] is not None,
            closes=[issue["number"] for issue in pr["closingIssuesReferences"]],
        )
    except (AttributeError, KeyError, TypeError) as error:
        raise shape_refusal(cmd, error) from error


def read_issue(run: Run, number: int) -> Issue:
    """L'issue, ou la PR, de ce numéro.

    Raises:
        Refusal: comme `read_sheet`.
    """
    cmd = ("gh", "api", f"repos/{{owner}}/{{repo}}/issues/{number}")
    issue = json_output(run, *cmd)
    try:
        return Issue(
            is_open=issue["state"] == "open",
            body=(issue["body"] or "").strip(),
            labels=[label["name"] for label in issue["labels"]],
            has_milestone=issue["milestone"] is not None,
        )
    except (AttributeError, KeyError, TypeError) as error:
        raise shape_refusal(cmd, error) from error


def empty_boxes(body: str) -> list[str]:
    """Le texte de chaque case vide du body hors bloc de code, lignes de suite comprises."""
    boxes: list[list[str]] = []
    fence = ""
    in_box = False
    for line in body.splitlines():
        text = line.strip().lstrip("> ")
        if fence:
            if text.startswith(fence) and not text.strip(fence[0]):
                fence = ""
            continue
        item = LIST_ITEM.match(text)
        content = text[item.end() :] if item else text
        if opening := FENCE.match(content):
            fence = opening[1] or opening[2]
            in_box = False
        elif item:
            box = EMPTY_BOX.match(content)
            in_box = box is not None
            if box:
                boxes.append([content[box.end() :]])
        elif not text or HEADING.match(text):
            in_box = False
        elif in_box:
            boxes[-1].append(text)
    return [" ".join(" ".join(lines).split()) for lines in boxes]


def box_fault(run: Run, box: str, pr: int, closes: Sequence[int]) -> str | None:
    """Ce qui manque à une case vide pour être admise, ou `None`.

    Raises:
        Refusal: l'issue du report ne se lit pas.
    """
    deferred = DEFERRED.search(box)
    if deferred is None:
        return None if DISMISSED.search(box) else "ni reportée ni écartée"
    target = int(deferred[1])
    if target in (pr, *closes):
        return f"#{target} se ferme avec ce merge"
    issue = read_issue(run, target)
    faults = [] if issue.is_open else ["est fermée"]
    if not re.search(rf"(?<![\w&])#{pr}(?!\w)", issue.body):
        faults.append(f"ne cite pas #{pr}")
    return f"#{target} {' et '.join(faults)}" if faults else None


def box_defects(run: Run, sheet: Sheet, pr: int) -> list[str]:
    """Un défaut par case vide non admise."""
    faults = [(box, box_fault(run, box, pr, sheet.closes)) for box in empty_boxes(sheet.body)]
    return [
        f"case vide « {textwrap.shorten(box, 80, placeholder='…')} » : {fault}"
        for box, fault in faults
        if fault
    ]


def categories(item: Sheet | Issue, labels: dict[str, str]) -> list[str]:
    """Les labels de catégorie que porte une PR ou une issue."""
    return [label for label in item.labels if label in labels.values()]


def filing_defects(subject: str, item: Sheet | Issue, labels: dict[str, str]) -> list[str]:
    """Ce qui manque au rangement d'une PR ou d'une issue : une catégorie et une seule, un
    milestone."""
    carried = categories(item, labels)
    defects = []
    if len(carried) != 1:
        defects.append(
            f"{subject} : {len(carried)} catégorie(s) ({distinct(carried) or NO_ELEMENT}), "
            "une seule attendue"
        )
    if not item.has_milestone:
        defects.append(f"{subject} : sans milestone")
    return defects


def category_defects(sheet: Sheet, closed: Iterable[Issue], labels: dict[str, str]) -> list[str]:
    """L'écart entre la catégorie de la PR et celle des issues qu'elle ferme, ou à défaut celle du
    type de son titre. Muet quand l'une des deux manque : `filing_defects` le dit."""
    if sheet.closes:
        expected = [label for issue in closed for label in categories(issue, labels)]
    else:
        title = TITLE.match(sheet.title)
        role = CATEGORY_OF_TYPE.get(title[1]) if title else None
        if role is None:
            return [f"titre « {sheet.title} » : type hors de {', '.join(CATEGORY_OF_TYPE)}"]
        expected = [labels[role]]
    carried = categories(sheet, labels)
    if not expected or len(carried) != 1 or carried[0] in expected:
        return []
    source = "l'issue fermée" if sheet.closes else "le titre"
    return [f"catégorie `{carried[0]}`, `{distinct(expected)}` attendue d'après {source}"]


def fiche(run: Run, args: argparse.Namespace) -> Verdict:
    """`fiche <PR>` : les cases vides du body et les métadonnées de la PR.

    Raises:
        Refusal: voir le module.
    """
    pr = int(args.pr)
    in_order = f"PR {pr} : fiche en ordre"
    sheet = read_sheet(run, args.pr)
    if sheet.by_bot:
        return True, [f"{in_order} — exemptée, PR du bot {sheet.author}"]
    labels = category_labels()
    closed = {number: read_issue(run, number) for number in sheet.closes}
    boxes = box_defects(run, sheet, pr)
    defects = [] if sheet.author in sheet.assignees else [f"{sheet.author} n'est pas assigné"]
    defects += filing_defects(f"PR {pr}", sheet, labels)
    defects += category_defects(sheet, closed.values(), labels)
    for number, issue in closed.items():
        defects += filing_defects(f"issue #{number}", issue, labels)
    if not boxes and not defects:
        return True, [in_order]
    hint = [BOX_FORMS] if boxes else []
    return False, [*boxes, *hint, *defects, f"PR {pr} : {len(boxes) + len(defects)} défaut(s)"]


def matching(pattern: re.Pattern[str], expected: str) -> Callable[[str], str]:
    """Type argparse : une valeur qui a tout entière la forme `pattern` ; l'erreur nomme
    `expected`."""

    def check(value: str) -> str:
        if not pattern.fullmatch(value):
            raise argparse.ArgumentTypeError(f"{expected} attendu, pas {value!r}")
        return value

    return check


def build_parser() -> argparse.ArgumentParser:
    """Les sous-commandes ; chacune pose sa porte, `gate`. Les métavariables font l'usage
    que dénombre le module (« Les entrées que l'appelant tape »)."""
    parser = argparse.ArgumentParser(
        prog="porte-merge.py",
        description=__doc__,
        formatter_class=argparse.RawDescriptionHelpFormatter,
    )
    commands = parser.add_subparsers(dest="command", required=True)
    trunk_parser = commands.add_parser("trunk")
    trunk_parser.add_argument("run", metavar="<run>", type=matching(NUMBER, "numéro"))
    trunk_parser.add_argument("base", metavar="<base>")
    trunk_parser.add_argument(
        "head", metavar="<tête>", type=matching(FULL_SHA, "SHA complet de 40 hexadécimaux")
    )
    trunk_parser.set_defaults(gate=trunk)
    conversation_parser = commands.add_parser("conversation")
    conversation_parser.add_argument("pr", metavar="<PR>", type=matching(NUMBER, "numéro"))
    conversation_parser.add_argument("--releve", action="store_true")
    conversation_parser.set_defaults(gate=conversation)
    fiche_parser = commands.add_parser("fiche")
    fiche_parser.add_argument("pr", metavar="<PR>", type=matching(NUMBER, "numéro"))
    fiche_parser.set_defaults(gate=fiche)
    return parser


def main(argv: Sequence[str], run: Run = default_run) -> int:
    """Point d'entrée ; voir le module pour les sous-commandes et les sorties."""
    try:
        args = build_parser().parse_args(argv)
    except SystemExit:
        # L'aide sort en 2 comme un appel mal formé : en 0, `… --help && gh pr merge …` mergerait.
        return 2
    try:
        held, lines = args.gate(run, args)
    except Refusal as refusal:
        print(f"refus — {refusal}")
        return 2
    print("\n".join(lines))
    return 0 if held else 1


if __name__ == "__main__":
    # Sur un poste dont la page de code est cp1252, Python écrit un tube dans cet encodage : un
    # nom de job ou un commentaire accentué arriverait illisible à la session qui le lit —
    # l'erreur d'argparse, sur la sortie d'erreur, comprise (`pipeline.config.md`, « Qualité »).
    for stream in (sys.stdout, sys.stderr):
        if isinstance(stream, io.TextIOWrapper):
            stream.reconfigure(encoding="utf-8")
    sys.exit(main(sys.argv[1:]))
