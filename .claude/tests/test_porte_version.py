"""Tests de la porte d'une version (`.claude/skills/release/scripts/porte-version.py`)."""

import importlib.util
import json
from collections.abc import Callable, Sequence
from subprocess import CompletedProcess
from types import ModuleType
from typing import Any

import pytest
from conftest import REPOSITORY_ROOT

SCRIPT = REPOSITORY_ROOT / ".claude" / "skills" / "release" / "scripts" / "porte-version.py"

SHA = "a" * 40
OTHER_SHA = "b" * 40
TAGGED = "c" * 40

# La page v0.1.1 telle que `gh release view` l'a rendue le 2026-12-31.
TITLE = "Arpendo 0.1.1 – le serveur fait son ménage"
BODY = """Depuis la 0.1.0 :

**Pour les joueurs**

Aucun changement visible.

**Côté serveur**

- Les anciennes images du serveur sont retirées au bout de 14 jours, pour ne pas remplir son \
disque. Le premier nettoyage aura lieu au déploiement suivant.
- La procédure pour réinstaller le serveur est écrite, à partir de ce que la première \
installation a appris.

Pas d'APK avec cette version. Livré par #272.
"""


def load_script() -> ModuleType:
    """Le script, importé par son chemin : son nom porte un tiret."""
    spec = importlib.util.spec_from_file_location("porte_version", SCRIPT)
    assert spec and spec.loader
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


porte = load_script()

Gate = Callable[..., tuple[int, list[str]]]


def a_run(**changes: Any) -> dict[str, Any]:
    """Un run vert, tel que le rend `gh run list --json`."""
    return {
        "databaseId": 7,
        "status": "completed",
        "conclusion": "success",
        "createdAt": "2026-12-31T11:00:00Z",
        "headSha": SHA,
    } | changes


def a_release(**changes: Any) -> dict[str, Any]:
    """Le brouillon de la v0.1.1, tel que le rend `gh release view --json`."""
    return {
        "name": TITLE,
        "body": BODY,
        "isDraft": True,
        "isPrerelease": True,
        "targetCommitish": SHA,
        "assets": [],
    } | changes


def a_merge(number: int, sha: str) -> dict[str, Any]:
    return {"number": number, "title": f"feat: la {number}", "mergeCommit": {"oid": sha}}


def failure(code: int, stderr: str) -> CompletedProcess[bytes]:
    return CompletedProcess([], code, b"", stderr.encode())


PUBLICATION = {"name": "Publication des images sur ghcr.io", "conclusion": "success"}
# Ce que répond chaque commande, par le début de sa ligne : du JSON pour `gh`, du texte pour `git`.
NOMINAL: dict[str, Any] = {
    "git tag ": "v0.1.0\nv0.0.9\nessai\n",
    "gh release list ": [{"tagName": "v0.1.0"}, {"tagName": "v0.0.9"}],
    "git rev-parse ": f"{TAGGED}\n",
    "git rev-list ": f"{OTHER_SHA}\n{SHA}\n",
    f"git diff-tree -r -z --name-only refs/tags/v0.1.0 {OTHER_SHA}": "documents/é.md\0README.md\0",
    f"git diff-tree -r -z --name-only {OTHER_SHA} {SHA}": "api/src/a.py\0api/b.py\0justfile\0",
    "git merge-base ": "",
    "gh pr list ": [a_merge(12, SHA), a_merge(11, OTHER_SHA), a_merge(3, TAGGED)],
    "gh run list --workflow ci.yml ": [a_run()],
    "gh run view 7 ": {"jobs": [PUBLICATION]},
    "gh run list --workflow deploy.yml ": [a_run()],
    "gh release view ": a_release(),
}
# La v0.1.2 est taguée sur `OTHER_SHA`, qui livre du produit, mais son déploiement a échoué : sa
# page reste en brouillon. `SHA`, le correctif, ne touche que le workflow.
FAILED_DEPLOYMENT: dict[str, Any] = {
    "git tag ": "v0.1.0\nv0.1.1\nv0.1.2\n",
    "gh release list ": [{"tagName": "v0.1.1"}, {"tagName": "v0.1.0"}],
    "git rev-parse --verify refs/tags/v0.1.2": f"{OTHER_SHA}\n",
    "git rev-list --reverse refs/tags/v0.1.2..": f"{SHA}\n",
    f"git diff-tree -r -z --name-only refs/tags/v0.1.1 {OTHER_SHA}": "api/src/a.py\0",
    f"git diff-tree -r -z --name-only refs/tags/v0.1.2 {SHA}": ".github/workflows/deploy.yml\0",
    f"git diff-tree -r -z --name-only {OTHER_SHA} {SHA}": ".github/workflows/deploy.yml\0",
}


