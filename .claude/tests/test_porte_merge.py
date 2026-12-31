"""Tests de la porte sur la fiche d'une PR (`.claude/skills/cycle-pr/scripts/porte-merge.py fiche`),
et de l'usage de chaque sous-commande."""

import importlib.util
import json
import re
from collections.abc import Callable, Sequence
from pathlib import Path
from subprocess import CompletedProcess
from types import ModuleType
from typing import Any

import pytest
from conftest import REPOSITORY_ROOT

SCRIPT = REPOSITORY_ROOT / ".claude" / "skills" / "cycle-pr" / "scripts" / "porte-merge.py"

IN_ORDER = (0, ["PR 224 : fiche en ordre"])


def load_script() -> ModuleType:
    """Le script, importé par son chemin : son nom porte un tiret."""
    spec = importlib.util.spec_from_file_location("porte_merge", SCRIPT)
    assert spec and spec.loader
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


porte = load_script()

Judge = Callable[..., tuple[int, list[str]]]


def labels(*names: str) -> list[dict[str, str]]:
    return [{"name": name} for name in names]


def an_issue(**changes: Any) -> dict[str, Any]:
    """Une issue en ordre, telle que la rend `gh api …/issues/<N>`."""
    return {
        "state": "open",
        "body": None,
        "labels": labels("enhancement", "ready-for-agent"),
        "milestone": {"title": "Partie"},
    } | changes


def a_pr(**changes: Any) -> dict[str, Any]:
    """Une PR en ordre, qui ferme l'issue 190, telle que la rend `gh pr view --json`."""
    return {
        "title": "feat(partie): créer une partie",
        "body": "",
        "author": {"login": "plecart", "is_bot": False},
        "assignees": [{"login": "plecart"}],
        "labels": labels("enhancement"),
        "milestone": {"title": "Partie"},
        "closingIssuesReferences": [{"number": 190}],
    } | changes


@pytest.fixture
def judge(capsys: pytest.CaptureFixture[str]) -> Judge:
    """`fiche 224` sur la PR `a_pr(**changes)` : le code de sortie et les lignes imprimées. `gh` ne
    connaît que l'issue 190 et `issues`, et répond 404 aux autres."""

    def judged(issues: dict[int, Any] | None = None, **changes: Any) -> tuple[int, list[str]]:
        documents = {190: an_issue()} | (issues or {})

        def run(cmd: Sequence[str]) -> CompletedProcess[bytes]:
            if tuple(cmd[:4]) == ("gh", "pr", "view", "224"):
                document = a_pr(**changes)
            else:
                assert tuple(cmd[:2]) == ("gh", "api")
                document = documents.get(int(cmd[2].removeprefix("repos/{owner}/{repo}/issues/")))
            if document is None:
                return CompletedProcess(cmd, 1, b"", b"gh: Not Found (HTTP 404)")
            return CompletedProcess(cmd, 0, json.dumps(document).encode(), b"")

        code = porte.main(["fiche", "224"], run)
        return code, capsys.readouterr().out.splitlines()

    return judged


def test_une_fiche_en_ordre_passe(judge: Judge) -> None:
    assert judge() == IN_ORDER


@pytest.mark.parametrize(
    "body",
    [
        "- [x] faite\n- [X] faite aussi\n- un élément sans case",
        "```\n- [ ] exemple\n```",
        "~~~~md\n- [ ] exemple\n~~~\n- [ ] encore\n~~~~",
        "- ```\n  - [ ] exemple\n  ```",
        "- [ ] essai — écartée : il faut un second compte",
        "- [ ] essai\r\n  long — écartée : il faut\r\n  un second compte.\r\n",
    ],
)
def test_un_body_sans_case_a_traiter_passe(judge: Judge, body: str) -> None:
    assert judge(body=body) == IN_ORDER


