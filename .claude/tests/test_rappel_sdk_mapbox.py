"""Tests du rappel mensuel du remplacement du SDK Mapbox (`.github/scripts/rappel_sdk_mapbox.py`).

Le script se découpe en fonctions pures — étiquette du manifeste, échéance, décision, titre, corps —
et en une fine couche d'entrées et de sorties. Les premières se jouent ici, et de la seconde la
seule recherche des titres, sur un `gh` remplacé : aucun test n'appelle `gh` ni le réseau.

La date de publication de `v3.2.0`, champ `published_at` de
`gh api repos/mapbox/mapbox-unity-sdk/releases/tags/v3.2.0`, relevée le 13 décembre 2026 :
`2026-10-20T11:03:58Z`.
"""

import importlib.util
import json
import subprocess
from datetime import date
from types import ModuleType

import pytest
from conftest import REPOSITORY_ROOT

SCRIPT = REPOSITORY_ROOT / ".github" / "scripts" / "rappel_sdk_mapbox.py"
MANIFESTE = REPOSITORY_ROOT / "client" / "Packages" / "manifest.json"
ASSETS = REPOSITORY_ROOT / "client" / "Assets"

PUBLICATION = date(2026, 10, 20)
ECHEANCE = date(2027, 10, 20)
TITRE = "Remplacer le SDK Mapbox pour Unity v3.2.0 avant le 2027-10-20"


def load_script() -> ModuleType:
    """Le script, importé par son chemin : `.github/scripts/` n'est pas sur `sys.path`."""
    spec = importlib.util.spec_from_file_location("rappel_sdk_mapbox", SCRIPT)
    assert spec and spec.loader
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


rappel = load_script()


def test_l_etiquette_du_vrai_manifeste_est_v3_2_0() -> None:
    manifeste = json.loads(MANIFESTE.read_text(encoding="utf-8"))

    assert rappel.etiquette(manifeste) == "v3.2.0"


@pytest.mark.parametrize(
    "manifeste",
    [
        {"dependencies": {"com.unity.ugui": "2.0.0"}},
        {},
        {"dependencies": {"com.mapbox.sdk": "https://github.com/mapbox/mapbox-unity-sdk.git"}},
        {"dependencies": {"com.mapbox.sdk": "https://github.com/mapbox/mapbox-unity-sdk.git#"}},
    ],
    ids=["entree absente", "sans dependencies", "url sans diese", "diese sans etiquette"],
)
def test_l_etiquette_refuse_un_manifeste_sans_etiquette(manifeste: dict) -> None:
    with pytest.raises(ValueError, match="com.mapbox.sdk"):
        rappel.etiquette(manifeste)


@pytest.mark.parametrize(
    ("publication", "attendue"),
    [
        (PUBLICATION, ECHEANCE),
        (date(2028, 2, 29), date(2029, 2, 28)),
    ],
    ids=["v3.2.0", "29 fevrier"],
)
def test_l_echeance_est_douze_mois_apres_la_publication(publication: date, attendue: date) -> None:
    assert rappel.echeance(publication) == attendue


@pytest.mark.parametrize(
    ("aujourdhui", "existants", "attendue"),
    [
        (date(2027, 7, 21), set(), "rien"),
        (date(2027, 7, 22), set(), "ouvrir"),
        (date(2027, 10, 21), set(), "ouvrir"),
        (date(2027, 7, 22), {TITRE}, "rien"),
        (date(2026, 12, 13), set(), "rien"),
    ],
    ids=[
        "J-91 : rien",
        "J-90 : ouvrir",
        "echeance depassee : ouvrir",
        "J-90, titre deja present : rien",
        "13 decembre 2026 : rien",
    ],
)
def test_la_decision_ouvre_a_90_jours_et_jamais_deux_fois(
    aujourdhui: date, existants: set[str], attendue: str
) -> None:
    assert rappel.decision(aujourdhui, ECHEANCE, existants, TITRE) == attendue


def test_le_titre_porte_l_etiquette_et_l_echeance() -> None:
    assert rappel.titre_de("v3.2.0", ECHEANCE) == TITRE


def test_le_corps_porte_l_etiquette_les_dates_et_la_source() -> None:
    corps = rappel.corps_de("v3.2.0", PUBLICATION, ECHEANCE)

    for attendu in ("v3.2.0", "2026-10-20", "2027-10-20", "§2.9.2"):
        assert attendu in corps


def _asmdefs_du_sdk() -> list[str]:
    """Les asmdefs du client dont un `versionDefines` porte sur le SDK : une montée les change."""
    noms = []
    for chemin in sorted(ASSETS.rglob("*.asmdef")):
        asmdef = json.loads(chemin.read_text(encoding="utf-8-sig"))
        if any(regle.get("name") == rappel.PAQUET for regle in asmdef.get("versionDefines", [])):
            noms.append(asmdef["name"])
    return noms


def test_le_corps_nomme_chaque_asmdef_dont_le_versiondefines_porte_sur_le_sdk() -> None:
    asmdefs = _asmdefs_du_sdk()
    corps = rappel.corps_de("v3.2.0", PUBLICATION, ECHEANCE)

    assert asmdefs, f"aucune asmdef sous {ASSETS} n'a de versionDefines sur {rappel.PAQUET}"
    assert [nom for nom in asmdefs if f"`{nom}`" not in corps] == []


def test_la_recherche_des_titres_couvre_les_issues_fermees(monkeypatch: pytest.MonkeyPatch) -> None:
    appels: list[tuple[str, ...]] = []

    def faux_gh(*args: str, entree: str | None = None) -> subprocess.CompletedProcess[str]:
        appels.append(args)
        sortie = json.dumps([{"title": TITRE}])
        return subprocess.CompletedProcess(["gh", *args], 0, stdout=sortie, stderr="")

    monkeypatch.setattr(rappel, "gh", faux_gh)

    assert rappel.titres_des_issues(TITRE) == {TITRE}
    [args] = appels
    assert args[args.index("--state") + 1] == "all"
