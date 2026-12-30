"""Chaque refus de Dependabot est-il voulu — et tient-il encore à sa cause ?

`.claude/rules/taille-pr.md`, « Refuser une PR de bot sans laisser d'état hors du dépôt » : un
refus s'écrit en règle `ignore` de `.github/dependabot.yml`, jamais en fermeture à la main ni en
`@dependabot ignore`, qui mémorisent un refus côté forge, invisible. Deux gardes :

- la liste des règles est **figée** : une règle ajoutée, retirée ou élargie est une décision, pas
  une retouche ;
- chaque règle tient à une **cause lue là où elle vit**, avec l'analyseur de versions de Python
  (`packaging`) : la version épinglée n'est pas refusée, la suivante l'est. Le jour où l'épingle
  monte, la règle refuserait ce que le projet a choisi — ou figerait à jamais l'empreinte — et ce
  garde rougit pour qu'un humain la réexamine.

Les refus du client tiennent aussi à une cause plus haute, lue par un test chacune : le NUnit 3.5
d'Unity pour NUnit, l'éditeur du projet pour AGP et le wrapper, le H3 du serveur pour h3-java.
Celle de `pocketken.H3`, la DLL du dépôt, se lit dans `client/dotnet/Domaine.Tests/Depot/`.
"""

import json
import re
import tomllib
from collections.abc import Callable
from typing import Any
from xml.etree import ElementTree

import pytest
from conftest import (
    COMPOSE,
    DOCKERFILE_POSTGRES,
    PYTHON_VERSION,
    RACINE,
    document_yaml,
    etapes_du_dockerfile,
    nom_et_tag,
    tags_de,
)
from packaging.specifiers import SpecifierSet
from packaging.version import Version

DEPENDABOT = RACINE / ".github" / "dependabot.yml"
CLIENT = RACINE / "client"

REFUS_ATTENDUS = [
    ("docker", "/api", {"dependency-name": "python", "versions": [">=3.14"]}),
    ("docker-compose", "/infra", {"dependency-name": "postgres", "versions": [">=18"]}),
    ("docker", "/infra/postgres", {"dependency-name": "postgres", "versions": [">=18"]}),
    ("nuget", "/client/dotnet", {"dependency-name": "NUnit", "versions": [">=4"]}),
    ("nuget", "/client/dotnet", {"dependency-name": "pocketken.H3", "versions": [">4.5.0.1"]}),
    (
        "gradle",
        "/client/android",
        {"dependency-name": "com.android.library", "versions": [">9.1.1"]},
    ),
    ("gradle", "/client/android", {"dependency-name": "gradle-wrapper", "versions": [">9.3.1"]}),
    (
        "gradle",
        "/client/Assets/Plugins/Android/Capture.androidlib",
        {"dependency-name": "com.uber:h3", "versions": [">=4.6.0"]},
    ),
]
"""Les règles `ignore` voulues, par écosystème et répertoire — décidées le 07/12/2026, la
troisième le 13/12/2026 avec l'image `postgres` du dépôt, celles du client le 13/12/2026
(#156), celle de h3-java le 28/12/2026, celle de pocketken.H3 le 30/12/2026 (#215)."""

EDITEUR_DES_OUTILS = "6000.3.30f1"
"""L'éditeur dont la page « Gradle version compatibility » d'Unity donne AGP 9.1.1 et Gradle 9.3.1
(ADR client-06, décision 4)."""


def _refus() -> list[tuple[str, str, dict[str, Any]]]:
    """Chaque règle `ignore` de la configuration, avec son écosystème et son répertoire."""
    return [
        (maj["package-ecosystem"], maj["directory"], regle)
        for maj in document_yaml(DEPENDABOT)["updates"]
        for regle in maj.get("ignore") or []
    ]


def _python_epingle() -> Version:
    """La version que choisit `api/.python-version` — `test_images.py` y tient le Dockerfile."""
    return Version(PYTHON_VERSION.read_text(encoding="utf-8").strip())


