"""La diffusion des changements aux flux ouverts, depuis la mémoire de l'``api`` (cadrage §13.8).

Un réveil dit qu'un journal a grandi, jamais ce qui y est entré : chaque flux relit le journal
depuis son curseur. C'est ce qui tient l'ordre, et ce qui rend un réveil de trop sans effet.
"""

import asyncio
import uuid
from collections.abc import AsyncGenerator, AsyncIterator, Iterator
from contextlib import asynccontextmanager, contextmanager, suppress
from dataclasses import dataclass, field

import structlog

from arpendo_api.core.journal import JOURNAL_CHANNEL
from arpendo_api.core.resources import Resources
from arpendo_api.db.session import open_snapshot
from arpendo_api.domains.flux.lecture import Changes, read_changes

log = structlog.get_logger(__name__)

MAX_STREAMS_PER_ACCOUNT = 2
"""Les flux simultanés d'un compte (étude 04, §2). Un de plus finit le plus ancien : la connexion
d'un téléphone qui a perdu le réseau reste ouverte ici, et sa place ne doit rien lui coûter."""

LISTEN_RETRY_SECONDS = 1.0
"""La pause avant de rouvrir l'écoute de PostgreSQL."""


@dataclass(eq=False)
class Stream:
    """Un flux ouvert ; ``closed`` dès qu'il n'a plus sa place, même si sa réponse court encore."""

    account_id: uuid.UUID
    game_id: uuid.UUID
    closed: bool = False


@dataclass(eq=False)
class _Signal:
    """Le journal d'une partie tel qu'il est jusqu'au prochain réveil : ``raised`` dit qu'il a
    grandi ; ``reads`` porte ses lectures en cours, par curseur, que tous ses flux partagent."""

    raised: asyncio.Event = field(default_factory=asyncio.Event)
    reads: dict[int, asyncio.Task[Changes]] = field(default_factory=dict)


class Broadcaster:
    """Les flux ouverts d'une application, et ce qui les réveille. Juste sans verrou : l'``api`` est
    un processus unique (ADR ``backend-01``), et tout se passe sur sa boucle."""

    def __init__(self, resources: Resources) -> None:
        self._resources = resources
        # ponytail: parcourue à chaque ouverture et à chaque fin ; un compte par clé si un jour les
        # flux ouverts se comptent par milliers.
        self._streams: list[Stream] = []
        self._signals: dict[uuid.UUID, _Signal] = {}
        self._reads: set[asyncio.Task[Changes]] = set()
        self._stopping = False

    def wake(self, game_id: uuid.UUID) -> None:
        """Le journal de cette partie a peut-être grandi : ses flux le relisent."""
        signal = self._signals.get(game_id)
        if signal is not None:
            self._signals[game_id] = _Signal()
            signal.raised.set()

    def wake_all(self) -> None:
        for game_id in list(self._signals):
            self.wake(game_id)

    def stop(self) -> None:
        """Finit tous les flux, ouverts ou à venir : l'``api`` s'arrête."""
        self._stopping = True
        self.wake_all()

    @contextmanager
    def open_stream(self, account_id: uuid.UUID, game_id: uuid.UUID) -> Iterator[Stream]:
        """Tient la place d'un flux de ce compte, que ``follow`` suit ; au-delà de
        ``MAX_STREAMS_PER_ACCOUNT``, prend celle du plus ancien, qui finit."""
        own = [stream for stream in self._streams if stream.account_id == account_id]
        if len(own) >= MAX_STREAMS_PER_ACCOUNT:
            self.wake(own[0].game_id)
            self._close(own[0])
        stream = Stream(account_id, game_id)
        self._streams.append(stream)
        self._signals.setdefault(game_id, _Signal())
        try:
            yield stream
        finally:
            self._close(stream)

    def _close(self, stream: Stream) -> None:
        """Rend la place de ce flux, sans attendre la fin de sa réponse : vers un client disparu,
        elle peut ne jamais partir. Ne réveille personne : base coupée, les autres flux de la partie
        tomberaient avec lui."""
        if stream.closed:
            return
        stream.closed = True
        self._streams.remove(stream)
        if all(other.game_id != stream.game_id for other in self._streams):
            del self._signals[stream.game_id]

    async def follow(self, stream: Stream, cursor: int, deadline: float) -> AsyncGenerator[Changes]:
        """Ce qui a changé depuis ce curseur, puis à chaque réveil, vide ou non, jusqu'à
        ``deadline``, à l'horloge de la boucle, à l'arrêt, ou à la perte de sa place.

        Le signal se note **avant** de lire : un changement commis pendant la lecture le lève déjà.

        Raises:
            UnusableCursor
        """
        loop = asyncio.get_running_loop()
        while not (self._stopping or stream.closed) and loop.time() < deadline:
            signal = self._signals[stream.game_id]
            changes = await self._read_shared(signal, stream.game_id, cursor)
            yield changes
            cursor = changes.cursor
            with suppress(TimeoutError):
                async with asyncio.timeout_at(deadline):
                    await signal.raised.wait()

    async def _read_shared(self, signal: _Signal, game_id: uuid.UUID, cursor: int) -> Changes:
        """La lecture de ce curseur sous ce signal, une seule pour tous les flux qui la demandent
        pendant qu'elle court. Un flux coupé ne l'interrompt pas pour les autres.

        Finie, elle ne se garde pas : la suppression du compte d'un joueur déjà parti ne réveille
        personne, et son pseudo y resterait (décision 9 de #252).
        """
        read = signal.reads.get(cursor)
        if read is None:
            read = signal.reads[cursor] = asyncio.create_task(self._read(game_id, cursor))
            self._reads.add(read)

            def settle(done: asyncio.Task[Changes]) -> None:
                self._reads.discard(done)
                del signal.reads[cursor]

            read.add_done_callback(settle)
        return await asyncio.shield(read)

    async def _read(self, game_id: uuid.UUID, cursor: int) -> Changes:
        async with self._resources.sessionmaker() as session:
            await open_snapshot(session)
            return await read_changes(session, game_id, cursor)

    @asynccontextmanager
    async def listening(self) -> AsyncIterator[None]:
        """Écoute PostgreSQL le temps du contexte, sans attendre que la base réponde."""
        listener = asyncio.create_task(self._listen())
        try:
            yield
        finally:
            tasks = [listener, *self._reads]
            for task in tasks:
                task.cancel()
            await asyncio.gather(*tasks, return_exceptions=True)

    async def _listen(self) -> None:
        while True:
            try:
                await self._listen_once()
            except Exception as error:
                log.warning("flux.ecoute_perdue", cause=repr(error))
            await asyncio.sleep(LISTEN_RETRY_SECONDS)

    async def _listen_once(self) -> None:
        """Réveille la partie que nomme chaque annonce de ``record_event``, jusqu'à la chute de la
        connexion.

        Raises:
            ConnectionError: la connexion est tombée.
        """
        lost = asyncio.Event()
        async with self._resources.engine.connect() as connection:
            driver = (await connection.get_raw_connection()).driver_connection
            assert driver is not None
            try:
                driver.add_termination_listener(lambda _: lost.set())
                await driver.add_listener(
                    JOURNAL_CHANNEL, lambda _, __, ___, game_id: self.wake(uuid.UUID(game_id))
                )
                # Ce qui s'est écrit avant ce point n'a été annoncé à personne.
                self.wake_all()
                await lost.wait()
            finally:
                # Rendue au pool, elle écouterait encore.
                await connection.invalidate()
        raise ConnectionError("connexion d'écoute fermée")
