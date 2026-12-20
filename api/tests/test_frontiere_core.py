"""La frontière de `core` : le socle technique n'importe aucun domaine métier, sauf
`core/map_token.py`, la route du jeton Mapbox temporaire, authentifiée par le compte (#80).

Une exception de plus s'inscrit dans `IMPORTENT_UN_DOMAINE`, avec son motif : elle n'entre pas en
silence.
"""

import ast
from importlib.util import resolve_name
from pathlib import Path

import arpendo_api.core

CORE = Path(arpendo_api.core.__file__).parent

IMPORTENT_UN_DOMAINE = {"map_token.py"}
"""Les modules de `core` qui importent un domaine : la route du jeton Mapbox, dont le compte, la
session et le débit vivent dans `domains/compte`."""


def _importes(module: Path) -> set[str]:
    """Les noms complets que ce module importe, imports relatifs résolus."""
    paquet = ".".join(("arpendo_api", "core", *module.relative_to(CORE).parent.parts))
    noms: set[str] = set()
    for noeud in ast.walk(ast.parse(module.read_text(encoding="utf-8"))):
        if isinstance(noeud, ast.Import):
            noms.update(alias.name for alias in noeud.names)
        elif isinstance(noeud, ast.ImportFrom):
            source = resolve_name("." * noeud.level + (noeud.module or ""), paquet)
            noms.update(f"{source}.{alias.name}" for alias in noeud.names)
    return noms


def test_seul_map_token_importe_un_domaine_depuis_core() -> None:
    importants = {
        module.relative_to(CORE).as_posix()
        for module in CORE.rglob("*.py")
        if any(nom.startswith("arpendo_api.domains") for nom in _importes(module))
    }

    assert importants == IMPORTENT_UN_DOMAINE
