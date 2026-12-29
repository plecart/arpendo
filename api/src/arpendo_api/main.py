"""Hôte HTTP de la couche de services : la fabrique d'application FastAPI."""

from collections.abc import AsyncIterator
from contextlib import asynccontextmanager
from datetime import UTC, datetime

from fastapi import FastAPI
from fastapi.exceptions import RequestValidationError

from arpendo_api.core import health, map_token, version
from arpendo_api.core.body_limit import BodyLimitMiddleware
from arpendo_api.core.errors import invalid_request
from arpendo_api.core.exit_signals import on_exit_signal
from arpendo_api.core.fixed_window import FixedWindowCounter
from arpendo_api.core.logs import configure_logging
from arpendo_api.core.mapbox import MapTokenCache
from arpendo_api.core.rate_limit import RateLimited, RateLimitMiddleware, rate_limited
from arpendo_api.core.request_id import RequestIdMiddleware
from arpendo_api.core.resources import open_resources
from arpendo_api.core.sentry import configure_sentry
from arpendo_api.core.settings import Settings, load_settings
from arpendo_api.core.version import ClientBuildMiddleware
from arpendo_api.domains.compte import routes as compte_routes
from arpendo_api.domains.compte.google import google_keys
from arpendo_api.domains.compte.nonces import NonceStore
from arpendo_api.domains.compte.pseudo import load_profanities
from arpendo_api.domains.compte.tokens import check_access_token_key
from arpendo_api.domains.flux import routes as flux_routes
from arpendo_api.domains.flux.diffusion import Broadcaster
from arpendo_api.domains.partie import routes as partie_routes
from arpendo_api.domains.territoire import routes as territoire_routes


@asynccontextmanager
async def _lifespan(app: FastAPI) -> AsyncIterator[None]:
    """Ouvre les ressources partagées au démarrage et les libère à l'arrêt.

    Elles vivent dans ``app.state`` parce que c'est le seul endroit dont la durée de vie est
    exactement celle de l'application : un singleton de module survivrait aux tests et fuirait
    d'une application à l'autre. Un test qui construit son application obtient donc les ressources
    de *celle-ci*, jamais un état global laissé par un test précédent. C'est là que les sondes de
    ``core.health`` et la session par requête vont les chercher.

    Leur ouverture, elle, n'appartient pas à l'hôte HTTP : ``core.resources`` la porte pour les
    deux points d'entrée du paquet. Ce cycle de vie ne fait que la consommer et ranger le résultat
    — ajouter une ressource se fait là-bas, plus ici.

    La diffusion des flux (``domains/flux/diffusion.py``) vit elle aussi le temps de l'application :
    elle écoute la base, et finit les flux dès le signal d'arrêt.
    """
    settings: Settings = app.state.settings
    async with open_resources(settings) as ressources:
        app.state.engine = ressources.engine
        app.state.sessionmaker = ressources.sessionmaker
        app.state.broadcaster = broadcaster = Broadcaster(ressources)
        async with broadcaster.listening():
            with on_exit_signal(broadcaster.stop):
                yield


def _utc_now() -> datetime:
    return datetime.now(UTC)