def _postgres_du_compose() -> Version:
    """Le tag `postgres` du compose local, que suit le bot ; `test_images.py` y tient la CI."""
    return Version(nom_et_tag(document_yaml(COMPOSE)["services"]["postgres"]["image"])[1])


def _postgres_du_dockerfile() -> Version:
    """Le tag du `FROM postgres` de l'image du dépôt, que le bot suit sur `/infra/postgres`."""
    (tag,) = tags_de("postgres", (image for image, _ in etapes_du_dockerfile(DOCKERFILE_POSTGRES)))
    return Version(tag)


def _nunit_epingle() -> Version:
    """La version de NUnit que référence le projet de tests du domaine, celle que suit le bot."""
    projet = ElementTree.parse(CLIENT / "dotnet" / "Domaine.Tests" / "Arpendo.Domaine.Tests.csproj")
    (reference,) = [r for r in projet.iter("PackageReference") if r.get("Include") == "NUnit"]
    return Version(reference.attrib["Version"])


def _pocketken_epingle() -> Version:
    """La version exacte de `pocketken.H3` que référence le domaine, entre crochets."""
    return _une_version(
        "dotnet/Domaine/Arpendo.Domaine.csproj", r'Include="pocketken\.H3" Version="\[([^\]]+)\]"'
    )


def _une_version(chemin: str, motif: str) -> Version:
    """L'unique version que `motif` capture dans un fichier de `client/`."""
    (version,) = re.findall(motif, (CLIENT / chemin).read_text(encoding="utf-8"))
    return Version(version)


def _agp_epingle() -> Version:
    """AGP, tel que le déclare le `build.gradle.kts` du harnais."""
    return _une_version(
        "android/build.gradle.kts", r'id\("com\.android\.library"\) version "([^"]+)"'
    )


def _gradle_epingle() -> Version:
    """Gradle, tel que l'épingle le wrapper du harnais."""
    return _une_version(
        "android/gradle/wrapper/gradle-wrapper.properties", r"gradle-([0-9.]+)-bin\.zip"
    )


def _h3_java_epingle() -> Version:
    """h3-java, tel que l'épingle le `build.gradle` de `Capture`."""
    return _une_version(
        "Assets/Plugins/Android/Capture.androidlib/build.gradle", r"'com\.uber:h3:([^']+)'"
    )


def _mineure_suivante(version: Version) -> Version:
    return Version(f"{version.major}.{version.minor + 1}")


def _majeure_suivante(version: Version) -> Version:
    return Version(f"{version.major + 1}")


def _correctif_suivant(version: Version) -> Version:
    return Version(f"{version.major}.{version.minor}.{version.micro + 1}")


CAUSES: dict[tuple[str, str], tuple[Callable[[], Version], Callable[[Version], Version]]] = {
    ("/api", "python"): (_python_epingle, _mineure_suivante),
    ("/infra", "postgres"): (_postgres_du_compose, _majeure_suivante),
    ("/infra/postgres", "postgres"): (_postgres_du_dockerfile, _majeure_suivante),
    ("/client/dotnet", "NUnit"): (_nunit_epingle, _majeure_suivante),
    ("/client/dotnet", "pocketken.H3"): (_pocketken_epingle, _correctif_suivant),
    ("/client/android", "com.android.library"): (_agp_epingle, _correctif_suivant),
    ("/client/android", "gradle-wrapper"): (_gradle_epingle, _correctif_suivant),
    ("/client/Assets/Plugins/Android/Capture.androidlib", "com.uber:h3"): (
        _h3_java_epingle,
        _mineure_suivante,
    ),
}
"""Par répertoire et dépendance refusée : la lecture de sa cause, et la première version à refuser.

Le répertoire fait partie de la clé : `postgres` est refusé deux fois, sur le compose local et sur
l'image du dépôt, et chaque refus tient à l'épingle de son propre fichier.
"""


def test_la_liste_des_refus_est_figee() -> None:
    """Égalité stricte : une liste vide, une règle en plus ou élargie est un rouge."""
    assert _refus() == REFUS_ATTENDUS, "les règles `ignore` de dependabot.yml ont changé"


