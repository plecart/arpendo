"""Aucune coordonnée au journal (#80 ; ADR `backend-06`, « Décision », point 3).

Tout se lit sur la **ligne écrite** sur la sortie standard, jamais sur le processeur seul : une
position logée dans chaque place d'une ligne, pour chacune des deux origines, puis toutes ses
formes, puis ce qui lui ressemble et doit ressortir intact. La règle est celle de `scrub`, d'où les
tables reprises de `test_sentry.py`.
"""

import copy
import json
import logging
import re
from collections.abc import Callable
from dataclasses import dataclass
from datetime import datetime
from decimal import Decimal
from typing import Any

import pytest
import structlog
from conftest import JETONS, Jeton, Lignes
from cryptography.hazmat.primitives.asymmetric import rsa
from pydantic import BaseModel, Field, ValidationError
from test_sentry import (
    COORDONNEES,
    FORMES_DE_POSITION,
    INTACTS,
    LATITUDE,
    LONGITUDE,
    NOMBRES_LEGITIMES,
)

from arpendo_api.core.logs import configure_logging
from arpendo_api.core.redaction import REDACTED


def _structlog() -> Any:
    return structlog.get_logger("arpendo_api.essai")


def _stdlib() -> logging.Logger:
    return logging.getLogger("arpendo_api.essai")


def _lier_par_structlog(valeurs: dict[str, Any]) -> None:
    _structlog().info("capture", **valeurs)


def _lier_par_la_stdlib(valeurs: dict[str, Any]) -> None:
    """La stdlib ne lie une valeur que par le contexte, que `merge_contextvars` verse à la ligne."""
    structlog.contextvars.bind_contextvars(**valeurs)
    _stdlib().info("capture")


Lier = Callable[[dict[str, Any]], None]

LIAISONS: dict[str, Lier] = {"structlog": _lier_par_structlog, "stdlib": _lier_par_la_stdlib}
"""Une ligne qui porte ces valeurs, pour chacune des deux origines."""

par_origine = pytest.mark.parametrize("lier", LIAISONS.values(), ids=LIAISONS)


def _trace(journaliser: Callable[[str], None], *arguments: object) -> None:
    try:
        raise ValueError(*arguments)
    except ValueError:
        journaliser("échec")


def _trace_au_code_litteral(journaliser: Callable[[str], None]) -> None:
    """La trace cite la ligne de code qui lève : la position y figure deux fois."""
    try:
        raise ValueError("refusée : 48.858370, 2.294481")
    except ValueError:
        journaliser("échec")


EMISSIONS: dict[str, Callable[[], None]] = {
    "structlog-message": lambda: _structlog().info(f"position {COORDONNEES}"),
    "structlog-argument": lambda: _structlog().info("position %s", COORDONNEES),
    "structlog-arguments-nombres": lambda: _structlog().info("%s %s", LATITUDE, LONGITUDE),
    "structlog-valeur-liee": lambda: _lier_par_structlog({"contexte": COORDONNEES}),
    "structlog-trace": lambda: _trace(_structlog().exception, f"refusée : {COORDONNEES}"),
    "structlog-trace-nombres": lambda: _trace(_structlog().exception, LATITUDE, LONGITUDE),
    "structlog-trace-code": lambda: _trace_au_code_litteral(_structlog().exception),
    "structlog-pile": lambda: _structlog().info("48.858370, 2.294481", stack_info=True),
    "stdlib-message": lambda: _stdlib().info(f"position {COORDONNEES}"),
    "stdlib-argument": lambda: _stdlib().info("position %s", COORDONNEES),
    "stdlib-arguments-nombres": lambda: _stdlib().info("%s %s", LATITUDE, LONGITUDE),
    "stdlib-valeur-liee": lambda: _lier_par_la_stdlib({"contexte": COORDONNEES}),
    "stdlib-trace": lambda: _trace(_stdlib().exception, f"refusée : {COORDONNEES}"),
    "stdlib-trace-nombres": lambda: _trace(_stdlib().exception, LATITUDE, LONGITUDE),
    "stdlib-trace-code": lambda: _trace_au_code_litteral(_stdlib().exception),
    "stdlib-pile": lambda: _stdlib().info("48.858370, 2.294481", stack_info=True),
}
"""Chaque place d'une ligne, pour chacune des deux origines : le message, un argument — en texte et
en nombres —, une valeur liée, la trace d'une exception — par le texte de l'exception, par ses
arguments, par la ligne de code qu'elle cite —, et la pile demandée par `stack_info`, qui cite
aussi le code."""


def _ecrite(lignes: Lignes) -> tuple[dict[str, object], str]:
    """La seule ligne écrite, et son texte."""
    (ligne,) = lignes()
    return ligne, json.dumps(ligne, ensure_ascii=False)


def _sans_position(rendu: str) -> bool:
    return str(LATITUDE) not in rendu and str(LONGITUDE) not in rendu


