"""Tests du harnais de mutation (`.claude/skills/cycle-pr/scripts/mutation.py`).

Niveau léger (décision 1 de #160) : un cas nominal et un cas d'échec du lecteur de libellé et de
chaque lecteur de rapport. Plus le critère de la décision 6 : une mutation par pile du niveau
strict (ADR client-09) — `api`, domaine C#, Kotlin —, jouée par la ligne réelle de « Commandes du
projet », doit rendre `ROUGE`. Ce test-là lance les trois exécuteurs : un exécuteur absent du
poste le fait rougir, ses deux sorties au message — jamais vert à vide.
"""

import codecs
import importlib.util
import sys
from pathlib import Path
from types import ModuleType
from typing import Any
from xml.etree import ElementTree

import pytest
from conftest import REPOSITORY_ROOT

SCRIPT = REPOSITORY_ROOT / ".claude" / "skills" / "cycle-pr" / "scripts" / "mutation.py"


def load_script() -> ModuleType:
    """Le script, importé par son chemin : il n'est pas dans un paquet."""
    spec = importlib.util.spec_from_file_location("mutation", SCRIPT)
    assert spec and spec.loader
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


mutation = load_script()

# Les deux formes de ligne : celle de ce dépôt — commande entre accents graves, commentaire après
# une seule espace — et celle du modèle d'`init-projet`, nue.
CONFIG = """\
# Configuration

## Commandes du projet
- test ciblé client : `just test-one-client <filtre>` # `dotnet test --filter`
- test ciblé   : uv run pytest <chemin|motif>   # une seule cible
- test double  : `just a`
- test double  : `just b`

## Ailleurs
- test hors section : `just ailleurs`
"""


@pytest.fixture
def config(tmp_path: Path) -> Path:
    path = tmp_path / "pipeline.config.md"
    path.write_text(CONFIG, encoding="utf-8")
    return path


@pytest.mark.parametrize(
    ("label", "command"),
    [("test ciblé client", "just test-one-client"), ("test ciblé", "uv run pytest")],
)
def test_une_commande_se_lit_par_son_seul_libelle(config: Path, label: str, command: str) -> None:
    assert mutation.project_command(config, label) == command


@pytest.mark.parametrize(
    ("label", "refusal"),
    [
        ("test ciblé android", "0 ligne"),
        ("test double", "2 ligne"),
        ("test hors section", "0 ligne"),
    ],
)
def test_un_libelle_absent_ou_duplique_est_refuse(config: Path, label: str, refusal: str) -> None:
    with pytest.raises(LookupError, match=refusal):
        mutation.project_command(config, label)


# pytest écrit `<testsuites>`, Gradle un `<testsuite>` par fichier : la racine change, pas les
# `<testcase>`.
JUNIT = b"""<?xml version="1.0" encoding="UTF-8"?>
<testsuite name="capture.TuilesTest">
  <testcase name="passe" classname="capture.TuilesTest"/>
  <testcase name="rougit" classname="capture.TuilesTest"><failure message="x"/></testcase>
  <testcase name="saute" classname="capture.TuilesTest"><skipped/></testcase>
</testsuite>
"""

# La forme que `dotnet test --logger trx` écrit — BOM compris —, réduite à ce qu'on lit : le nom
# d'un résultat n'y porte pas sa classe, sa définition si.
TRX = (
    codecs.BOM_UTF8
    + b"""<?xml version="1.0" encoding="utf-8"?>
<TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
  <Results>
    <UnitTestResult testId="1" testName="Passe(426)" outcome="Passed" />
    <UnitTestResult testId="2" testName="Rougit" outcome="Failed" />
    <UnitTestResult testId="3" testName="Saute" outcome="NotExecuted" />
  </Results>
  <TestDefinitions>
    <UnitTest id="1"><TestMethod className="Arpendo.Tests.A" name="Passe(426)" /></UnitTest>
    <UnitTest id="2"><TestMethod className="Arpendo.Tests.A" name="Rougit" /></UnitTest>
    <UnitTest id="3"><TestMethod className="Arpendo.Tests.B" name="Saute" /></UnitTest>
  </TestDefinitions>
</TestRun>
"""
)

