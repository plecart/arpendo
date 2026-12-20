"""Le masquage des jetons : aucun jeton n'atteint un journal ni Sentry (décision 1 de #154).

Les jetons de l'authentification — le jeton d'identité Google, le jeton d'accès, le jeton de
rafraîchissement et le nonce —, comme les jetons Mapbox, ont des formes qu'on reconnaît sans savoir
où ils logent. ``redact`` les retire de toute valeur : une chaîne, un conteneur qu'elle descend,
ou l'objet qu'un rendu écrira par son ``repr``. Deux consommateurs : le processeur
``redact_tokens`` de la chaîne partagée des journaux (``core/logs.py``), et le filtre de Sentry
(``core/sentry.py``).
"""

import re
from collections.abc import Mapping, MutableMapping
from typing import cast

REDACTED = "[retiré]"
"""Ce qui remplace un jeton, ou une valeur rangée sous la clé d'un jeton — celui de Sentry aussi.
Explicite : une valeur simplement absente se lit comme un bug."""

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

_UNRENDERED = (int, float, type(None))
"""Les feuilles qu'un rendu écrit telles quelles, sans ``repr`` qui puisse porter un jeton."""


def redact_text(text: str) -> str:
    """Retire de ce texte chaque forme de jeton."""
    for pattern in TOKEN_PATTERNS:
        text = pattern.sub(REDACTED, text)
    return text


def redact(value: object) -> object:
    """Rend ``value`` sans jeton, sans jamais toucher l'original.

    Descend dans toute correspondance, liste ou tuple, rendus en ``dict``, ``list`` et ``tuple``
    quel que soit leur type : le constructeur d'une sous-classe — un tuple nommé,
    ``sys.version_info`` — ne prend pas forcément un itérable, et les deux rendus en aval écrivent
    une séquence en tableau, sous-classe ou non (``json.dumps`` ; ``sequence_types`` du
    ``serializer.py`` de Sentry). La valeur d'une clé de ``TOKEN_KEYS`` est retirée entière. Tout
    autre objet est écrit en aval par son ``repr`` — le ``JSONRenderer`` de structlog
    (``_json_fallback_handler``) comme le sérialiseur de Sentry (``safe_repr``) : il est remplacé
    par son ``repr`` assaini si ce ``repr`` portait un jeton, et rendu tel quel sinon.
    """
    if isinstance(value, str):
        return redact_text(value)
    if isinstance(value, Mapping):
        return {
            key: REDACTED if isinstance(key, str) and key.lower() in TOKEN_KEYS else redact(inner)
            for key, inner in value.items()
        }
    if isinstance(value, list):
        return [redact(inner) for inner in value]
    if isinstance(value, tuple):
        return tuple(redact(inner) for inner in value)
    if isinstance(value, _UNRENDERED):
        return value
    rendered = repr(value)
    redacted = redact_text(rendered)
    return value if redacted == rendered else redacted


def redact_tokens(
    _: object, __: str, event: MutableMapping[str, object]
) -> MutableMapping[str, object]:
    """Le processeur structlog : la ligne entière, sans jeton."""
    return cast(MutableMapping[str, object], redact(event))
