"""Le magasin des nonces que le serveur émet pour la connexion Google (ADR ``backend-08``)."""

import math
import secrets
import time
from collections import OrderedDict
from collections.abc import Callable

NONCE_BYTES = 32
"""L'aléa d'un nonce : 32 octets, ``secrets.token_urlsafe(32)``."""

NONCE_TTL_SECONDS = 600
"""La durée de vie d'un nonce : 10 minutes."""

NONCE_CAPACITY = 10_000
"""Le nombre de nonces vivants que le magasin tient au plus."""


class NonceStoreFull(Exception):
    """Le magasin est plein de nonces vivants : la demande est refusée, aucun n'est évincé.

    Attributs :
        retry_after: les secondes jusqu'à l'expiration du plus ancien, arrondies au-dessus — donc
            au moins 1.
    """

    def __init__(self, retry_after: int) -> None:
        super().__init__(retry_after)
        self.retry_after = retry_after


class NonceStore:
    """Émet des nonces et les consomme une fois, dans les 10 minutes de leur émission.

    **Plein, il refuse** (décision 5 de #154) : une éviction ferait échouer la connexion en cours
    d'un joueur, là où le refus garde la mémoire bornée et le débit par IP rend le remplissage
    coûteux. Les expirés sont purgés avant que le magasin ne se dise plein.

    **Synchrone et sans verrou, comme** ``FixedWindowCounter`` : aucune méthode n'attend, donc sur
    la boucle d'événements une émission ne peut pas s'intercaler dans une consommation. C'est aussi
    ce qui interdit de l'appeler depuis le pool de fils, où un fil le muterait en même temps que la
    boucle.

    La durée de vie est la même pour tous et l'horloge est monotone : l'ordre d'émission est donc
    l'ordre d'expiration, et le plus ancien est toujours en tête. Un ``OrderedDict`` tient les deux
    — la consommation par clé et la purge par la tête, chacune en temps constant.

    Une instance par application, dans ``app.state`` : deux applications de test ne partagent aucun
    nonce. Un redémarrage les perd tous, et la connexion en cours se relance (décision 4).

    Args:
        clock: la source du temps, en secondes croissantes — ``time.monotonic`` par défaut.
    """

    def __init__(self, clock: Callable[[], float] = time.monotonic) -> None:
        self._clock = clock
        # ponytail: mémoire d'un seul processus — l'api n'en a qu'un (ADR backend-01) ; plusieurs
        # processus mettraient les nonces en base (ADR backend-09, « Conséquences »).
        self._expiries: OrderedDict[str, float] = OrderedDict()

    def issue(self) -> str:
        """Émet un nonce neuf, valable ``NONCE_TTL_SECONDS``.

        Raises:
            NonceStoreFull: si ``NONCE_CAPACITY`` nonces vivants attendent déjà.
        """
        now = self._purge()
        if len(self._expiries) >= NONCE_CAPACITY:
            oldest_expiry = next(iter(self._expiries.values()))
            raise NonceStoreFull(math.ceil(oldest_expiry - now))
        nonce = secrets.token_urlsafe(NONCE_BYTES)
        self._expiries[nonce] = now + NONCE_TTL_SECONDS
        return nonce

    def consume(self, nonce: str) -> bool:
        """Consomme un nonce : vrai s'il était vivant, et il ne l'est plus ensuite."""
        self._purge()
        return self._expiries.pop(nonce, None) is not None

    def _purge(self) -> float:
        """Retire les nonces expirés, le plus ancien d'abord, et rend l'instant présent."""
        now = self._clock()
        while self._expiries and next(iter(self._expiries.values())) <= now:
            self._expiries.popitem(last=False)
        return now