@pytest.mark.parametrize("emettre", EMISSIONS.values(), ids=EMISSIONS)
def test_aucune_position_n_atteint_la_ligne_ecrite(
    lignes: Lignes, emettre: Callable[[], None]
) -> None:
    configure_logging()

    emettre()

    _, rendu = _ecrite(lignes)
    assert _sans_position(rendu)
    assert REDACTED in rendu


@dataclass(frozen=True)
class Point:
    """Un objet qu'un rendu écrit par son `repr`, où la position apparaît."""

    y: float
    x: float


FORMES: dict[str, dict[str, Any]] = {
    **FORMES_DE_POSITION,
    "tuple": {"position": (LATITUDE, LONGITUDE)},
    "tuple imbriqué": {"trajet": [{"points": ((LATITUDE, LONGITUDE),)}]},
    "ligne entière": {"y": LATITUDE, "x": LONGITUDE},
    "objet": {"position": Point(LATITUDE, LONGITUDE)},
    "objet imbriqué": {"trajet": [Point(LATITUDE, LONGITUDE)]},
    "ensemble": {"position": {LATITUDE, LONGITUDE}},
}
"""Les formes que `scrub` retire, plus celles qu'il ne connaît pas : le tuple, l'objet écrit par son
`repr` — un ensemble en est un —, et la paire répartie entre deux valeurs de la ligne."""


@par_origine
@pytest.mark.parametrize("valeurs", FORMES.values(), ids=FORMES)
def test_aucune_forme_de_position_n_atteint_la_ligne_ecrite(
    lignes: Lignes, valeurs: dict[str, Any], lier: Lier
) -> None:
    configure_logging()

    lier(valeurs)

    _, rendu = _ecrite(lignes)
    assert _sans_position(rendu)
    assert REDACTED in rendu


def test_une_paire_repartie_entre_le_contexte_et_l_appel_est_retiree(lignes: Lignes) -> None:
    configure_logging()
    structlog.contextvars.bind_contextvars(y=LATITUDE)

    _structlog().info("capture", x=LONGITUDE)

    ligne, _ = _ecrite(lignes)
    assert (ligne["y"], ligne["x"]) == (REDACTED, REDACTED)


@par_origine
@pytest.mark.parametrize(
    "texte",
    [
        "lat=48.8",
        "Point(latitude=48.85)",
        '{"longitude": 2.3}',
        "{'lat': -48.8}",
        "latitude=Decimal('48.85')",
        "start_lat=48.8",
        "GET /v1/tuiles?lat=48.8&lon=2.3",
    ],
)
def test_une_decimale_nommee_part_meme_seule_et_meme_a_une_decimale(
    lignes: Lignes, texte: str, lier: Lier
) -> None:
    """Les bords du motif sont dans `contrats/filtrage-sentry.json`, sur `scrub` qui le partage."""
    configure_logging()

    lier({"texte": texte})

    ligne, _ = _ecrite(lignes)
    assert REDACTED in str(ligne["texte"])
    assert not re.search(r"\d\.\d", str(ligne["texte"]))


@par_origine
@pytest.mark.parametrize("cle", ["lat", "lon", "latitude", "longitude", "Lat", "LONGITUDE"])
@pytest.mark.parametrize("valeur", [48.8, 48, "48.8", None, [48.8]], ids=repr)
def test_une_cle_de_position_perd_sa_valeur_quelle_qu_elle_soit(
    lignes: Lignes, cle: str, valeur: object, lier: Lier
) -> None:
    configure_logging()

    lier({cle: valeur, "tuile": {cle: valeur, "rang": 3}})

    ligne, _ = _ecrite(lignes)
    assert ligne[cle] == REDACTED
    assert ligne["tuile"] == {cle: REDACTED, "rang": 3}


LEGITIMES: dict[str, dict[str, Any]] = {
    **{texte: {"temoin": texte} for texte in INTACTS},
    **NOMBRES_LEGITIMES,
    "flottant isolé sur la ligne": {"duree_ms": 12.345678},
    "index H3 en entier": {"h3": 0x8A2A1072B59FFFF},
    "deux horodatages dans un texte": {
        "plage": "2026-09-03T08:41:35.751365Z 2026-09-03T08:41:36.123456Z"
    },
    "un booléen n'est pas un degré": {"mesures": [True, 12.345678]},
    "un entier n'est pas un degré": {"mesures": [48, 12.345678]},
    "au-delà de 180": {"mesures": [180.12345, 12.345678]},
    "clé qui contient une clé de position": {"latence": 1.5, "plateforme": "android"},
    "mot qui contient un nom de coordonnée": {"texte": "latence: 12.5, plateforme 1.5"},
}
"""Ce qui ressemble à une position sans en être une, repris de `scrub`, plus les bords propres à une
ligne de journal."""


@par_origine
@pytest.mark.parametrize("valeurs", LEGITIMES.values(), ids=LEGITIMES)
def test_ce_qui_ressemble_a_une_position_ressort_intact(
    lignes: Lignes, valeurs: dict[str, Any], lier: Lier
) -> None:
    configure_logging()

    lier(valeurs)

    ligne, _ = _ecrite(lignes)
    assert {cle: ligne[cle] for cle in valeurs} == valeurs
    assert datetime.fromisoformat(str(ligne["timestamp"])).tzinfo is not None


