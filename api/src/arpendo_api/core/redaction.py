"""Le masquage : ce qu'aucune ligne de journal ne porte, et ce que Sentry ne reçoit pas.

Deux familles se reconnaissent ici sans savoir où elles logent :

- **les jetons** de l'authentification — le jeton d'identité Google, le jeton d'accès, le jeton de
  rafraîchissement et le nonce — et de Mapbox, par leur forme et par leur clé (décision 1 de #154) ;
- **les positions**, par la paire, par leur nom et par leur clé (ADR ``backend-06``, « Décision »,
  point 3 ; #226, décision 12).

``redact_line``, le processeur de la chaîne partagée des journaux (``core/logs.py``), retire les
deux. Le filtre de Sentry (``core/sentry.py``) les retire en deux temps : ``redact``, les jetons et
la valeur des clés de position, dans ``TokenScrubber`` ; les autres positions dans ``scrub``, qui a
sa propre descente mais lit ici ce qu'est une position — ``POSITION_PATTERNS`` et
``redact_degree_pair``.
"""

import re
from collections.abc import Callable, Iterable, Mapping, MutableMapping
from typing import NamedTuple, cast

REDACTED = "[retiré]"
"""Ce qui remplace une valeur retirée, ici comme dans ``scrub``. Explicite : une valeur simplement
absente se lit comme un bug."""

TOKEN_KEYS = frozenset({"authorization", "id_token", "refresh_token", "access_token"})
"""Les clés dont la valeur est retirée quelle qu'elle soit, comparées sans la casse : l'en-tête et
les trois champs des corps de l'authentification (ADR ``backend-09``, décision 4)."""

_URLSAFE = "A-Za-z0-9_-"
"""L'alphabet de ``secrets.token_urlsafe`` et des segments d'un JWT, en ASCII : ni ``\\w``, qui
couvre les lettres de toute écriture, ni ``\\b``, pour qui ``-`` n'est pas un caractère de mot."""

TOKEN_PATTERNS = (
    re.compile(r"bearer\s+[A-Za-z0-9\-._~+/]+=*", re.IGNORECASE),
    re.compile(rf"(?:pk|sk|tk)\.eyJ[{_URLSAFE}]*\.[{_URLSAFE}]*"),
    re.compile(rf"eyJ[{_URLSAFE}]*\.[{_URLSAFE}]*\.[{_URLSAFE}]*"),
    re.compile(rf"(?<![{_URLSAFE}])[{_URLSAFE}]{{43}}(?![{_URLSAFE}])"),
)
"""Les formes d'un jeton dans une chaîne, quelle qu'en soit la place.

- ``Bearer …`` : le schéma de l'en-tête, sans la casse, suivi des caractères que le motif
  ``Bearer`` de ``core/sentry.py`` retient, ramenés à l'ASCII.
- Un jeton Mapbox : ``pk.``, ``sk.`` ou ``tk.``, puis **deux** segments base64url, le premier
  commençant par ``eyJ`` — le motif d'un JWT, qui en exige trois, ne le reconnaît pas. Le secret de
  la Tokens API voyage en paramètre ``access_token`` d'une URL, que ``httpx`` journalise au niveau
  INFO (httpx 0.29.0, ``_client.py`` : « HTTP Request: … »). Placé **avant** le motif des 43
  caractères : celui-ci retirerait un premier segment de 43 caractères seul, et laisserait la
  signature en clair.
- Un JWT : trois segments base64url, l'en-tête commençant par ``eyJ`` — un objet JSON encodé ; la
  signature peut être vide (``alg: none``).
- Une suite isolée de **exactement 43** caractères base64url : ``secrets.token_urlsafe(32)``, la
  forme du jeton de rafraîchissement et du nonce. Faux positif assumé : un identifiant de 43
  caractères exactement, retiré pour rien — 42 ou 44 traversent.
"""

POSITION_KEYS = frozenset({"latitude", "longitude", "lat", "lon"})
"""Les clés d'une position. Leur valeur est retirée quelle qu'elle soit, sans la casse, d'un journal
comme d'un événement ; Sentry les ajoute aussi à son denylist (``PROJECT_KEYS`` de
``core/sentry.py``)."""

