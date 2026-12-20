"""Le jeton Mapbox temporaire (#80) : le client de la Tokens API, et le cache du jeton qu'elle émet.

L'api détient le seul secret Mapbox, ``arpendo-api-tokens`` (``documents/setup/mapbox.md`` §1), et
en tire des jetons temporaires ``tk.`` pour l'app, qui n'en embarque aucun. **Un seul** jeton est
partagé par tous les clients, gardé dans la mémoire de l'api — un processus unique (cadrage
§13.8) : redémarrer l'api vide le cache, et la requête suivante en émet un neuf.

Sans FastAPI ni domaine : ce module ne connaît que ``httpx``, le journal et l'instant qu'on lui
donne.
"""

import asyncio
from dataclasses import dataclass
from datetime import UTC, datetime, timedelta
from urllib.parse import quote

import httpx
import structlog

TOKENS_API_URL = "https://api.mapbox.com/tokens/v2/{username}"
"""« Create a temporary token » (https://docs.mapbox.com/api/accounts/tokens/, lue le 20 décembre
2026) : ``POST /tokens/v2/{username}``, le secret en paramètre ``access_token``."""

MAP_TOKEN_SCOPES = ("styles:tiles", "styles:read", "fonts:read", "datasets:read")
"""Les portées du jeton temporaire, nommées une à une — et surtout pas ``vision:read``
(``documents/setup/mapbox.md``, « Le piège à connaître »). Le secret doit les porter toutes."""

TOKEN_LIFETIME = timedelta(minutes=59)
"""L'expiration demandée, comptée depuis l'appel. La Tokens API refuse en 422 un ``expires`` à plus
d'une heure (« Tokens API errors », même page) : la minute de marge couvre une horloge du serveur
en avance sur celle de Mapbox, ou une requête qui traîne."""

CACHE_MARGIN = timedelta(minutes=5)
"""Le jeton en cache n'est plus servi à moins de cinq minutes de son expiration : celui que l'app
reçoit du cache a toujours encore ce temps devant lui."""

TOKENS_API_TIMEOUT_SECONDS = 10.0
"""Le délai d'une émission ; dépassé, c'est une erreur de transport comme une autre."""

TEMPORARY_PREFIX = "tk."
"""Le préfixe d'un jeton temporaire : tout autre jeton rendu par la Tokens API est refusé."""

log = structlog.get_logger(__name__)


@dataclass(frozen=True, slots=True)
class MapToken:
    """Un jeton temporaire, et l'expiration que Mapbox lui a donnée — en UTC si elle n'en dit
    rien."""

    token: str
    expires_at: datetime


class MapboxUnavailable(Exception):
    """La Tokens API n'a pas rendu de jeton servable : un statut qui n'est pas 2xx, une erreur de
    transport, un délai dépassé ou une URL invalide, une réponse sans ``tk.`` ou sans expiration
    lisibles, ou dont l'expiration tombe déjà dans la marge du cache.

    Attributs :
        reason: la cause, pour le journal du serveur — ``HTTP <statut>``, le nom de l'exception,
            ``jeton`` pour un jeton qui n'est pas un ``tk.``, ou ``expiration`` pour une expiration
            dans la marge. Jamais le secret, ni l'URL qui le porte.
    """

    def __init__(self, reason: str) -> None:
        super().__init__(reason)
        self.reason = reason


def _mapbox_time(instant: datetime) -> str:
    """Un instant au format de la doc de la Tokens API, ``2016-09-15T19:27:53.000Z`` : en UTC, à la
    seconde — tronqué, jamais arrondi au-dessus de la borne."""
    return instant.astimezone(UTC).strftime("%Y-%m-%dT%H:%M:%S.000Z")


def _servable(token: MapToken, now: datetime) -> bool:
    """Si ``token`` peut être servi à ``now`` : à plus de ``CACHE_MARGIN`` de son expiration."""
    return now < token.expires_at - CACHE_MARGIN


def _read_token(response: httpx.Response) -> MapToken:
    """Le jeton d'une réponse de la Tokens API : tout 2xx dont le JSON porte un ``token`` en
    ``tk.`` et un ``expires`` ISO 8601 — la doc ne nomme pas son code de succès.

    Raises:
        MapboxUnavailable: pour toute autre réponse.
    """
    if not response.is_success:
        raise MapboxUnavailable(f"HTTP {response.status_code}")
    try:
        body = response.json()
        token, expires_at = body["token"], datetime.fromisoformat(body["expires"])
    except (ValueError, KeyError, TypeError) as unreadable:
        raise MapboxUnavailable(type(unreadable).__name__) from unreadable
    if not (isinstance(token, str) and token.startswith(TEMPORARY_PREFIX)):
        raise MapboxUnavailable("jeton")
    if expires_at.tzinfo is None:
        expires_at = expires_at.replace(tzinfo=UTC)
    return MapToken(token, expires_at)