@pytest.fixture
def gate(capsys: pytest.CaptureFixture[str]) -> Gate:
    """Le code de sortie et les lignes imprimées de la porte, `changes` remplaçant des réponses de
    `NOMINAL` ; de deux débuts qui conviennent, le plus long répond."""

    def judged(argv: Sequence[str], changes: dict[str, Any] | None = None) -> tuple[int, list[str]]:
        replies = NOMINAL | (changes or {})

        def run(cmd: Sequence[str]) -> CompletedProcess[bytes]:
            reply = replies[max(filter(" ".join(cmd).startswith, replies), key=len)]
            if isinstance(reply, CompletedProcess):
                return reply
            text = reply if isinstance(reply, str) else json.dumps(reply)
            return CompletedProcess(cmd, 0, text.encode(), b"")

        code = porte.main(argv, run)
        return code, capsys.readouterr().out.splitlines()

    return judged


def test_la_matiere_liste_les_pr_de_la_plus_ancienne_a_la_plus_recente(gate: Gate) -> None:
    assert gate(["matiere"]) == (
        0,
        [
            f"v0.1.0 {TAGGED}",
            "#11 feat: la 11 — documents, racine",
            "#12 feat: la 12 — api, racine",
            "à juger : 1 PR touchent le produit",
        ],
    )


def test_documentation_et_pipeline_seules_ne_font_pas_une_version(gate: Gate) -> None:
    files = "justfile\0client/README.md\0.claude/a.py\0.github/b.yml\0essais/c.cs\0.gitignore\0"

    code, lines = gate(["matiere"], {f"git diff-tree -r -z --name-only {OTHER_SHA} {SHA}": files})

    assert code == 1
    assert lines[-1] == "aucune version due : documentation et pipeline seules"


def test_la_matiere_part_de_la_derniere_version_publiee_et_reprend_celle_qui_a_echoue(
    gate: Gate,
) -> None:
    code, lines = gate(["matiere"], FAILED_DEPLOYMENT)

    assert code == 0
    assert lines[0] == f"v0.1.1 {TAGGED}"
    assert lines[1].startswith("v0.1.2 ")
    assert lines[2:] == [
        "#11 feat: la 11 — api",
        "#12 feat: la 12 — .github",
        "à juger : 1 PR touchent le produit",
    ]


@pytest.mark.parametrize(
    ("changes", "motif"),
    [
        ({"git tag ": "essai\n"}, "aucun tag"),
        ({"gh release list ": []}, "aucune version publiée"),
        ({"gh release list ": [{"tagName": None}]}, "forme attendue"),
        ({"gh pr list ": failure(4, "gh auth login")}, "gh auth login"),
        ({"gh pr list ": [{"number": 1}]}, "forme attendue"),
        ({"gh pr list ": [a_merge(11, OTHER_SHA)]}, "après la dernière PR"),
        (
            {
                "git rev-list ": "\n".join(f"{n:040x}" for n in range(porte.PR_LIMIT)),
                "gh pr list ": [a_merge(n, f"{n:040x}") for n in range(porte.PR_LIMIT)],
            },
            f"{porte.PR_LIMIT} PR",
        ),
    ],
    ids=[
        "sans tag",
        "sans version publiée",
        "releases d'une autre forme",
        "gh en échec",
        "PR d'une autre forme",
        "commit sans PR",
        "liste tronquée",
    ],
)
def test_une_matiere_qui_ne_se_lit_pas_en_entier_est_un_refus(
    gate: Gate, changes: dict[str, Any], motif: str
) -> None:
    code, lines = gate(["matiere"], changes)

    assert code == 2
    assert len(lines) == 1
    assert lines[0].startswith("refus — ")
    assert motif in lines[0]


def test_un_brouillon_accorde_sur_un_commit_vert_passe(gate: Gate) -> None:
    code, lines = gate(["brouillon", "v0.1.1", SHA])

    assert (code, len(lines)) == (0, 1)


@pytest.mark.parametrize(
    ("since", "expected"),
    [("0.1.1", []), ("0.1.2", ["page : la ligne « Depuis la 0.1.1 : » manque"])],
)
def test_apres_un_deploiement_rate_la_page_part_de_la_derniere_version_publiee(
    gate: Gate, since: str, expected: list[str]
) -> None:
    page = a_release(name=TITLE.replace("0.1.1", "0.1.3"), body=BODY.replace("0.1.0", since))

    code, lines = gate(["brouillon", "v0.1.3", SHA], FAILED_DEPLOYMENT | {"gh release view ": page})

    assert code == len(expected)
    assert [line for line in lines if line.startswith("page")] == expected