COORDINATE_RUN = re.compile(r"-?\d{1,3}\.\d{4,}(?:[^\d]{1,20}-?\d{1,3}\.\d{4,})+")
"""Une position écrite dans une chaîne : au moins deux décimales fines voisines, retirées ensemble.

La suite part entière : retirées deux par deux, ``12.3456, 48.858370, 2.294481`` gardait sa
longitude.

La coordonnée se reconnaît à ses **voisines**, jamais à un nombre isolé sans nom : un horodatage ISO
(``…:35.751365Z``) porte exactement la même forme décimale, et un motif à un seul nombre les
emporterait tous — on assainirait alors la seule chose qui permet de dater une erreur. Le
séparateur, lui, est délibérément large : la virgule seule laissait passer ``lat=…&lon=…``, un WKT
``POINT(… …)``, un JSON sérialisé et un saut de ligne, tous mesurés. Le **tiret** en fait partie :
l'exclure pour préserver le signe d'une longitude négative ne protégeait de rien — c'est le passage
entier qui est remplacé, signe compris — et laissait passer ``hote-48.858370-2.294481``. Le faux
positif assumé est l'intervalle à quatre décimales (``12.345678-98.765432``), assaini pour rien,
comme la paire de durées jointe par une virgule l'est déjà.

Une position voyage aussi sous forme de **nombres**, et le motif ne peut rien pour elle : c'est
``redact_degree_pair`` qui la reconnaît, par la même règle de la paire. Les deux natures sont
épinglées ensemble par ``FORMES_DE_POSITION`` dans les tests.
"""

NAMED_COORDINATE = re.compile(
    r"(?:latitude|longitude|(?<![^\W\d_])(?:lat|lon))(?![^\W\d_])[^\d]{1,20}\d{1,3}\.\d+",
    re.IGNORECASE,
)
"""Une décimale que son nom désigne : elle part même seule, et même à une décimale.

``[^\\W\\d_]`` est une lettre, de toute écriture. Aucun nom n'en a une derrière lui (« latence »,
« latéral »), et les deux courts n'en ont pas non plus devant (« selon 12.5 ») ; ``_`` n'en est pas
une, d'où ``start_lat``. Le séparateur est celui de ``COORDINATE_RUN``, signe compris, avec le même
faux positif assumé : ``lat=None, precision=12.5`` perd sa précision.
"""

POSITION_PATTERNS = (COORDINATE_RUN, NAMED_COORDINATE)
"""Les positions d'une chaîne, dans cet ordre, et **après** les jetons : une décimale retirée au
milieu d'un jeton le couperait en deux, et sa fin ne se reconnaîtrait plus. La suite passe avant le
nom, qui n'emporte que la première décimale et laisserait la seconde isolée."""

DEGREE_LIMIT = 180.0
"""La plus grande valeur absolue qu'un degré prenne — au-delà, ce n'est pas une longitude."""

DEGREE_PRECISION = 4
"""Décimales minimales pour qu'un nombre soit tenu pour une coordonnée.

Quatre décimales valent environ 11 m. En dessous, la valeur ne localise plus personne, et le seuil
évite d'emporter les nombres ronds que le code produit partout — un `1.0`, un `0.25`.
"""


def _looks_like_degree(value: object) -> bool:
    """Dit si ce **nombre** a la forme d'une composante de coordonnée.

    Une forme, pas une certitude : `12.345678` peut être une durée. C'est pourquoi cette fonction
    ne décide rien seule — voir ``redact_degree_pair``.
    """
    if not isinstance(value, float):
        return False
    return abs(value) <= DEGREE_LIMIT and len(repr(value).partition(".")[2]) >= DEGREE_PRECISION