def _read_outcome(issuing: asyncio.Task[MapToken]) -> None:
    """Lit l'issue d'une émission finie — son échec est déjà journalisé par ``_issue``."""
    if not issuing.cancelled():
        issuing.exception()


class MapTokenCache:
    """Le jeton temporaire courant, émis à la demande et gardé jusqu'à cinq minutes de son
    expiration.

    Une entrée, une émission à la fois : les demandes qui arrivent devant un cache vide ou périmé
    pendant une émission en partagent l'issue — un seul appel à Mapbox, réussi ou en échec. Une
    émission en échec ne met rien en cache ; la demande qui arrive après elle réémet. Une demande
    annulée n'annule pas l'émission que d'autres attendent.

    Args:
        username: le compte Mapbox, encodé en un segment du chemin de la Tokens API.
        secret: le jeton ``sk.`` d'émission, en clair — il ne sort de ce cache que vers Mapbox.
        transport: le transport de ``httpx`` ; omis, le réseau. Les tests y posent un
            ``httpx.MockTransport``.
    """

    def __init__(
        self, username: str, secret: str, transport: httpx.AsyncBaseTransport | None = None
    ) -> None:
        self._url = TOKENS_API_URL.format(username=quote(username, safe=""))
        self._secret = secret
        self._transport = transport
        self._issuing: asyncio.Task[MapToken] | None = None
        self._token: MapToken | None = None

    def _cached(self, now: datetime) -> MapToken | None:
        token = self._token
        return token if token is not None and _servable(token, now) else None

    async def current(self, now: datetime) -> MapToken:
        """Le jeton à servir à cet instant : celui du cache, ou celui de l'émission en cours —
        lancée par cette demande si aucune ne l'est.

        L'émission est une tâche qui copie le contexte de la demande qui la lance : ses lignes de
        journal portent le ``request_id`` de celle-ci, même pour les demandes qui la partagent.
        Son échec est lu dès qu'elle finit, pour qu'asyncio ne le signale pas en erreur quand plus
        aucune demande ne l'attend.

        Raises:
            MapboxUnavailable: si l'émission échoue — après une ligne ``mapbox.injoignable`` au
                niveau ``warning``, qui en nomme la cause.
        """
        if (token := self._cached(now)) is not None:
            return token
        if self._issuing is None or self._issuing.done():
            self._issuing = asyncio.create_task(self._issue(now))
            self._issuing.add_done_callback(_read_outcome)
        return await asyncio.shield(self._issuing)

    async def _issue(self, now: datetime) -> MapToken:
        """Émet un jeton et le met en cache, ou journalise la cause de l'échec avant de le lever.

        Un jeton qui ne se servirait pas du cache — son expiration déjà passée, ou à
        ``CACHE_MARGIN`` au plus de ``now`` — est un échec, de raison ``expiration`` : servi, il
        serait réémis à chaque demande.
        """
        try:
            token = _read_token(await self._post(now))
            if not _servable(token, now):
                raise MapboxUnavailable("expiration")
        except MapboxUnavailable as outage:
            log.warning("mapbox.injoignable", raison=outage.reason)
            raise
        self._token = token
        return token

    async def _post(self, now: datetime) -> httpx.Response:
        """Demande à la Tokens API un jeton valable jusqu'à ``now + TOKEN_LIFETIME``.

        Un client ``httpx`` par émission, ouvert puis fermé : une émission par heure environ n'a
        pas de connexion à garder. Le secret part en paramètre de requête, que ``httpx`` encode ;
        la ligne « HTTP Request » qu'il journalise le porte, et le masquage des journaux
        (``core/redaction.py``) l'en retire — il y reconnaît la forme d'un ``sk.``.

        Raises:
            MapboxUnavailable: sur une erreur de transport, un délai dépassé, ou une URL que les
                réglages rendent invalide — ``httpx.InvalidURL``, qui n'est pas une
                ``httpx.HTTPError`` (``httpx/_exceptions.py``).
        """
        body = {"expires": _mapbox_time(now + TOKEN_LIFETIME), "scopes": list(MAP_TOKEN_SCOPES)}
        try:
            async with httpx.AsyncClient(
                transport=self._transport, timeout=TOKENS_API_TIMEOUT_SECONDS
            ) as client:
                return await client.post(
                    self._url, params={"access_token": self._secret}, json=body
                )
        except (httpx.HTTPError, httpx.InvalidURL) as failure:
            raise MapboxUnavailable(type(failure).__name__) from failure
