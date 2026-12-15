"""Les identifiants du schéma : des UUIDv7, tirés côté Python (ADR ``backend-10``).

« Triables et non énumérables » (cadrage §12.4) : l'instant de la création en tête, de l'aléa
ensuite, tiré de ``secrets`` comme la RFC 9562 le recommande (§6.9).
"""

import secrets
import time
import uuid


def uuid7(timestamp_ms: int | None = None) -> uuid.UUID:
    """Un UUIDv7, champ par champ comme la RFC 9562 les range (§5.7).

    Args:
        timestamp_ms: l'instant, en millisecondes Unix ; l'horloge du système à défaut.
    """
    # ponytail: Python 3.13 n'a pas `uuid.uuid7`, que 3.14 apporte — le prendre à la montée. Sans
    # compteur (RFC 9562 §6.2, facultatif) : deux identifiants d'une même milliseconde se rangent
    # au hasard, quand celui de 3.14 les range dans l'ordre de leur naissance.
    if timestamp_ms is None:
        timestamp_ms = time.time_ns() // 1_000_000
    return uuid.UUID(
        int=timestamp_ms << 80  # unix_ts_ms, 48 bits
        | 0x7 << 76  # ver
        | secrets.randbits(12) << 64  # rand_a
        | 0b10 << 62  # var
        | secrets.randbits(62)  # rand_b
    )