@pytest.mark.parametrize(
    ("repertoire", "regle"),
    [
        pytest.param(repertoire, regle, id=f"{repertoire}-{regle['dependency-name']}")
        for _, repertoire, regle in _refus()
    ],
)
def test_chaque_refus_tient_a_sa_cause(repertoire: str, regle: dict[str, Any]) -> None:
    """La version épinglée passe, la suivante est refusée — une règle sans cause connue rougit."""
    nom = regle["dependency-name"]
    epingle, suivante = CAUSES[(repertoire, nom)]
    version = epingle()
    premiere_refusee = suivante(version)
    plages = [SpecifierSet(plage) for plage in regle["versions"]]

    def refusee(candidate: Version) -> bool:
        return any(candidate in plage for plage in plages)

    assert not refusee(version), (
        f"la cause du refus de {nom} est tombée : {version} est épinglée et refusée — "
        "réexaminer la règle `ignore`"
    )
    assert refusee(premiere_refusee), f"le refus de {nom} ne couvre plus {premiere_refusee}"


def test_le_test_framework_d_unity_repose_encore_sur_son_nunit_3_5() -> None:
    """La cause du refus de NUnit 4, dans le lock d'Unity : le Test Framework dépend de
    `com.unity.ext.nunit`, résolu en 2.x, « A custom version of NUnit […] Based on NUnit version
    3.5 » selon son `package.json` (2.0.5, lu le 13/12/2026). Le jour où cette dépendance tombe ou
    change de majeure, le refus est à réexaminer."""
    lock = json.loads((CLIENT / "Packages" / "packages-lock.json").read_text(encoding="utf-8"))
    paquets = lock["dependencies"]
    framework = paquets.get("com.unity.test-framework", {}).get("dependencies", {})

    assert "com.unity.ext.nunit" in framework, (
        "le Test Framework d'Unity ne dépend plus de com.unity.ext.nunit : réexaminer le refus de "
        "NUnit 4 dans dependabot.yml"
    )
    assert Version(paquets["com.unity.ext.nunit"]["version"]).major == 2, (
        "com.unity.ext.nunit a changé de majeure : réexaminer le refus de NUnit 4 dans "
        "dependabot.yml"
    )


def test_l_editeur_est_celui_dont_la_page_de_compatibilite_fixe_agp_et_gradle() -> None:
    """La cause du refus d'AGP et du wrapper : l'éditeur du projet. Changer d'éditeur, c'est relire
    sa page de compatibilité, puis les versions du harnais, ces refus et `EDITEUR_DES_OUTILS`."""
    texte = (CLIENT / "ProjectSettings" / "ProjectVersion.txt").read_text(encoding="utf-8")
    (editeur,) = re.findall(r"^m_EditorVersion: (\S+)", texte, re.MULTILINE)

    assert editeur == EDITEUR_DES_OUTILS, (
        f"l'éditeur est passé de {EDITEUR_DES_OUTILS} à {editeur} : réexaminer AGP et Gradle dans "
        "le harnais et les refus de dependabot.yml"
    )


def test_le_telephone_et_le_serveur_tiennent_la_meme_mineure_de_h3() -> None:
    """La cause du refus de h3-java 4.6 : h3-py s'arrête à 4.5.1 (PyPI, lu le 28/12/2026). Le
    correctif ne se compare pas : chaque liaison numérote le sien, seules la majeure et la mineure
    sont celles du cœur C (`docs/versioning.md` de h3-java, `CHANGELOG.md` de h3-py)."""
    verrou = tomllib.loads((RACINE / "api" / "uv.lock").read_text(encoding="utf-8"))
    (serveur,) = [Version(p["version"]) for p in verrou["package"] if p["name"] == "h3"]
    telephone = _h3_java_epingle()

    assert telephone.release[:2] == serveur.release[:2], (
        f"h3-java est en {telephone} et h3-py en {serveur} : les monter ensemble et réexaminer le "
        "refus de com.uber:h3 dans dependabot.yml"
    )