def redact_degree_pair(values: Iterable[object]) -> list[object]:
    """Rend ces valeurs voisines, sans leurs degrés s'ils sont **au moins deux**.

    C'est la même règle que pour les chaînes, transposée aux nombres : **une position se reconnaît
    à la paire**. Un flottant isolé est indécidable — durée, prix, moyenne — et le retirer
    emporterait la moitié des nombres d'un événement. Deux flottants de forme géographique dans le
    **même conteneur** — la liste des paramètres d'un log, le contexte d'une frame, un `extra`, une
    ligne de journal — sont une position bien plus souvent qu'une coïncidence.

    Le faux positif assumé est un conteneur de deux mesures fines (`{"p50": 12.345678, "p99":
    98.765432}`), qui sera assaini pour rien. L'asymétrie est voulue : perdre un centile se voit et
    se répare, laisser fuir une position ne se voit pas et ne se répare pas (cadrage §12.3).
    """
    siblings = list(values)
    if sum(map(_looks_like_degree, siblings)) < 2:
        return siblings
    return [REDACTED if _looks_like_degree(value) else value for value in siblings]


class _Masking(NamedTuple):
    """Ce qu'une descente retire : la valeur de ces clés, ces motifs dans une chaîne, et ce que des
    valeurs voisines révèlent ensemble."""

    keys: frozenset[str]
    patterns: tuple[re.Pattern[str], ...]
    redact_siblings: Callable[[Iterable[object]], list[object]]


_KEYS = TOKEN_KEYS | POSITION_KEYS

_KEYS_AND_TOKENS = _Masking(_KEYS, TOKEN_PATTERNS, redact_siblings=list)

_KEYS_TOKENS_AND_POSITIONS = _Masking(
    _KEYS, (*TOKEN_PATTERNS, *POSITION_PATTERNS), redact_siblings=redact_degree_pair
)

_UNRENDERED = (int, float, type(None))
"""Les feuilles qu'un rendu écrit telles quelles, sans ``repr`` qui puisse porter une valeur à
retirer."""


def redact_text(text: str, patterns: Iterable[re.Pattern[str]]) -> str:
    """Retire de ce texte chaque motif, dans l'ordre donné."""
    for pattern in patterns:
        text = pattern.sub(REDACTED, text)
    return text


def _redact(value: object, masking: _Masking) -> object:
    """Rend ``value`` sans ce que ``masking`` retire, sans jamais toucher l'original.

    Descend dans toute correspondance, liste ou tuple, rendus en ``dict``, ``list`` et ``tuple``
    quel que soit leur type : le constructeur d'une sous-classe — un tuple nommé,
    ``sys.version_info`` — ne prend pas forcément un itérable, et les deux rendus en aval écrivent
    une séquence en tableau, sous-classe ou non (``json.dumps`` ; ``sequence_types`` du
    ``serializer.py`` de Sentry). Une correspondance garde ses clés telles quelles. Tout autre objet
    est écrit en aval par son ``repr`` — le ``JSONRenderer`` de structlog
    (``_json_fallback_handler``) comme le sérialiseur de Sentry (``safe_repr``) : il est remplacé
    par son ``repr`` assaini si ce ``repr`` portait une valeur à retirer, et rendu tel quel sinon.
    """
    if isinstance(value, str):
        return redact_text(value, masking.patterns)
    if isinstance(value, Mapping):
        return {
            key: REDACTED
            if isinstance(key, str) and key.lower() in masking.keys
            else _redact(inner, masking)
            for key, inner in zip(value, masking.redact_siblings(value.values()), strict=True)
        }
    if isinstance(value, list | tuple):
        redacted = [_redact(inner, masking) for inner in masking.redact_siblings(value)]
        return redacted if isinstance(value, list) else tuple(redacted)
    if isinstance(value, _UNRENDERED):
        return value
    rendered = repr(value)
    clean = redact_text(rendered, masking.patterns)
    return value if clean == rendered else clean


def redact(value: object) -> object:
    """Rend ``value`` sans jeton ni valeur d'une clé de position, sans jamais toucher l'original.

    Une position sans clé y reste : dans un événement Sentry, elle est l'affaire de ``scrub``.
    """
    return _redact(value, _KEYS_AND_TOKENS)


def redact_line(
    _: object, __: str, event: MutableMapping[str, object]
) -> MutableMapping[str, object]:
    """Le processeur structlog : la ligne entière, sans jeton ni position."""
    return cast(MutableMapping[str, object], _redact(event, _KEYS_TOKENS_AND_POSITIONS))