REPORTS = {
    "junit": (
        JUNIT,
        {
            "capture.TuilesTest::passe": "passed",
            "capture.TuilesTest::rougit": "failed",
            "capture.TuilesTest::saute": "skipped",
        },
    ),
    "trx": (
        TRX,
        {
            "Arpendo.Tests.A.Passe(426)": "passed",
            "Arpendo.Tests.A.Rougit": "failed",
            "Arpendo.Tests.B.Saute": "skipped",
        },
    ),
}


@pytest.mark.parametrize("reporter", REPORTS)
def test_un_rapport_se_lit_par_test(reporter: str) -> None:
    report, states = REPORTS[reporter]

    assert mutation.REPORTERS[reporter].outcomes(report) == states


@pytest.mark.parametrize("reporter", REPORTS)
def test_un_rapport_tronque_leve(reporter: str) -> None:
    report, _ = REPORTS[reporter]

    with pytest.raises(ElementTree.ParseError):
        mutation.REPORTERS[reporter].outcomes(report[: len(report) // 2])


def test_un_lanceur_sans_rapport_montre_sa_sortie_standard(tmp_path: Path) -> None:
    launcher = tmp_path / "lanceur.py"
    # Comme Gradle : la cause, puis six lignes de conseils fixes.
    launcher.write_text('print("la cause", *range(6), sep="\\n")', encoding="utf-8")
    command = f'"{sys.executable}" "{launcher}"'
    suite = mutation.Suite(tmp_path, command, mutation.REPORTERS["junit"], [])

    with pytest.raises(mutation.Unusable) as failure:
        suite.outcomes()

    output, errors = str(failure.value).split("Fin de sa sortie d'erreur : ")
    assert "la cause" in output.split("Fin de sa sortie standard : ")[1]
    assert errors == "(vide)"


# Une mutation par pile du niveau strict. Côté `api`, tout test d'`api/tests/` monte le schéma
# PostgreSQL par une fixture de session `autouse` : la ligne de pytest y joue donc un test de
# `.claude/tests/` — ce que `test-pipeline` lance par le même pytest, ni service ni `.env`.
STRICT: dict[str, dict[str, Any]] = {
    "api": {
        "label": "test ciblé api",
        "reporter": "junit",
        "targets": ["../.claude/tests/test_mutation.py::test_un_rapport_se_lit_par_test"],
        "mutations": [
            {
                "name": "un échec JUnit lu comme un succès",
                "file": ".claude/skills/cycle-pr/scripts/mutation.py",
                "old": 'if child.tag in ("failure", "error"):',
                "new": 'if child.tag == "error":',
                "expect": ["test_un_rapport_se_lit_par_test[junit]"],
            }
        ],
    },
    "domaine C#": {
        "label": "test ciblé client",
        "reporter": "trx",
        "targets": ["ControleDeVersion"],
        "mutations": [
            {
                "name": "la réponse 426 n'exige plus la mise à jour",
                "file": "client/Assets/Arpendo/Domaine/Demarrage/ControleDeVersion.cs",
                "old": "IssueDEchange.MiseAJourRequise => EtatDuDemarrage.MiseAJourRequise,",
                "new": "IssueDEchange.MiseAJourRequise => EtatDuDemarrage.Injoignable,",
                "expect": ["Une_reponse_426_exige_la_mise_a_jour"],
            }
        ],
    },
    "Kotlin": {
        "label": "test ciblé android",
        "reporter": "junit",
        "reports": "client/android/build/capture/test-results/testDebugUnitTest",
        "targets": ["*TuilesTest*"],
        "mutations": [
            {
                "name": "une autre résolution H3",
                "file": "client/Assets/Plugins/Android/Capture.androidlib/src/main/kotlin/"
                "com/arpendo/capture/Tuiles.kt",
                "old": "const val RESOLUTION = 10",
                "new": "const val RESOLUTION = 9",
                "expect": ["chaque_position_publique_tombe_sur_la_tuile_de_h3_py"],
            }
        ],
    },
}


@pytest.mark.parametrize("spec", STRICT.values(), ids=STRICT.keys())
def test_une_mutation_que_la_suite_voit_rend_rouge(spec: dict[str, Any]) -> None:
    verdicts = mutation.play(REPOSITORY_ROOT, spec)

    # Une chaîne, pas une liste : pytest élide le milieu d'une liste, où se lit la cause.
    assert [verdict.verdict for verdict in verdicts] == ["ROUGE"], "\n".join(map(str, verdicts))
