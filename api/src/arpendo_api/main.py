"""Hôte HTTP de la couche de services : la fabrique d'application FastAPI."""

from collections.abc import AsyncIterator
from contextlib import asynccontextmanager

from fastapi import FastAPI

from arpendo_api.core import health, version
from arpendo_api.core.fixed_window import FixedWindowCounter
from arpendo_api.core.logs import configure_logging
from arpendo_api.core.rate_limit import RateLimitMiddleware
from arpendo_api.core.request_id import RequestIdMiddleware
from arpendo_api.core.resources import open_resources
from arpendo_api.core.sentry import configure_sentry
from arpendo_api.core.settings import Settings, load_settings
from arpendo_api.core.version import ClientBuildMiddleware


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
    """
    settings: Settings = app.state.settings
    async with open_resources(settings) as ressources:
        app.state.engine = ressources.engine
        app.state.sessionmaker = ressources.sessionmaker
        yield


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
    détient rien à fermer, et il doit exister dès la première requête, cycle de vie ou non.

    Les routeurs des domaines métier s'ajoutent ici sous le préfixe ``/v1``. Deux routeurs restent
    à la racine, et pour la même raison — leurs lecteurs ne connaissent pas ``/v1`` : ``/health``
    s'adresse aux sondes (reverse proxy, moniteur d'uptime), et ``/version`` à un client qui doit
    pouvoir apprendre qu'il est trop vieux pour parler à ``/v1``.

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
            configuration invalide.
    """
    app = FastAPI(title="Arpendo", lifespan=_lifespan)
    app.state.settings = settings if settings is not None else load_settings()
    app.state.rate_counter = FixedWindowCounter()
    configure_logging()
    configure_sentry(app.state.settings)
    # Starlette ajoute chaque middleware AUTOUR des précédents : le dernier déclaré est traversé le
    # premier. L'identifiant est donc lié avant tout refus, qu'il porte aussi ; le limiteur compte
    # ensuite chaque requête, et le contrôle de version, le plus intérieur, refuse après lui — une
    # rafale de 426 est comptée comme une autre.
    app.add_middleware(ClientBuildMiddleware)
    app.add_middleware(RateLimitMiddleware)
    app.add_middleware(RequestIdMiddleware)
    app.include_router(health.router)
    app.include_router(version.router)
    return app
