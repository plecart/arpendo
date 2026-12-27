"""Aucun jeton au journal (décision 1 de #154 ; ADR `backend-06`, décision 3 ; ADR `backend-12`).

Trois jetons — le jeton d'identité Google, le jeton de rafraîchissement, l'en-tête
`Authorization` — logés en quatre endroits d'une ligne, dans un tuple nommé lié à la ligne et dans
la trace d'une exception, émis par les deux origines d'une ligne : la ligne écrite sur la sortie ne
porte jamais le jeton.
Puis la table de `redact`, une règle par cas.
"""

import json
import logging
import sys
from collections.abc import Callable
from types import MappingProxyType
from typing import Any, NamedTuple

import pytest
import structlog
from conftest import JETONS, R42, R43, R44, Jeton, Lignes, Porteur
from cryptography.hazmat.primitives.asymmetric import rsa

from arpendo_api.core.logs import configure_logging
from arpendo_api.core.redaction import REDACTED, redact


def _structlog() -> Any:
    return structlog.get_logger("arpendo_api.essai")


def _stdlib() -> logging.Logger:
    return logging.getLogger("arpendo_api.essai")


def _structlog_valeur_liee(jeton: Jeton) -> None:
    _structlog().info("jeton reçu", contexte=jeton.valeur)


def _stdlib_liee(valeur: object) -> None:
    """La stdlib ne lie une valeur que par le contexte, que `merge_contextvars` verse à la ligne."""
    structlog.contextvars.bind_contextvars(contexte=valeur)
    _stdlib().info("jeton reçu")


def _stdlib_valeur_liee(jeton: Jeton) -> None:
    _stdlib_liee(jeton.valeur)


def _stdlib_valeur_sous_sa_cle(jeton: Jeton) -> None:
    structlog.contextvars.bind_contextvars(**{jeton.cle: jeton.valeur})
    _stdlib().info("jeton reçu")


def _trace(journaliser: Callable[[str], None], jeton: Jeton) -> None:
    try:
        raise ValueError(f"jeton refusé : {jeton.valeur}")
    except ValueError:
        journaliser("échec")


EMISSIONS: dict[str, Callable[[Jeton], None]] = {
    "structlog-message": lambda jeton: _structlog().info(f"jeton reçu : {jeton.valeur}"),
    "structlog-valeur-liee": _structlog_valeur_liee,
    "structlog-valeur-sous-sa-cle": lambda j: _structlog().info("jeton reçu", **{j.cle: j.valeur}),
    "structlog-argument": lambda jeton: _structlog().info("jeton reçu : %s", jeton.valeur),
    "structlog-trace": lambda jeton: _trace(_structlog().exception, jeton),
    "structlog-tuple-nomme-lie": lambda jeton: _structlog().info("jeton reçu", contexte=jeton),
    "stdlib-message": lambda jeton: _stdlib().info(f"jeton reçu : {jeton.valeur}"),
    "stdlib-valeur-liee": _stdlib_valeur_liee,
    "stdlib-valeur-sous-sa-cle": _stdlib_valeur_sous_sa_cle,
    "stdlib-argument": lambda jeton: _stdlib().info("jeton reçu : %s", jeton.valeur),
    "stdlib-trace": lambda jeton: _trace(_stdlib().exception, jeton),
    "stdlib-tuple-nomme-lie": _stdlib_liee,
}
"""Les quatre endroits où loge un jeton, pour chacune des deux origines d'une ligne — et la trace
d'une exception, que ``format_exc_info`` écrit avant le masquage. Une valeur liée peut aussi être
un tuple nommé — `Jeton` en est un —, que ``redact`` reconstruit pour y descendre."""


