"""Aucun jeton Mapbox dans le client (#80) : l'app demande un jeton temporaire à l'api, et n'en
embarque aucun (`documents/setup/mapbox.md`, « Le piège à connaître »).

Le test lit chaque fichier de `client/` suivi par git et présent sur le disque — le manifeste
Android compris — et y cherche la forme d'un jeton Mapbox. Le jeton de l'éditeur,
`MapboxConfiguration.txt`, est ignoré par git : il n'est pas suivi, et n'entre pas dans la
recherche.
"""

import re
import subprocess
from pathlib import Path

import pytest
from conftest import RACINE

JETON_MAPBOX = re.compile(r"(?:pk|sk|tk)\.eyJ")
"""La forme d'un jeton Mapbox : son préfixe, puis l'en-tête d'un objet JSON encodé."""


def suivis_du_client(racine: Path) -> list[str]:
    """Les fichiers de `client/` que le dépôt de `racine` suit, chemins relatifs à `racine`."""
    sortie = subprocess.run(
        ["git", "ls-files", "-z", "client/"], cwd=racine, check=True, capture_output=True
    ).stdout
    return [nom for nom in sortie.decode("utf-8").split("\0") if nom]


def jetons_mapbox(racine: Path) -> list[str]:
    """Ceux de `suivis_du_client`, présents sur le disque, qui portent la forme d'un jeton Mapbox.

    Lus en octets, décodés en UTF-8 sans erreur : un fichier binaire est lu pour ce qu'il a de
    texte, et un jeton s'y écrit en ASCII. Un fichier suivi mais supprimé du disque est sauté.
    """
    return [
        nom
        for nom in suivis_du_client(racine)
        if (chemin := racine / nom).is_file()
        and JETON_MAPBOX.search(chemin.read_bytes().decode("utf-8", errors="ignore"))
    ]


@pytest.fixture
def git_isole(tmp_path: Path, monkeypatch: pytest.MonkeyPatch) -> None:
    """Le `git` des sous-processus, sans la configuration du poste : un fichier global vide, et
    aucun fichier système."""
    vide = tmp_path / "gitconfig-vide"
    vide.touch()
    monkeypatch.setenv("GIT_CONFIG_GLOBAL", str(vide))
    monkeypatch.setenv("GIT_CONFIG_NOSYSTEM", "1")


def _depot_piege(racine: Path, contenu: str) -> Path:
    """Un dépôt git jetable dont `client/AndroidManifest.xml`, suivi, porte `contenu`."""
    manifeste = racine / "client" / "AndroidManifest.xml"
    manifeste.parent.mkdir(parents=True)
    manifeste.write_text(contenu, encoding="utf-8")
    subprocess.run(["git", "init", "--quiet"], cwd=racine, check=True)
    subprocess.run(["git", "add", "client/AndroidManifest.xml"], cwd=racine, check=True)
    return racine


def test_aucun_fichier_suivi_du_client_ne_porte_de_jeton_mapbox(git_isole: None) -> None:
    """Le témoin : la recherche parcourt bien les fichiers suivis, manifestes Android compris."""
    assert any(nom.endswith("/AndroidManifest.xml") for nom in suivis_du_client(RACINE))
    assert jetons_mapbox(RACINE) == []


PIEGES = {
    "pk-dans-le-manifeste": (
        '<meta-data android:name="MAPBOX_ACCESS_TOKEN" android:value="pk.eyJ1IjoiYSJ9.x"/>',
        ["client/AndroidManifest.xml"],
    ),
    "sk-dans-le-manifeste": (
        '<string name="secret">sk.eyJ1IjoiYSJ9.x</string>',
        ["client/AndroidManifest.xml"],
    ),
    "tk-dans-le-manifeste": (
        '<string name="jeton">tk.eyJ1IjoiYSJ9.x</string>',
        ["client/AndroidManifest.xml"],
    ),
    "prose-sur-un-tk": (
        "<!-- La carte reçoit un `tk.` de l'api, jamais un jeton embarqué. -->",
        [],
    ),
}
"""Un dépôt jetable, et ce que la recherche y trouve : un `pk.`, un `sk.` ou un `tk.` suivi de
`eyJ` dans le manifeste le fait rougir ; la prose qui parle d'un `tk.`, non."""


@pytest.mark.parametrize(("contenu", "fautifs"), PIEGES.values(), ids=PIEGES)
def test_la_recherche_trouve_les_jetons_d_un_depot_piege(
    git_isole: None, tmp_path: Path, contenu: str, fautifs: list[str]
) -> None:
    depot = _depot_piege(tmp_path / "depot", contenu)

    assert jetons_mapbox(depot) == fautifs


def test_un_fichier_suivi_supprime_du_disque_n_est_pas_lu(git_isole: None, tmp_path: Path) -> None:
    """Supprimé mais pas encore retiré de l'index : la recherche le saute, sans lever."""
    depot = _depot_piege(tmp_path / "depot", PIEGES["pk-dans-le-manifeste"][0])
    (depot / "client" / "AndroidManifest.xml").unlink()

    assert jetons_mapbox(depot) == []
