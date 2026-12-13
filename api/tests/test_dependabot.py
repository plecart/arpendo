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
"""

from collections.abc import Callable
from typing import Any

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

REFUS_ATTENDUS = [
    ("docker", "/api", {"dependency-name": "python", "versions": [">=3.14"]}),
    ("docker-compose", "/infra", {"dependency-name": "postgres", "versions": [">=18"]}),
    ("docker", "/infra/postgres", {"dependency-name": "postgres", "versions": [">=18"]}),
]
"""Les règles `ignore` voulues, par écosystème et répertoire — décidées le 07/12/2026, la
troisième le 13/12/2026 avec l'image `postgres` du dépôt."""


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


def _mineure_suivante(version: Version) -> Version:
    return Version(f"{version.major}.{version.minor + 1}")


def _majeure_suivante(version: Version) -> Version:
    return Version(f"{version.major + 1}")


CAUSES: dict[tuple[str, str], tuple[Callable[[], Version], Callable[[Version], Version]]] = {
    ("/api", "python"): (_python_epingle, _mineure_suivante),
    ("/infra", "postgres"): (_postgres_du_compose, _majeure_suivante),
    ("/infra/postgres", "postgres"): (_postgres_du_dockerfile, _majeure_suivante),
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