@dataclass(frozen=True)
class Capture:
    """Un objet dont le `repr` écrit un chiffre entre les deux degrés."""

    y: float
    precision: float
    x: float


class Mesure(BaseModel):
    """Un modèle qui refuse sa valeur : pydantic la recopie sous `input_value`, loin de son nom."""

    latitude: float = Field(le=90)


def _erreur_de_validation() -> str:
    with pytest.raises(ValidationError) as refus:
        Mesure(latitude=95.858370)
    return str(refus.value)


LIMITES: dict[str, dict[str, Any]] = {
    "deux chaînes": {"y": str(LATITUDE), "x": str(LONGITUDE)},
    "deux Decimal": {"y": Decimal(str(LATITUDE)), "x": Decimal(str(LONGITUDE))},
    "deux conteneurs": {"ys": [LATITUDE], "xs": [LONGITUDE]},
    "un texte et un nombre": {"y": str(LATITUDE), "x": LONGITUDE},
    "un chiffre dans le séparateur": {"position": Capture(LATITUDE, 12.5, LONGITUDE)},
    "virgule encodée d'une URL": {"url": f"/tuile?p={LATITUDE}%2C{LONGITUDE}"},
    "séparateur de 21 caractères": {"texte": f"{LATITUDE}{' ' * 21}{LONGITUDE}"},
    "clé d'une correspondance": {"tuiles": {COORDONNEES: 1}},
    "nombre isolé": {"y": LATITUDE},
    "valeur citée par pydantic": {"texte": _erreur_de_validation()},
    "argument nommé par le gabarit seul": {"gabarit": "lat=%s", "positional_args": [LATITUDE]},
    "paire sous quatre décimales": {"texte": "48.85, 2.29", "nombres": [48.85, 2.29]},
    "degré nommé sans décimale": {"texte": "lat=48, lon=2"},
    "nom collé à une lettre": {"texte": "startLat=48.8, latitudes=[48.8]"},
    "nom suivi d'un chiffre": {"texte": "lat1=48.8, lon%3D2.3"},
    "clé qui n'est pas exactement un nom": {"start_lat": 48.8},
}
"""Les limites que `api/README.md` énonce (« Ce que cette garantie ne couvre pas »). Un cas qui
rougit ici est une bonne nouvelle : la règle couvre une forme de plus, et le README la retire."""


@par_origine
@pytest.mark.parametrize("valeurs", LIMITES.values(), ids=LIMITES)
def test_les_limites_enoncees_au_readme_sont_celles_de_la_regle(
    lignes: Lignes, valeurs: dict[str, Any], lier: Lier
) -> None:
    configure_logging()

    lier(valeurs)

    ligne, rendu = _ecrite(lignes)
    assert valeurs.keys() <= ligne.keys()
    assert REDACTED not in rendu


@par_origine
def test_d_une_paire_grossiere_nommee_une_seule_fois_la_seconde_reste(
    lignes: Lignes, lier: Lier
) -> None:
    """L'autre limite du README : le nom n'emporte que la décimale qui le suit."""
    configure_logging()

    lier({"texte": "lat/lon : 48.85, 2.29"})

    ligne, _ = _ecrite(lignes)
    assert ligne["texte"] == f"{REDACTED}, 2.29"


@par_origine
def test_la_valeur_d_origine_n_est_pas_modifiee(lignes: Lignes, lier: Lier) -> None:
    configure_logging()
    valeurs = {"tuile": {"lat": 48.8, "points": [LATITUDE, LONGITUDE], "vu": [COORDONNEES]}}
    temoin = copy.deepcopy(valeurs)

    lier(valeurs)

    assert valeurs == temoin


@par_origine
@pytest.mark.parametrize("fabriquer", JETONS.values(), ids=JETONS)
def test_un_jeton_et_une_position_dans_la_meme_valeur_sont_retires_tous_les_deux(
    lignes: Lignes,
    cle_rsa: rsa.RSAPrivateKey,
    fabriquer: Callable[[rsa.RSAPrivateKey], Jeton],
    lier: Lier,
) -> None:
    jeton = fabriquer(cle_rsa)
    configure_logging()

    lier({"contexte": f"{jeton.valeur} à {COORDONNEES}", "suite": (jeton, LATITUDE, LONGITUDE)})

    ligne, rendu = _ecrite(lignes)
    assert ligne["contexte"] == f"{REDACTED} à {REDACTED}"
    assert jeton.secret not in rendu
    assert _sans_position(rendu)


@par_origine
def test_un_jeton_qui_contient_la_forme_d_une_paire_est_retire_entier(
    lignes: Lignes, lier: Lier
) -> None:
    """Les jetons passent les premiers : la paire, retirée d'abord, couperait celui-ci en deux et
    laisserait sa fin en clair."""
    configure_logging()

    lier({"contexte": "Bearer a1.23456-b7.65432.signature"})

    ligne, _ = _ecrite(lignes)
    assert ligne["contexte"] == REDACTED