@pytest.mark.parametrize(
    "body",
    [
        "- [ ] essai",
        "* [ ] essai",
        "+ [ ] essai",
        "1. [ ] essai",
        "> - [ ] essai",
        "- parent\r\n    - [ ] essai\r\n",
        "```\ncode\n```\n- [ ] essai",
        "```en ligne```\n- [ ] essai",
        "- ```\n  code\n  ```\n- [ ] essai",
        "- [ ] essai — écartée :",
        "- [ ] essai — écartée : .",
        "- [ ] essai — reportée",
        "- [ ] essai\n\n— écartée : hors de la case",
        "- [ ] essai\n- autre — écartée : hors de la case",
        "- [ ] essai\n## Titre — écartée : hors de la case",
    ],
)
def test_une_case_vide_est_un_defaut(judge: Judge, body: str) -> None:
    code, lines = judge(body=body)

    assert (code, lines[-1]) == (1, "PR 224 : 1 défaut(s)")
    assert "« essai" in lines[0]
    assert "— reportée à #<N>" in lines[1] and "— écartée : <raison>" in lines[1]


@pytest.mark.parametrize(
    "form", ["— reportée à #230", "— reportée à #230.", "— reportée à\n  #230"]
)
def test_une_case_reportee_a_une_issue_ouverte_qui_cite_la_pr_passe(
    judge: Judge, form: str
) -> None:
    issues = {230: an_issue(body="- [ ] essai au téléphone (venu de #224)")}

    assert judge(issues, body=f"- [ ] essai au téléphone {form}") == IN_ORDER


@pytest.mark.parametrize(
    ("issue", "reasons"),
    [
        ({"state": "closed", "body": "venu de #224"}, ["est fermée"]),
        ({"body": "venu de #22"}, ["ne cite pas #224"]),
        ({"body": "venu de #2240"}, ["ne cite pas #224"]),
        ({"body": None}, ["ne cite pas #224"]),
        ({"state": "closed"}, ["est fermée", "ne cite pas #224"]),
    ],
)
def test_un_report_que_rien_ne_tient_est_un_defaut(
    judge: Judge, issue: dict[str, Any], reasons: list[str]
) -> None:
    code, lines = judge({230: an_issue(**issue)}, body="- [ ] essai — reportée à #230")

    assert (code, lines[-1]) == (1, "PR 224 : 1 défaut(s)")
    assert [
        reason for reason in ("est fermée", "ne cite pas #224") if reason in lines[0]
    ] == reasons


@pytest.mark.parametrize("number", [224, 190])
def test_un_report_a_la_pr_ou_a_l_issue_qu_elle_ferme_est_un_defaut(
    judge: Judge, number: int
) -> None:
    issues = {number: an_issue(body="venu de #224")}

    code, lines = judge(issues, body=f"- [ ] essai — reportée à #{number}")

    assert (code, lines[-1]) == (1, "PR 224 : 1 défaut(s)")
    assert f"#{number} se ferme avec ce merge" in lines[0]


def test_la_pr_d_un_bot_est_exemptee(judge: Judge) -> None:
    code, lines = judge(
        author={"login": "app/dependabot", "is_bot": True},
        assignees=[],
        labels=labels("dependencies"),
        milestone=None,
        body="- [ ] case du bot",
    )

    assert code == 0
    assert lines == ["PR 224 : fiche en ordre — exemptée, PR du bot app/dependabot"]


@pytest.mark.parametrize(
    ("changes", "defect"),
    [
        ({"assignees": []}, "plecart n'est pas assigné"),
        ({"assignees": [{"login": "autre"}]}, "plecart n'est pas assigné"),
        ({"labels": []}, "PR 224 : 0 catégorie"),
        ({"labels": labels("bug", "enhancement")}, "PR 224 : 2 catégorie"),
        ({"labels": labels("bug")}, "`bug`, `enhancement` attendue"),
        ({"milestone": None}, "PR 224 : sans milestone"),
        (
            {"closingIssuesReferences": [], "title": "docs: relit l'ADR"},
            "`enhancement`, `documentation` attendue",
        ),
        (
            {"closingIssuesReferences": [], "title": "style: reformate"},
            "titre « style: reformate »",
        ),
        ({"closingIssuesReferences": [], "title": "Reformate"}, "titre « Reformate »"),
    ],
)
def test_une_metadonnee_fausse_est_un_defaut(
    judge: Judge, changes: dict[str, Any], defect: str
) -> None:
    code, lines = judge(**changes)

    assert (code, lines[1:]) == (1, ["PR 224 : 1 défaut(s)"])
    assert defect in lines[0]


