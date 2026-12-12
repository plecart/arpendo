"""Un compteur à fenêtre fixe, en mémoire : combien de fois une clé a servi depuis son ouverture."""

import heapq
import math
import time
from collections.abc import Callable, Iterator


class FixedWindowCounter:
    """Compte les passages par clé, chacune dans sa propre fenêtre fixe.

    La fenêtre d'une clé s'ouvre à son **premier** passage et dure ``window`` secondes ; elle ne
    glisse pas. À sa clôture, la clé disparaît, et le passage suivant en ouvre une neuve. Une
    fenêtre glissante serait plus juste aux bords ; l'anti-abus n'a pas besoin de cette justesse.

    **Synchrone, et c'est ce qui le rend juste sans verrou** : aucune de ses méthodes n'attend, donc
    sur la boucle d'événements de l'api, un passage ne peut pas s'intercaler dans un autre.

    Les fenêtres closes sont purgées au passage suivant, quelle que soit sa clé : un tas range les
    échéances, et chaque passage ne retire que celles qui sont échues — chaque clé y entre et en
    sort une fois par fenêtre, sans balayage de toutes les clés à chaque requête.

    Une instance par usage et par application, jamais un singleton de module : deux applications
    de test ne partagent ainsi aucun compteur.

    Args:
        clock: la source du temps, en secondes croissantes. ``time.monotonic`` par défaut : une
            horloge murale qui recule rouvrirait des fenêtres ou les prolongerait.
    """

    def __init__(self, clock: Callable[[], float] = time.monotonic) -> None:
        self._clock = clock
        # ponytail: mémoire d'un seul processus — l'api n'en a qu'un (ADR backend-01) ; plusieurs
        # processus mettraient ces compteurs en base (ADR backend-09, « Conséquences »).
        self._windows: dict[str, tuple[int, float]] = {}
        self._closings: list[tuple[float, str]] = []

    def hit(self, key: str, quota: int, window: int) -> int | None:
        """Compte un passage de ``key`` et dit s'il dépasse ``quota`` dans sa fenêtre.

        Args:
            key: ce qui est compté — une adresse, un compte, préfixés par l'appelant s'il compte
                plusieurs choses dans le même compteur.
            quota: le nombre de passages autorisés par fenêtre.
            window: la durée de la fenêtre, en secondes, prise en compte à son ouverture seulement.

        Returns:
            ``None`` si le passage est dans le quota ; sinon les secondes jusqu'à la clôture de la
            fenêtre, arrondies au-dessus — donc au moins 1, puisqu'une fenêtre encore ouverte a
            toujours un reste strictement positif.
        """
        now = self._clock()
        self._drop_closed(now)
        count, closes_at = self._windows.get(key, (0, now + window))
        if not count:
            heapq.heappush(self._closings, (closes_at, key))
        self._windows[key] = (count + 1, closes_at)
        return None if count < quota else math.ceil(closes_at - now)

    def _drop_closed(self, now: float) -> None:
        """Retire chaque fenêtre dont l'échéance est atteinte, la plus proche d'abord."""
        while self._closings and self._closings[0][0] <= now:
            _, key = heapq.heappop(self._closings)
            del self._windows[key]

    def __iter__(self) -> Iterator[str]:
        """Les clés tenues — celles dont la fenêtre n'a pas encore été purgée."""
        return iter(self._windows)