def create_app(settings: Settings | None = None) -> FastAPI:
    """Assemble l'application HTTP.

    Fabrique plutôt qu'instance de module : chaque appel construit une application neuve, avec
    ses propres connexions, ce qui donne aux tests un état vierge.
    Point d'entrée ASGI : ``uvicorn arpendo_api.main:create_app --factory``.

    C'est aussi le seul endroit où les journaux de l'hôte HTTP peuvent être configurés : uvicorn
    pose les siens **avant** d'appeler cette fabrique, et ``configure_logging`` les reprend. Elle
    est idempotente, donc la construire plusieurs fois — ce que font les tests — n'installe qu'un
    handler.

    Le compteur du limiteur naît ici, avec l'application, et non avec ses ressources : il ne
    détient rien à fermer, et il doit exister dès la première requête, cycle de vie ou non. Ce qui
    sert la connexion naît de même : le magasin de nonces, la source des clés de Google — qui ne
    lit rien avant la première vérification — et l'horloge, UTC, que lisent l'ouverture d'une
    session et l'émission de ses jetons ; et la liste du filtre de grossièretés du pseudo, lue
    une fois. Le cache du jeton Mapbox temporaire aussi (``app.state.map_tokens``,
    ``core/mapbox.py``) : vide, il n'émet rien avant la première demande, et vit avec
    l'application. Les tests remplacent l'une ou l'autre dans ``app.state``. La diffusion des flux,
    elle, a besoin de la base : elle naît avec le cycle de vie (``app.state.broadcaster``).

    Deux gestionnaires d'exception rendent la forme d'erreur de l'api (``core/errors.py``) :
    ``RateLimited``, le 429 derrière le limiteur, et ``RequestValidationError``, le 422 natif
    de FastAPI — ``requete_invalide``.

    La clé des jetons d'accès est contrôlée ici, par un jeton de contrôle signé avant tout le
    reste : une clé de moins de 256 bits arrête l'api sans que sa valeur s'imprime.

    Les routeurs des domaines métier s'ajoutent ici sous le préfixe ``/v1``, comme celui du jeton
    Mapbox temporaire (``core/map_token.py``), authentifié bien qu'en ``core``. Deux routeurs
    restent à la racine, et pour la même raison — leurs lecteurs ne connaissent pas ``/v1`` :
    ``/health`` s'adresse aux sondes (reverse proxy, moniteur d'uptime), et ``/version`` à un
    client qui doit pouvoir apprendre qu'il est trop vieux pour parler à ``/v1``.

    Args:
        settings: les réglages à utiliser. Omis, ils sont lus dans l'environnement par
            ``load_settings`` — c'est le cas en production, où l'application est construite par
            uvicorn sans argument, et où une configuration fausse doit échouer sans jamais écrire
            la valeur fautive. Un test en fournit un explicite pour décrire l'environnement qu'il
            veut éprouver.

    Returns:
        L'application, dont les connexions s'ouvriront à l'entrée dans son cycle de vie.

    Raises:
        ConfigurationError: si les réglages sont omis et que l'environnement en décrit une
            configuration invalide, ou si la clé des jetons d'accès ne signe pas en HS256.
    """
    app = FastAPI(
        title="Arpendo",
        lifespan=_lifespan,
        exception_handlers={RateLimited: rate_limited, RequestValidationError: invalid_request},
    )
    app.state.settings = settings if settings is not None else load_settings()
    check_access_token_key(app.state.settings.auth_access_token_key.get_secret_value())
    app.state.rate_counter = FixedWindowCounter()
    app.state.nonces = NonceStore()
    app.state.google_keys = google_keys()
    app.state.profanities = load_profanities()
    app.state.clock = _utc_now
    app.state.map_tokens = MapTokenCache(
        app.state.settings.mapbox_username,
        app.state.settings.mapbox_tokens_secret.get_secret_value(),
    )
    configure_logging()
    configure_sentry(app.state.settings)
    # Starlette ajoute chaque middleware AUTOUR des précédents : le dernier déclaré est traversé le
    # premier. L'identifiant est donc lié avant tout refus, qu'il porte aussi ; le limiteur compte
    # ensuite chaque requête, et le contrôle de version refuse après lui — une rafale de 426 est
    # comptée comme une autre. La borne des corps, la plus intérieure, ne lit un corps qu'une fois
    # les trois autres passés.
    app.add_middleware(BodyLimitMiddleware)
    app.add_middleware(ClientBuildMiddleware)
    app.add_middleware(RateLimitMiddleware)
    app.add_middleware(RequestIdMiddleware)
    app.include_router(health.router)
    app.include_router(version.router)
    app.include_router(compte_routes.router, prefix="/v1")
    app.include_router(partie_routes.router, prefix="/v1")
    app.include_router(territoire_routes.router, prefix="/v1")
    app.include_router(flux_routes.router, prefix="/v1")
    app.include_router(map_token.router, prefix="/v1")
    return app
