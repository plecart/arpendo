"""Apprendre l'arrêt du processus avant que le cycle de vie ne finisse.

uvicorn attend la fin des réponses ouvertes **avant** d'envoyer ``lifespan.shutdown``
(``uvicorn/server.py``, ``Server.shutdown``) : une réponse sans fin ne peut l'apprendre que du
signal.
"""

import asyncio
import signal
import threading
from collections.abc import Callable, Iterator
from contextlib import contextmanager
from types import FrameType

EXIT_SIGNALS = (signal.SIGINT, signal.SIGTERM)


@contextmanager
def on_exit_signal(notify: Callable[[], None]) -> Iterator[None]:
    """Appelle ``notify`` dans la boucle courante à chaque signal d'arrêt, puis le gestionnaire déjà
    en place, remis à la sortie.

    Un signal que personne ne gère garde son effet : l'intercepter empêcherait le processus de
    mourir. Hors du fil principal, où ``signal.signal`` lève, rien n'est posé.
    """
    if threading.current_thread() is not threading.main_thread():
        yield
        return
    loop = asyncio.get_running_loop()
    handled = {n: handler for n in EXIT_SIGNALS if callable(handler := signal.getsignal(n))}

    def chained(number: int, frame: FrameType | None) -> None:
        loop.call_soon_threadsafe(notify)
        handled[signal.Signals(number)](number, frame)

    for number in handled:
        signal.signal(number, chained)
    try:
        yield
    finally:
        for number, handler in handled.items():
            signal.signal(number, handler)