@pytest.mark.parametrize("emettre", EMISSIONS.values(), ids=EMISSIONS)
@pytest.mark.parametrize("fabriquer", JETONS.values(), ids=JETONS)
def test_aucun_jeton_n_atteint_la_ligne_ecrite(
    lignes: Lignes,
    cle_rsa: rsa.RSAPrivateKey,
    fabriquer: Callable[[rsa.RSAPrivateKey], Jeton],
    emettre: Callable[[Jeton], None],
) -> None:
    jeton = fabriquer(cle_rsa)
    configure_logging()

    emettre(jeton)

    (ligne,) = lignes()
    assert jeton.secret not in json.dumps(ligne)


@pytest.mark.parametrize("emettre", [_structlog_valeur_liee, _stdlib_valeur_liee])
def test_un_texte_ordinaire_et_un_identifiant_de_42_ou_44_caracteres_traversent_intacts(
    lignes: Lignes, emettre: Callable[[Jeton], None]
) -> None:
    configure_logging()
    temoin = f"partie créée : {R42} {R44}"

    emettre(Jeton("contexte", temoin, temoin))

    (ligne,) = lignes()
    assert ligne["contexte"] == temoin


TEMOIN_SANS_JETON = Porteur("court")


class Paire(NamedTuple):
    """Un tuple nommé : son constructeur prend un argument par champ, pas un itérable."""

    nom: str
    jeton: str


class Seul(NamedTuple):
    """Un tuple nommé d'un seul champ : un itérable passé à son constructeur y entrerait entier."""

    jeton: str


class Ligne(list[str]):
    """Une liste dont le constructeur prend ses éléments un à un, pas un itérable."""

    def __init__(self, *elements: str) -> None:
        super().__init__(elements)


MAPBOX = {
    prefixe: f"{prefixe}.eyJ1IjoiYXJwZW5kbyIsImEiOiJjbHgwMSJ9.c2lnbmF0dXJl-_x"
    for prefixe in ("pk", "sk", "tk")
}
"""Un jeton Mapbox de chaque préfixe : `pk.`, `sk.` ou `tk.`, puis deux segments base64url — un
objet JSON encodé, et la signature."""

EMISSION = 'POST https://api.mapbox.com/tokens/v2/arpendo?access_token={} "HTTP/1.1 201 Created"'
"""La ligne que `httpx` journalise au niveau INFO pour une émission : le secret y est en clair."""