@pytest.mark.parametrize(
    ("changes", "defect"),
    [
        ({f"git merge-base --is-ancestor {SHA} ": failure(1, "")}, "pas un ancêtre"),
        ({"git rev-parse ": f"{SHA}\n"}, "ne descend pas de v0.1.0"),
        ({f"git merge-base --is-ancestor {TAGGED} ": failure(1, "")}, "ne descend pas de v0.1.0"),
        ({"gh run list --workflow ci.yml ": []}, "aucun run"),
        (
            {
                "gh run list --workflow ci.yml ": [
                    a_run(databaseId=6, createdAt="2026-12-30T11:00:00Z"),
                    a_run(status="in_progress", conclusion=""),
                ]
            },
            "run 7 in_progress",
        ),
        ({"gh run list --workflow ci.yml ": [a_run(conclusion="failure")]}, "run 7 completed"),
        ({"gh run view 7 ": {"jobs": []}}, "Publication des images"),
        ({"gh run view 7 ": {"jobs": [PUBLICATION | {"conclusion": "skipped"}]}}, "skipped"),
        ({"gh release view ": failure(1, "release not found\n")}, "absente"),
        ({"gh release view ": a_release(isDraft=False)}, "déjà publiée"),
        ({"gh release view ": a_release(targetCommitish="main")}, "vise main"),
        ({"gh release view ": a_release(isPrerelease=False)}, "préversion"),
        ({"gh release view ": a_release(name="v0.1.1")}, "titre"),
        ({"gh release view ": a_release(assets=[{"name": "arpendo.apk"}])}, "un seul des deux"),
    ],
)
def test_un_brouillon_qui_ne_tient_pas_est_un_defaut(
    gate: Gate, changes: dict[str, Any], defect: str
) -> None:
    code, lines = gate(["brouillon", "v0.1.1", SHA], changes)

    assert (code, len(lines)) == (1, 1)
    assert defect in lines[0]


def test_tous_les_defauts_du_brouillon_sont_rendus_ensemble(gate: Gate) -> None:
    changes = {
        "git merge-base ": failure(1, ""),
        "gh run list --workflow ci.yml ": [],
        "gh release view ": failure(1, "release not found\n"),
    }

    code, lines = gate(["brouillon", "v0.1.3", SHA], changes)

    assert (code, len(lines)) == (1, 5)


@pytest.mark.parametrize(
    "changes",
    [
        {"git merge-base ": failure(128, "fatal: Not a valid commit name")},
        {"gh release view ": failure(1, "HTTP 401: Bad credentials")},
        {"gh release list ": []},
    ],
)
def test_un_brouillon_qui_ne_se_lit_pas_est_un_refus(gate: Gate, changes: dict[str, Any]) -> None:
    code, lines = gate(["brouillon", "v0.1.1", SHA], changes)

    assert code == 2
    assert lines[0].startswith("refus — ")


@pytest.mark.parametrize(
    ("argv", "count"),
    [
        (["brouillon", "0.1.1", "abc123"], 2),
        (["brouillon", "v0.01.1", SHA], 1),
        (["deploiement", "v0.1"], 1),
    ],
)
def test_une_entree_mal_formee_est_un_defaut_rendu_sans_rien_lire(
    capsys: pytest.CaptureFixture[str], argv: list[str], count: int
) -> None:
    def run(cmd: Sequence[str]) -> CompletedProcess[bytes]:
        raise AssertionError(f"commande lancée : {cmd}")

    assert porte.main(argv, run) == 1
    assert len(capsys.readouterr().out.splitlines()) == count


@pytest.mark.parametrize(
    ("tag", "is_step"),
    [
        ("v0.10.1", True),
        ("v0.11.0", True),
        ("v1.0.0", True),
        ("v0.10.0", False),
        ("v0.10.2", False),
        ("v0.11.1", False),
        ("v1.1.0", False),
    ],
)
def test_un_tag_est_l_un_des_trois_pas_apres_le_plus_haut_au_sens_numerique(
    gate: Gate, tag: str, is_step: bool
) -> None:
    changes = {"git tag ": "v0.10.0\nv0.9.0\n", "gh release list ": [{"tagName": "v0.9.0"}]}

    _, lines = gate(["brouillon", tag, SHA], changes)

    assert any("ne suit pas v0.10.0" in line for line in lines) != is_step