@pytest.mark.parametrize(
    ("title", "category"),
    [
        ("feat: x", "enhancement"),
        ("chore(ci)!: x", "enhancement"),
        ("refactor!: x", "enhancement"),
        ("ci: x", "enhancement"),
        ("test: x", "enhancement"),
        ("fix(compte): x", "bug"),
        ("docs(adr): x", "documentation"),
    ],
)
def test_sans_issue_la_categorie_se_tire_du_titre(judge: Judge, title: str, category: str) -> None:
    assert judge(title=title, labels=labels(category), closingIssuesReferences=[]) == IN_ORDER


def test_la_categorie_est_celle_de_l_une_des_issues_fermees(judge: Judge) -> None:
    issues = {191: an_issue(labels=labels("bug"))}
    closing = [{"number": 190}, {"number": 191}]

    assert judge(issues, labels=labels("bug"), closingIssuesReferences=closing) == IN_ORDER


@pytest.mark.parametrize(
    ("issue", "defect"),
    [
        ({"labels": labels("ready-for-agent")}, "issue #190 : 0 catégorie"),
        ({"labels": labels("bug", "enhancement")}, "issue #190 : 2 catégorie"),
        ({"milestone": None}, "issue #190 : sans milestone"),
    ],
)
def test_une_issue_fermee_mal_rangee_est_un_defaut(
    judge: Judge, issue: dict[str, Any], defect: str
) -> None:
    code, lines = judge({190: an_issue(**issue)})

    assert (code, lines[1:]) == (1, ["PR 224 : 1 défaut(s)"])
    assert defect in lines[0]


def test_tous_les_defauts_sont_rendus_ensemble(judge: Judge) -> None:
    code, lines = judge(
        {190: an_issue(milestone=None)},
        body="- [ ] un\n- [ ] deux",
        assignees=[],
        labels=[],
        milestone=None,
    )

    assert (code, lines[-1]) == (1, "PR 224 : 6 défaut(s)")
    for defect in ("« un »", "« deux »", "assigné", "0 catégorie", "PR 224 : sans", "#190 : sans"):
        assert defect in "\n".join(lines)


@pytest.mark.parametrize(
    "changes",
    [
        {"body": "- [ ] essai — reportée à #999"},
        {"body": None},
        {"labels": None},
        {"author": {"login": "plecart"}},
    ],
    ids=["issue introuvable", "sans body", "sans labels", "sans is_bot"],
)
def test_une_reponse_de_gh_inutilisable_est_un_refus(judge: Judge, changes: dict[str, Any]) -> None:
    code, lines = judge(**changes)

    assert code == 2
    assert lines[0].startswith("refus — ")


@pytest.mark.parametrize(
    "config",
    [
        None,
        "## Mapping labels\n- bug → `bug`\n- enhancement → `enhancement`\n",
        "## Autre\n- bug → `b`\n- enhancement → `e`\n- documentation → `d`\n",
    ],
    ids=["absente", "rôle manquant", "section manquante"],
)
def test_une_configuration_sans_les_categories_est_un_refus(
    judge: Judge, tmp_path: Path, monkeypatch: pytest.MonkeyPatch, config: str | None
) -> None:
    path = tmp_path / "pipeline.config.md"
    if config is not None:
        path.write_text(config, encoding="utf-8")
    monkeypatch.setattr(porte, "CONFIG", path)

    code, lines = judge()

    assert code == 2
    assert lines[0].startswith("refus — ")


def test_les_categories_se_lisent_dans_la_configuration_du_depot() -> None:
    assert porte.CONFIG == REPOSITORY_ROOT / ".claude" / "pipeline.config.md"
    assert porte.category_labels().keys() == {"bug", "enhancement", "documentation"}


@pytest.mark.parametrize(
    ("command", "entries"),
    [
        ("trunk", ["[-h]", "<run>", "<base>", "<tête>"]),
        ("conversation", ["[-h]", "[--releve]", "<PR>"]),
        ("fiche", ["[-h]", "<PR>"]),
    ],
)
def test_l_aide_sort_en_2_et_l_usage_n_a_que_les_entrees_denombrees(
    capsys: pytest.CaptureFixture[str], command: str, entries: list[str]
) -> None:
    """Les 9 entrées que dénombre la docstring du script (« Les entrées que l'appelant tape »)."""
    assert porte.main([command, "--help"]) == 2
    usage = capsys.readouterr().out.split("\n\n")[0]
    assert re.findall(r"\[[^]]+]|<[^>]+>", usage) == entries