CAS: dict[str, tuple[object, object]] = {
    **{f"mapbox-{prefixe}-seul": (jeton, REDACTED) for prefixe, jeton in MAPBOX.items()},
    **{
        f"mapbox-{prefixe}-dans-une-url": (EMISSION.format(jeton), EMISSION.format(REDACTED))
        for prefixe, jeton in MAPBOX.items()
    },
    "mapbox-a-objet-de-43": (f"sk.eyJ{R43[:40]}.c2lnbmF0dXJl", REDACTED),
    "mapbox-prefixe-dans-la-prose": ("un `tk.` se demande à l'api", "un `tk.` se demande à l'api"),
    "jwt-dans-un-texte": (
        "jeton eyJhbGciOiJSUzI1NiJ9.eyJzdWIiOiIxIn0.c2lnbmF0dXJl-_ fin",
        f"jeton {REDACTED} fin",
    ),
    "jwt-sans-signature": ("eyJhbGciOiJub25lIn0.eyJzdWIiOiIxIn0.", REDACTED),
    "bearer-opaque-court": ("Authorization: Bearer abc.DEF-1~+/=", f"Authorization: {REDACTED}"),
    "bearer-en-minuscules": ("bearer\txyz", REDACTED),
    "43-isoles": (f"session {R43} close", f"session {REDACTED} close"),
    "43-entre-guillemets": (f'"{R43}",', f'"{REDACTED}",'),
    "43-seuls": (R43, REDACTED),
    "43-apres-une-lettre-non-ascii": (f"é{R43}", f"é{REDACTED}"),
    "43-avant-une-lettre-non-ascii": (f"{R43}é", f"{REDACTED}é"),
    "42-intacts": (R42, R42),
    "44-intacts": (R44, R44),
    "43-apres-un-tiret-font-44": (f"-{R43}", f"-{R43}"),
    "43-avant-un-tiret-font-44": (f"{R43}-", f"{R43}-"),
    "43-apres-un-souligne-font-44": (f"_{R43}", f"_{R43}"),
    "texte-ordinaire": ("partie créée à 12:00, 3 hexagones", "partie créée à 12:00, 3 hexagones"),
    "uuid": (
        "3f2c9a4e-1b7d-4c8e-9a0f-5d6e7f8a9b0c",
        "3f2c9a4e-1b7d-4c8e-9a0f-5d6e7f8a9b0c",
    ),
    "cles-des-jetons": (
        {"refresh_token": "court", "id_token": "court", "access_token": "court"},
        {"refresh_token": REDACTED, "id_token": REDACTED, "access_token": REDACTED},
    ),
    "cle-sans-la-casse": ({"Authorization": "Basic dXNlcjpwYXNz"}, {"Authorization": REDACTED}),
    "correspondance-qui-n-est-pas-un-dict": (
        MappingProxyType({"Authorization": "Basic dXNlcjpwYXNz", "autre": R43}),
        {"Authorization": REDACTED, "autre": REDACTED},
    ),
    "autre-cle-intacte": ({"token_type": "bearer"}, {"token_type": "bearer"}),
    "descente": (
        {"a": [{"refresh_token": "court"}, ("court", R43)]},
        {"a": [{"refresh_token": REDACTED}, ("court", REDACTED)]},
    ),
    "tuple-nomme": (Paire("court", R43), ("court", REDACTED)),
    "tuple-nomme-a-un-champ": (Seul(R43), (REDACTED,)),
    "sys-version-info-qui-ne-s-instancie-pas": (sys.version_info, tuple(sys.version_info)),
    "liste-au-constructeur-propre": (Ligne("court", R43), ["court", REDACTED]),
    "nombres-et-nul": (
        {"n": 10**42, "f": 1.5, "b": True, "rien": None},
        {"n": 10**42, "f": 1.5, "b": True, "rien": None},
    ),
    "objet-dont-le-repr-porte-un-jeton": (
        Porteur(R43),
        f"Porteur(refresh_token='{REDACTED}')",
    ),
    "objet-sans-jeton-intact": (TEMOIN_SANS_JETON, TEMOIN_SANS_JETON),
    "cles-de-position-meme-sans-decimale": (
        {"points": [{"latitude": 48, "Lon": "2.3", "rang": 1}]},
        {"points": [{"latitude": REDACTED, "Lon": REDACTED, "rang": 1}]},
    ),
    "position-sans-cle-intacte": (
        {"y": 48.858370, "position": (48.858370, 2.294481), "texte": "48.858370, 2.294481"},
        {"y": 48.858370, "position": (48.858370, 2.294481), "texte": "48.858370, 2.294481"},
    ),
}
"""Chaque règle de `redact`, et le bord de chacune : les quatre motifs — celui d'un jeton Mapbox
appliqué avant celui des 43 caractères, qui en laisserait la signature —, les quatre clés sans la
casse, celles d'une position, la descente — y compris dans un tuple ou une liste dont le
constructeur ne prend pas un itérable —, et l'objet qu'un rendu écrit par son `repr`. Une position
sans clé traverse : `redact` sert `TokenScrubber`, où elle est l'affaire de `scrub`."""


@pytest.mark.parametrize(("entree", "sortie"), CAS.values(), ids=CAS)
def test_redact_rend_la_sortie_de_chaque_cas(entree: object, sortie: object) -> None:
    assert redact(entree) == sortie


def test_redact_garde_le_type_d_un_tuple_et_l_objet_sans_jeton() -> None:
    assert type(redact(("court",))) is tuple
    assert redact(TEMOIN_SANS_JETON) is TEMOIN_SANS_JETON
