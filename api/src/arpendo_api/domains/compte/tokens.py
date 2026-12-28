"""Les jetons d'une session (ADR ``backend-09``) : d'accès, signé ; de rafraîchissement, opaque."""

import hashlib
import secrets
import uuid
from datetime import UTC, datetime
from typing import NamedTuple

import jwt

from arpendo_api.core.settings import ConfigurationError

ACCESS_ALGORITHM = "HS256"
"""L'algorithme des jetons d'accès, le seul que la vérification admette (décision 1)."""

ACCESS_CLAIMS = ["sub", "sid", "iat", "exp"]
"""Les revendications d'un jeton d'accès : toutes requises à la vérification."""

REFRESH_TOKEN_BYTES = 32
"""L'aléa d'un jeton de rafraîchissement : 256 bits, qui ne se retrouvent pas depuis leur
empreinte — d'où une empreinte sans sel ni poivre (décision 2)."""

_jwt = jwt.PyJWT(options={"enforce_minimum_key_length": True})
"""Le PyJWT des jetons d'accès, qui **refuse** une clé HMAC trop courte au lieu d'en avertir.

L'option n'a d'effet que posée sur une instance : ``jwt.encode``, le module, passe par une instance
globale où elle vaut ``False``, et une clé de 16 octets n'y lève qu'un ``InsecureKeyLengthWarning``
(PyJWT 2.15.1, ``api_jws.py``, ``PyJWS.encode``). Ici elle lève ``InvalidKeyError`` sous 32 octets
pour HS256 — la taille du condensat SHA-256, RFC 7518 §3.2 (``algorithms.py``,
``HMACAlgorithm.check_key_length``).
"""


class InvalidAccessToken(Exception):
    """Un jeton d'accès refusé, quelle qu'en soit la raison : la cause PyJWT la porte."""


class AccessClaims(NamedTuple):
    """Ce qu'un jeton d'accès valide désigne : un compte, la session qui l'a émis, et
    l'instant où il cesse de valoir."""

    account_id: uuid.UUID
    session_id: uuid.UUID
    expires_at: datetime


def issue_access_token(
    key: str, account_id: uuid.UUID, session_id: uuid.UUID, now: datetime, ttl_seconds: int
) -> str:
    """Signe un jeton d'accès : ``sub``, ``sid``, ``iat`` et ``exp`` = ``iat`` + sa durée de vie.

    L'instant est un paramètre, celui de l'horloge que l'application porte : l'émission ne lit
    jamais l'heure elle-même.
    """
    issued_at = int(now.timestamp())
    claims = {
        "sub": str(account_id),
        "sid": str(session_id),
        "iat": issued_at,
        "exp": issued_at + ttl_seconds,
    }
    return _jwt.encode(claims, key, algorithm=ACCESS_ALGORITHM)


def verify_access_token(token: str, key: str) -> AccessClaims:
    """Vérifie la signature, l'algorithme et les quatre revendications d'un jeton d'accès.

    L'expiration se lit sur l'horloge murale, celle de PyJWT (``api_jwt.py``,
    ``_validate_claims``), sans tolérance : l'horloge de l'application ne règle que l'émission.

    Raises:
        InvalidAccessToken: pour tout refus — signature, algorithme, revendication absente,
            expiration, ``sub`` ou ``sid`` qui n'est pas un UUID écrit en chaîne.
    """
    try:
        claims = _jwt.decode(
            token, key, algorithms=[ACCESS_ALGORITHM], options={"require": ACCESS_CLAIMS}
        )
        return AccessClaims(
            _uuid_claim(claims["sub"]),
            _uuid_claim(claims["sid"]),
            datetime.fromtimestamp(claims["exp"], UTC),
        )
    except (jwt.PyJWTError, ValueError) as refused:
        raise InvalidAccessToken from refused


def _uuid_claim(value: object) -> uuid.UUID:
    """Une revendication qui désigne un compte ou une session : un UUID, écrit en chaîne.

    Raises:
        ValueError: pour toute autre valeur — ``uuid.UUID`` lèverait ``AttributeError`` sur un
            nombre.
    """
    if not isinstance(value, str):
        raise ValueError("revendication hors chaîne")
    return uuid.UUID(value)


def check_access_token_key(key: str) -> None:
    """Signe un jeton de contrôle : la clé qui ne signe pas arrête le démarrage, sans s'écrire.

    Le jeton de contrôle de l'ADR ``backend-09`` (décision 1, « La clé ») : sous 32 octets — ou
    une clé que PyJWT refuse en HMAC, comme une clé PEM —, ``create_app`` s'arrête.

    Raises:
        ConfigurationError: qui nomme le réglage, jamais sa valeur ; ``from None``, pour que la
            trace de PyJWT ne s'imprime pas au-dessus (règle de ``Secret``, ``core/settings.py``).
    """
    try:
        _jwt.encode({}, key, algorithm=ACCESS_ALGORITHM)
    except jwt.InvalidKeyError:
        raise ConfigurationError(
            "Configuration invalide — auth_access_token_key: clé refusée pour HS256, "
            "32 octets aléatoires au moins"
        ) from None


def new_refresh_token() -> str:
    """Un jeton de rafraîchissement neuf : 32 octets aléatoires, en base64url."""
    return secrets.token_urlsafe(REFRESH_TOKEN_BYTES)


def refresh_digest(token: str) -> bytes:
    """L'empreinte SHA-256 d'un jeton de rafraîchissement — seule rangée en base."""
    return hashlib.sha256(token.encode()).digest()