@pytest.mark.parametrize(
    ("title", "body", "has_apk"),
    [
        (TITLE, BODY, False),
        (TITLE, BODY.replace("\n", "\r\n").replace("'", "’"), False),
        (TITLE, BODY.replace("Pas d'APK avec cette version. ", ""), True),
        (TITLE, f"Un mot d'abord.\n\nVoici, depuis la v0.1.0 :\n\nUn autre.\n{BODY[17:]}", False),
    ],
    ids=["v0.1.1", "CRLF et apostrophe courbe", "avec APK", "prose libre"],
)
def test_une_page_complete_n_a_pas_de_defaut(title: str, body: str, has_apk: bool) -> None:
    assert porte.page_defects(title, body, "0.1.1", "0.1.0", has_apk) == []


PLAYERS = "**Pour les joueurs**\n\nAucun changement visible.\n\n"
SERVER = BODY[BODY.index("**Côté serveur**") : BODY.index("Pas d'APK")]


@pytest.mark.parametrize(
    ("title", "body", "defect"),
    [
        ("Arpendo v0.1.1 –", BODY, "réduit au numéro"),
        ("Arpendo, version 0.1.1", BODY, "réduit au numéro"),
        ("Release v0.1.1", BODY, "réduit au numéro"),
        ("Arpendo 0.1.10 – le ménage", BODY, "ne porte pas"),
        (TITLE, "\r\n", "page vide"),
        (TITLE, BODY.replace("0.1.0", "0.0.9"), "« Depuis la 0.1.0 : » manque"),
        (TITLE, BODY.replace(PLAYERS, ""), "« **Pour les joueurs** » manque"),
        (TITLE, BODY.replace("Aucun changement visible.", ""), "**Pour les joueurs** » est vide"),
        (TITLE, BODY.replace(SERVER, "**Côté serveur**\n\n"), "« **Côté serveur** » est vide"),
        (TITLE, BODY.replace(PLAYERS, "").replace(SERVER, SERVER + PLAYERS), "désordre"),
        (TITLE, BODY.replace("Pas d'APK avec cette version. ", ""), "APK"),
        (TITLE, BODY.replace("#272", "la PR"), "Livré par #N"),
    ],
)
def test_un_manque_de_la_page_est_un_defaut(title: str, body: str, defect: str) -> None:
    (found,) = porte.page_defects(title, body, "0.1.1", "0.1.0", False)

    assert defect in found


@pytest.mark.parametrize(
    ("successes", "defect"),
    [
        ([a_run(databaseId=9)], "tag v0.1.1 : plus en service, run 9 déployé depuis"),
        # GitHub rend parfois une liste vide (vu deux fois le 2026-12-31) : elle ne prouve rien.
        ([], "deploy.yml : aucun run"),
    ],
)
def test_une_version_qui_n_est_pas_celle_en_service_ne_se_publie_pas(
    gate: Gate, successes: list[dict[str, Any]], defect: str
) -> None:
    changes = {"gh run list --workflow deploy.yml --status success ": successes}

    assert gate(["deploiement", "v0.1.1"], changes) == (1, [defect])


def test_un_deploiement_vert_sur_le_commit_du_brouillon_passe(gate: Gate) -> None:
    code, lines = gate(["deploiement", "v0.1.1"])

    assert (code, len(lines)) == (0, 1)
    assert "run 7" in lines[0]


@pytest.mark.parametrize(
    ("changes", "defect"),
    [
        ({"gh run list --workflow deploy.yml ": []}, "aucun run"),
        (
            {"gh run list --workflow deploy.yml ": [a_run(status="queued", conclusion="")]},
            "run 7 queued",
        ),
        ({"gh run list --workflow deploy.yml ": [a_run(headSha=OTHER_SHA)]}, f"pas {OTHER_SHA}"),
        ({"gh release view ": a_release(isDraft=False)}, "déjà publiée"),
        ({"gh release view ": failure(1, "release not found\n")}, "absente"),
    ],
)
def test_un_deploiement_qui_ne_tient_pas_est_un_defaut(
    gate: Gate, changes: dict[str, Any], defect: str
) -> None:
    code, lines = gate(["deploiement", "v0.1.1"], changes)

    assert (code, len(lines)) == (1, 1)
    assert defect in lines[0]


@pytest.mark.parametrize("argv", [["--help"], ["brouillon", "--help"], ["brouillon", "v0.1.1"]])
def test_l_aide_et_un_appel_mal_forme_sortent_en_2(argv: list[str]) -> None:
    assert porte.main(argv) == 2
