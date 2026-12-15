"""Le vérificateur du jeton d'identité Google (ADR ``backend-08``) : sept contrôles, une erreur."""

from typing import Any

import jwt
from starlette.concurrency import run_in_threadpool

from arpendo_api.domains.compte.nonces import NonceStore

GOOGLE_CERTS_URL = "https://www.googleapis.com/oauth2/v3/certs"
"""Où Google publie ses clés publiques — « regularly rotated » (ADR ``backend-08``, contexte)."""

KEYS_LIFESPAN_SECONDS = 3600
"""Une heure de cache, sous le ``max-age`` relevé (5 h 08) ; un ``kid`` inconnu fait relire."""

KEYS_TIMEOUT_SECONDS = 5

GOOGLE_ISSUERS = ["https://accounts.google.com", "accounts.google.com"]

CLOCK_SKEW_SECONDS = 30
"""La tolérance d'horloge sur ``exp`` (contrôle 4)."""

REQUIRED_CLAIMS = ["exp", "iat", "iss", "aud", "sub", "nonce"]

SUB_MAX_LENGTH = 255
"""Google : « Maximum length of 255 case-sensitive ASCII » (contrôle 6)."""


class InvalidIdToken(Exception):
    """Un jeton d'identité refusé. Le client n'en apprend rien de plus que ``401``.

    Attributs :
        reason: la raison du refus, pour le journal du serveur — le nom de l'erreur PyJWT, ou
            celle d'un contrôle propre au vérificateur. Jamais le jeton, ni rien qui en vienne.
    """

    def __init__(self, reason: str) -> None:
        super().__init__(reason)
        self.reason = reason


def google_keys() -> jwt.PyJWKClient:
    """La source des clés de Google, pour toute la vie de l'application (décision 2).

    Construite sans réseau : ``PyJWKClient`` ne lit les clés qu'à la première vérification
    (PyJWT 2.15.1, ``jwks_client.py``).
    """
    return jwt.PyJWKClient(
        GOOGLE_CERTS_URL, lifespan=KEYS_LIFESPAN_SECONDS, timeout=KEYS_TIMEOUT_SECONDS
    )


def _decode(id_token: str, keys: jwt.PyJWKClient, audience: str) -> dict[str, Any]:
    """Les contrôles 1 à 5 par PyJWT, et la présence de ``sub`` et ``nonce`` — bloquant.

    La clé se lit par le ``kid`` de l'en-tête, et sa lecture peut partir sur le réseau.
    """
    return jwt.decode(
        id_token,
        keys.get_signing_key_from_jwt(id_token),
        algorithms=["RS256"],
        audience=audience,
        issuer=GOOGLE_ISSUERS,
        leeway=CLOCK_SKEW_SECONDS,
        options={"require": REQUIRED_CLAIMS, "strict_aud": True},
    )


def _is_google_sub(sub: str) -> bool:
    return 1 <= len(sub) <= SUB_MAX_LENGTH and sub.isascii()


async def verify_id_token(
    id_token: str, keys: jwt.PyJWKClient, audience: str, nonces: NonceStore
) -> str:
    """Vérifie un jeton d'identité Google, consomme son nonce, et rend son ``sub``.

    **Le décodage tourne dans le pool de fils** : la lecture des clés est bloquante, et l'api est
    un processus unique dont la boucle sert aussi les flux SSE (ADR ``backend-08``, décision 2).
    **Le nonce se consomme sur la boucle, après** : le magasin est sans verrou, et un fil qui le
    muterait en même temps que la boucle le corromprait.

    Args:
        id_token: le jeton présenté par le client.
        keys: la source des clés — celle de Google en production, une clé locale dans les tests
            (ADR ``backend-08``, « Conséquences »).
        audience: le client Web de Google, l'``aud`` exact attendu.
        nonces: le magasin de l'application, où le nonce du jeton doit être vivant.

    Returns:
        Le ``sub`` du jeton, l'identifiant du joueur chez Google — la seule chose qu'on en garde.

    Raises:
        InvalidIdToken: au premier contrôle qui échoue ; le nonce n'est consommé qu'en dernier.
    """
    try:
        claims = await run_in_threadpool(_decode, id_token, keys, audience)
    except jwt.PyJWTError as refused:
        raise InvalidIdToken(type(refused).__name__) from None
    sub: str = claims["sub"]  # une chaîne : PyJWT l'a vérifié (``verify_sub``, actif par défaut)
    nonce = claims["nonce"]
    if not _is_google_sub(sub):
        raise InvalidIdToken("sub_hors_format")
    if not (isinstance(nonce, str) and nonces.consume(nonce)):
        raise InvalidIdToken("nonce_refuse")
    return sub
