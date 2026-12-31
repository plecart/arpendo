import asyncio
import json
import logging
import re
import secrets
import subprocess
import threading
import time
import uuid
from collections.abc import (
    AsyncIterator,
    Awaitable,
    Callable,
    Coroutine,
    Iterable,
    Iterator,
    Mapping,
)
from contextlib import AbstractContextManager, contextmanager, nullcontext
from dataclasses import dataclass
from datetime import UTC, datetime, timedelta
from pathlib import Path
from typing import Any, NamedTuple

import jwt
import pytest
import sentry_sdk
import structlog
import yaml
from alembic import command
from alembic.config import Config
from cryptography.hazmat.primitives.asymmetric import rsa
from fastapi import FastAPI
from fastapi.dependencies.models import Dependant
from fastapi.routing import iter_route_contexts
from flux import Carte, Flux, ouvrir_flux, servir
from httpx import ASGITransport, AsyncClient, Limits, Response
from magasins import magasins_de_la_suite
from sentry_sdk.transport import Transport
from sqlalchemy import Table, delete, event, insert, select, text, update
from sqlalchemy.dialects import postgresql
from sqlalchemy.exc import DBAPIError, IntegrityError
from sqlalchemy.ext.asyncio import AsyncSession, async_sessionmaker
from sqlalchemy.orm import DeclarativeBase
from sqlalchemy.schema import CreateIndex, CreateSequence, CreateTable

from arpendo_api.core import resources
from arpendo_api.core.journal import GameEvent, record_event
from arpendo_api.core.logs import UVICORN_LOGGERS, JsonHandler, configure_logging
from arpendo_api.core.sentry import configure_sentry
from arpendo_api.core.settings import Settings
from arpendo_api.domains.compte.google import GoogleKeys
from arpendo_api.domains.compte.models import Account, AuthIdentity, AuthSession
from arpendo_api.domains.compte.pseudo import choose_pseudo
from arpendo_api.domains.compte.sessions import OpenedSession, open_session
from arpendo_api.domains.compte.tokens import issue_access_token, new_refresh_token
from arpendo_api.domains.partie.invitation import new_code
from arpendo_api.domains.partie.models import (
    Game,
    GameResult,
    GameStatistics,
    PlayerGame,
    PlayerStatistics,
)
from arpendo_api.domains.partie.participation import (
    ActiveGame,
    active_game,
    create_game,
    join_game,
    leave_game,
)
from arpendo_api.domains.territoire.models import CaptureEvent, PositionBatch, StealLock, Tile
from arpendo_api.main import create_app

Lignes = Callable[[], list[dict[str, object]]]
"""Un lecteur des lignes de journal émises depuis le dernier appel, décodées."""


def ddl(element: CreateTable | CreateIndex | CreateSequence) -> str:
    """Le SQL qu'un élément de schéma produirait sur PostgreSQL — sans base ni connexion.

    Les conventions de `db.base` s'observent dans le DDL compilé : c'est là, et nulle part dans
    l'objet Python, qu'un `Mapped[int]` devient un `BIGINT`.
    """
    dialecte = postgresql.dialect()  # type: ignore[no-untyped-call]  # SQLAlchemy ne l'annote pas
    return str(element.compile(dialect=dialecte))


def table_de(modele: type[DeclarativeBase]) -> Table:
    """La `Table` d'un modèle déclaratif, avec le type qu'elle a vraiment.

    SQLAlchemy annote `__table__` en `FromClause` — assez large pour une vue ou une jointure —
    alors qu'un modèle à `__tablename__` porte toujours une `Table` : c'est elle que `CreateTable`
    exige, et elle seule connaît ses index.
    """
    table = modele.__table__
    assert isinstance(table, Table)
    return table


RACINE = Path(__file__).resolve().parent.parent.parent
"""La racine du dépôt : les fichiers de configuration gardés par la suite y vivent."""

COMPOSE = RACINE / "infra" / "docker-compose.yml"
"""Le compose **local**, en chemin absolu — la suite peut être lancée d'ailleurs que d'`api/`.

Les invariants qui ne lisent que lui portent sur la pile qui tourne **sur le poste, pendant la
suite** : la parité de ses images avec les `services:` de la CI, et l'épingle `postgres` que suit
Dependabot. Le compose de production décrit une pile que personne ne lève ici.
"""

COMPOSE_PROD = RACINE / "infra" / "compose.prod.yml"
"""Le compose de **production** — lu par les gardes qui valent pour les deux piles.

La partition de la configuration entre points d'entrée, l'ordre borne uvicorn / délai Docker et
l'épinglage des images tirées y sont les mêmes règles qu'en local ; ce qui lui est propre —
un seul port publié, la table de durcissement du cadrage §13.10 — est gardé à part.
"""

COMPOSES = [COMPOSE, COMPOSE_PROD]
"""Les deux piles, pour les paramétrages ; `ids=nom_du_fichier` les nomme dans les rapports."""

CADDYFILE = RACINE / "infra" / "Caddyfile"
"""La configuration de Caddy en production — pas du YAML, lue telle quelle par ses gardes."""

DOCKERFILE = RACINE / "api" / "Dockerfile"
"""L'image du paquet, telle qu'elle se construit — lue par les gardes des images épinglées et du
processus unique."""

DOCKERFILE_POSTGRES = RACINE / "infra" / "postgres" / "Dockerfile"
"""L'image `postgres` de production : l'officielle, plus WAL-G — lue par les gardes de sa base."""

CI = RACINE / ".github" / "workflows" / "ci.yml"
"""Le workflow de CI — lu pour ses `services:`, les seules images du dépôt qu'aucun bot ne suit."""

PYTHON_VERSION = RACINE / "api" / ".python-version"
"""Le fichier qui choisit la version de Python — source unique, que `uv` lit en local et en CI.

Un chemin, jamais son contenu : lu par le test qui le compare, pour qu'un fichier absent rende un
rouge nommé et non une panne de session à l'import de ce module.
"""

ENV_EXAMPLE = RACINE / ".env.example"
"""Le modèle de `.env` — la seule déclaration des valeurs que le poste et le compose se partagent.

Lu par les gardes qui portent sur un invariant **réparti** entre lui et un compose — la borne
d'uvicorn sous le délai de Docker dans les deux piles, une valeur de poste pour chaque `:?` de la
production : une valeur proposée ici et relayée là-bas n'est cohérente nulle part ailleurs, et un
commentaire de chaque côté ne la tient pas.
"""


def table_de_contrat(nom: str) -> dict[str, Any]:
    """Une table de `contrats/` (`contrats/LISEZMOI.md`), telle que `json` la rend.

    Appelée à la **collecte** par le module qui la lit : une table absente fait échouer sa
    collecte, donc la suite, au lieu de la laisser verte sans un cas.
    """
    table: dict[str, Any] = json.loads((RACINE / "contrats" / nom).read_text(encoding="utf-8"))
    return table


def document_yaml(chemin: Path) -> dict[str, Any]:
    """Un fichier YAML du dépôt tel que `yaml.safe_load` le rend — un objet, pas une liste.

    Les ancres sont **développées** au chargement : dans le compose, les blocs `environment`
    factorisés dans `x-env` sont rendus fusionnés, tels que chaque conteneur les reçoit.

    Appelée à la **collecte** par les paramétrisations de `test_compose.py` et `test_images.py` :
    une assertion qui échouerait ici avorterait le module entier, d'où la seule garde
    structurelle, celle sans laquelle rien d'autre ne peut être lu.

    Args:
        chemin: le fichier à lire, l'une des constantes ci-dessus.
    """
    document = yaml.safe_load(chemin.read_text(encoding="utf-8"))
    assert isinstance(document, dict), f"{chemin.name} ne rend pas un objet YAML"
    return document


COMMENTAIRE = re.compile(r"^[ \t]*#.*\r?\n", re.M)
"""Une ligne de commentaire — retirée d'abord : un `\\` qui la termine ne continue rien."""

CONTINUATION = re.compile(r"\\\r?\n\s*")
"""Un `\\` en fin de ligne d'instruction : Docker lit la suite comme la même instruction."""


INSTRUCTION_FROM = re.compile(
    r"^FROM\s+(?:--platform=\S+\s+)?(?P<image>\S+)(?:\s+AS\s+(?P<etape>\S+))?", re.I | re.M
)
"""Une ligne `FROM`, telle que Docker et Dependabot la lisent : `--platform` toléré, casse libre."""


def dockerfiles() -> list[Path]:
    """Chaque Dockerfile que git suit, en chemin absolu et trié — la population des gardes d'images.

    Lus dans l'index plutôt que sur le disque : `api/.venv` seul compte des milliers de fichiers
    à traverser (3 799 le 13 décembre 2026), et un Dockerfile que git ne suit pas ne se construit
    nulle part. `-z` : aucun chemin n'est cité, quel que soit `core.quotePath`.
    """
    suivis = subprocess.run(
        ["git", "ls-files", "-z", "--", "*Dockerfile"],
        cwd=RACINE,
        capture_output=True,
        check=True,
        text=True,
    ).stdout
    return sorted(RACINE / chemin for chemin in suivis.split("\0") if chemin)


def instructions_du_dockerfile(dockerfile: Path = DOCKERFILE) -> str:
    """Un Dockerfile sans ses commentaires, continuations jointes : une instruction par ligne.

    Dans cet ordre — mesuré : Docker exécute normalement l'instruction qui suit un commentaire
    terminé par `\\`. Joindre avant de retirer aurait avalé cette instruction.
    """
    return CONTINUATION.sub(" ", COMMENTAIRE.sub("", dockerfile.read_text(encoding="utf-8")))


def etapes_du_dockerfile(dockerfile: Path = DOCKERFILE) -> list[tuple[str, str | None]]:
    """Chaque `FROM` d'un Dockerfile : la référence d'image, et le nom d'étape s'il y en a un."""
    return [
        (m["image"], m["etape"])
        for m in INSTRUCTION_FROM.finditer(instructions_du_dockerfile(dockerfile))
    ]


def sans_empreinte(image: str) -> str:
    """`image:tag`, l'empreinte ôtée — ce qu'un humain compare, ce que le bot fait glisser."""
    return image.split("@", 1)[0]


def nom_et_tag(image: str) -> tuple[str, str]:
    """(`python`, `3.13-slim`) pour `python:3.13-slim@sha256:…` — et pour ses autres écritures.

    Le nom est le dernier segment (`docker.io/library/python` compris) ; le tag est ce qui suit le
    dernier `:`, sauf si c'est le port d'un registre (`localhost:5000/python`) — alors il n'y a
    pas de tag, et la chaîne vide le dit, plutôt qu'une exception nue.
    """
    reference = sans_empreinte(image)
    nom, deux_points, tag = reference.rpartition(":")
    if not deux_points or "/" in tag:
        nom, tag = reference, ""
    return nom.rsplit("/", 1)[-1], tag


def tags_de(nom: str, images: Iterable[str]) -> list[str]:
    """Les tags, dans l'ordre, des références d'`images` qui nomment `nom` (`nom_et_tag`)."""
    return [tag for lu, tag in map(nom_et_tag, images) if lu == nom]


def nom_du_fichier(chemin: Path) -> str:
    """L'identifiant pytest d'un chemin paramétré — `docker-compose.yml` plutôt qu'un `compose0`."""
    return chemin.name


def secondes(duree: str) -> int:
    """Une durée Compose ou Caddy exprimée en secondes — ``30s`` → 30.

    Volontairement étroite : les fichiers gardés n'écrivent que des secondes. Toute autre unité
    fait échouer le garde bruyamment, plutôt que d'être lue de travers — une durée mal comprise
    rendrait vert un ordre qui ne tient plus.
    """
    lu = re.fullmatch(r"(\d+)s", duree)
    assert lu, f"durée {duree!r} : ce garde ne lit que des secondes, pas d'autre unité"
    return int(lu[1])


def services_du_paquet(compose: Path) -> dict[str, dict[str, Any]]:
    """Les services d'un compose qui exécutent le paquet, par nom — **la** règle d'identité.

    Ce sont ceux qui **partagent la référence d'image de `api`** (cadrage §13.0 : un paquet, deux
    entrées, une image) — `arpendo-api:dev` construite en local, `${ARPENDO_IMAGE:?…}` tirée en
    production : la référence **brute**, telle qu'écrite, et non un littéral que la suite
    connaîtrait. Un troisième point d'entrée bâti sur la même image sera couvert le jour où il
    naîtra ; une liste de noms, elle, aurait vieilli en silence. Rattachée à `api`, le point
    d'entrée sans lequel il n'y a pas de paquet, et non à « toute image partagée » : `postgres` et
    `pg-backup` partagent aussi la leur, et n'exécutent pas le paquet.

    Une seule définition pour les gardes qui en dépendent — partition de la configuration,
    mesures héritées d'`api/Dockerfile`, processus unique, base jointe par le paquet : des
    définitions divergentes laisseraient un service tiers, référencé par une interpolation à lui,
    être crédité du `USER` du paquet (mesuré à la relecture du lot 2 de #45).

    Lus après développement des ancres (voir `document_yaml`) : les gardes disent ce que chaque
    conteneur reçoit vraiment, quelle que soit la façon dont le compose l'écrit. Un compose sans
    `api` rend un dictionnaire vide, que les témoins font rougir — jamais une exception à la
    collecte.
    """
    services: dict[str, dict[str, Any]] = document_yaml(compose)["services"]
    image = services.get("api", {}).get("image")
    return {nom: bloc for nom, bloc in services.items() if image and bloc.get("image") == image}


def variables_des_reglages() -> set[str]:
    """Toutes les variables d'environnement que `Settings` lit — requises ou non.

    **Dérivées des champs du modèle, jamais recopiées.** C'est la seule représentation de cet
    ensemble dans la suite : ajouter un champ étend d'un coup la partition des services du compose,
    sans que personne ait à tenir une seconde liste à jour. Une liste écrite à la main
    sous-couvrirait en silence, ce qui est le pire des deux mondes : verte et fausse.

    `pydantic_settings` fait correspondre le nom de champ à la variable en majuscules, sans
    préfixe — `env_prefix` vide et `case_sensitive` faux dans la configuration du modèle.

    Returns:
        Les noms de variables, en majuscules.
    """
    return {nom.upper() for nom in Settings.model_fields}


def variables_requises() -> set[str]:
    """Celles de `variables_des_reglages` sans lesquelles `Settings` refuse de se construire.

    Même dérivation et même convention de nommage ; seul le filtre change.

    Returns:
        Les noms de variables, en majuscules. Un champ pourvu d'un défaut en est exclu : son
        absence n'empêche rien.
    """
    return {nom.upper() for nom, champ in Settings.model_fields.items() if champ.is_required()}


def reglages_surcharges(surcharges: Mapping[str, object]) -> Settings:
    """Les réglages de l'environnement, amendés — et **revalidés**.

    `model_copy(update=…)` poserait les valeurs telles quelles, sans repasser par les validateurs :
    un test pourrait alors décrire une configuration que `Settings` refuse en production, et
    prouver quelque chose d'une application qui ne démarrerait jamais. On reconstruit donc plutôt
    qu'on ne modifie.

    Args:
        surcharges: les champs à remplacer, par nom d'attribut. Vide, on rend l'environnement tel
            qu'il est.

    Returns:
        Des réglages valides, secrets compris — `model_dump()` rend les `SecretStr` intacts, et
        la revalidation les réaccepte sans les aplatir en `'**********'`.

    Raises:
        pydantic.ValidationError: si la surcharge décrit un environnement invalide.
    """
    return Settings.model_validate({**Settings().model_dump(), **surcharges})


@pytest.fixture
def settings(request: pytest.FixtureRequest) -> Settings:
    """Les réglages de l'environnement de test — donc de vrais services.

    En local, ce sont ceux du `.env` que le justfile charge, et les services que `just up`
    démarre ; en CI, ceux du job et les conteneurs `services:` du workflow. Aucun double : une
    connexion simulée ne prouverait rien de ce que cette configuration existe pour garantir.

    Un test qui a besoin d'un environnement dégradé le décrit par une paramétrisation indirecte,
    et hérite alors de toute la chaîne (`app`, `client`) sans la reconstruire ::

        @pytest.mark.parametrize("settings", [{"rate_limit_ip_requests": 1}], indirect=True)
    """
    return reglages_surcharges(getattr(request, "param", {}))


@pytest.fixture
async def app(settings: Settings) -> AsyncIterator[FastAPI]:
    """Une application dont le cycle de vie a réellement tourné.

    `ASGITransport` ne déclenche pas le `lifespan` : sans ce contexte, ni le moteur ni la fabrique
    de sessions n'existeraient, et les tests parleraient à une application à moitié démarrée.
    """
    application = create_app(settings)
    async with application.router.lifespan_context(application):
        yield application


def client_de(app: FastAPI) -> AsyncClient:
    """Un client HTTP branché directement sur l'application, sans réseau ni serveur."""
    return AsyncClient(transport=ASGITransport(app=app), base_url="http://test")


@pytest.fixture
async def client(app: FastAPI) -> AsyncIterator[AsyncClient]:
    async with client_de(app) as client:
        yield client


def routes_v1(app: FastAPI) -> dict[tuple[str, str], Dependant]:
    """Chaque route `/v1` servie, par méthode et chemin, avec l'arbre de ses dépendances.

    `iter_route_contexts` est la marche que FastAPI fait lui-même pour son schéma OpenAPI
    (`fastapi/openapi/utils.py`, `get_fields_from_routes`) : depuis 0.166, `app.routes` porte le
    routeur inclus, pas ses routes.
    """
    return {
        (methode, route.path): route.dependant
        for route in iter_route_contexts(app.routes)
        if route.path and route.path.startswith("/v1/")
        for methode in route.methods or ()
    }


@pytest.fixture
def lignes(capsys: pytest.CaptureFixture[str]) -> Iterator[Lignes]:
    """Rend un lecteur des lignes de journal émises, et remet les journaux en l'état après le test.

    **C'est au test d'appeler `configure_logging()`, jamais à cette fixture.** Mesuré : pytest
    substitue un `CaptureIO` **neuf** entre la phase de préparation et la phase d'appel — deux
    identités différentes pour `sys.stdout`. Un `StreamHandler` construit en préparation reste
    branché sur le tampon de la préparation, mort au moment où le test écrit, et la sortie
    paraît vide sans que rien ne l'explique.

    Elle **désinstalle** aussi le handler qu'un test précédent aurait laissé : `create_app` appelle
    `configure_logging`, donc le premier test qui construit une application en pose un pour toute
    la session — et l'idempotence ferait alors de tous les appels d'ici des `return` immédiats,
    branchés sur un tampon mort. C'est une propriété réelle de la conception, pas un artefact :
    le handler vit dans l'arbre de logging du processus, que la suite partage.

    La restauration couvre la racine, les loggers d'uvicorn **et** le contexte lié : sans elle, un
    logger désarmé ou un `request_id` oublié par un test le resterait pour toute la suite.
    """
    racine = logging.getLogger()
    handlers, niveau = list(racine.handlers), racine.level
    repris = {nom: logging.getLogger(nom) for nom in UVICORN_LOGGERS}
    etat = {nom: (list(logger.handlers), logger.propagate) for nom, logger in repris.items()}
    racine.handlers[:] = [handler for handler in handlers if not isinstance(handler, JsonHandler)]

    yield lambda: [json.loads(ligne) for ligne in capsys.readouterr().out.splitlines() if ligne]

    racine.handlers[:] = handlers
    racine.setLevel(niveau)
    for nom, logger in repris.items():
        logger.handlers[:], logger.propagate = etat[nom]
    structlog.contextvars.clear_contextvars()
    structlog.reset_defaults()


def notre_handler_seul() -> JsonHandler:
    """Pose le rendu JSON et retire le handler de capture de pytest, qui **lève** sur un gabarit
    fautif (`LogCaptureHandler.handleError`), avant que le nôtre ne soit appelé."""
    configure_logging()
    racine = logging.getLogger()
    (notre,) = [handler for handler in racine.handlers if isinstance(handler, JsonHandler)]
    racine.handlers[:] = [notre]
    return notre


@pytest.fixture(scope="session", autouse=True)
def magasins() -> Iterator[None]:
    """Déroute toute la session vers des magasins que cette suite est seule à posséder.

    **Première fixture de la session, et `autouse` pour qu'aucun test n'ait à la demander** :
    l'environnement doit être posé avant la première lecture de la configuration, par qui que ce
    soit — les fixtures d'ici, l'``env.py`` d'Alembic et le test des migrations. Elle ne repose pas
    sur l'ordre de déclaration, qui n'est pas un contrat de pytest : `schema` la **demande**
    explicitement.

    Elle ne touche à rien dans ``api/src/`` — le paquet lit déjà toute sa configuration par
    ``Settings``, et ``Settings`` lit l'environnement (cadrage §13.9 règle 5). C'est ce qui permet
    à l'isolation de tenir en un seul point.

    ``MonkeyPatch.context()`` plutôt que ``os.environ`` à la main : la fixture homonyme est
    cantonnée au test, et cette forme est celle que pytest documente pour obtenir la même
    restauration à portée de session — sans le ``try``/``finally`` qu'on finit toujours par oublier.
    """
    with magasins_de_la_suite() as urls, pytest.MonkeyPatch.context() as patch:
        for nom, valeur in urls.items():
            patch.setenv(nom, valeur)
        yield


@pytest.fixture(scope="session")
def alembic_config() -> Config:
    """La configuration d'Alembic — `[tool.alembic]` du `pyproject.toml`, sans `alembic.ini`.

    Chemin absolu, ancré sur `RACINE` : la suite peut être lancée d'ailleurs que depuis `api/`.
    """
    return Config(toml_file=str(RACINE / "api" / "pyproject.toml"))


@pytest.fixture(scope="session", autouse=True)
def schema(alembic_config: Config, magasins: None) -> None:
    """Monte le schéma à `head` avant la suite : après `just up`, `just test` se suffit.

    Synchrone, et c'est nécessaire : `env.py` appelle `asyncio.run()`, qui refuse de démarrer
    dans une boucle déjà en cours — celle qu'un test asynchrone aurait ouverte.

    Elle demande `magasins` alors qu'elle n'en lit rien : c'est ce qui **ordonne** les deux. Une
    ceinture, et non un correctif — mesuré : dépendance retirée *et* `magasins` déclarée après
    cette fixture, le schéma se monte quand même sur la base de la suite. C'est l'ordre des
    fixtures `autouse` de même portée qui n'est pas un contrat de pytest ; s'en remettre à ce qu'on
    observe aujourd'hui, c'est faire dépendre l'isolation d'un détail d'implémentation. Aucun test
    ne tient cette dépendance : la retirer laisse la suite verte.
    """
    command.upgrade(alembic_config, "head")


@pytest.fixture
async def transaction(app: FastAPI) -> AsyncIterator[AsyncSession]:
    """Une session jamais commise : en se fermant, elle annule tout ce que le test a écrit.

    La base est partagée par toute la suite : rien de ce qu'un test écrit n'y reste, ni n'est vu
    d'un autre test pendant qu'il tourne.
    """
    async with fabrique_de(app)() as session:
        yield session


def attendu(
    refus: str | None, erreur: type[DBAPIError] = IntegrityError
) -> AbstractContextManager[object]:
    """Le refus de la base, reconnu à ce qu'il nomme — ou rien, pour une écriture acceptée.

    Une contrainte se nomme dans son refus, le déclencheur par son message : un refus venu d'une
    autre règle que celle du cas laisse le test rouge.
    """
    return nullcontext() if refus is None else pytest.raises(erreur, match=refus)


async def inserer_partie(transaction: AsyncSession, **valeurs: object) -> uuid.UUID:
    """Insère une partie d'une heure, sans joueur — sauf à passer d'autres colonnes."""
    maintenant = datetime.now(UTC)
    ligne = {
        "code": new_code(),
        "created_at": maintenant,
        "ends_at": maintenant + timedelta(hours=1),
        "steal_cooldown_seconds": 180,
        **valeurs,
    }
    resultat = await transaction.execute(insert(Game).values(**ligne).returning(Game.id))
    return resultat.scalar_one()


@pytest.fixture
async def parties_nettoyees(app: FastAPI) -> AsyncIterator[None]:
    """Retire après le test toute partie qu'il a commise, tout ce qui la référence d'abord : la base
    est partagée par toute la suite.

    Le déclencheur du journal des captures s'éteint et se rallume dans la même transaction, qui
    tient la table : aucun test ne peut la voir sans lui.
    """
    yield
    declencheur = "ALTER TABLE capture_event {} TRIGGER capture_event_ajout_seul"
    async with fabrique_de(app)() as session:
        await session.execute(text(declencheur.format("DISABLE")))
        for modele in (
            PositionBatch,
            StealLock,
            Tile,
            CaptureEvent,
            GameEvent,
            GameResult,
            GameStatistics,
            PlayerStatistics,
            PlayerGame,
            Game,
        ):
            await session.execute(delete(modele))
        await session.execute(text(declencheur.format("ENABLE")))
        await session.commit()


@pytest.fixture
async def partie(app: FastAPI, parties_nettoyees: None) -> uuid.UUID:
    """Une partie propre au test, sans joueur ni événement."""
    async with fabrique_de(app)() as session:
        identifiant = await inserer_partie(session)
        await session.commit()
    return identifiant


class Horloge:
    """Une horloge monotone qu'on avance à la main : le temps ne passe que lorsque le test le dit.

    C'est ce qui rend une fenêtre — du limiteur, d'un nonce — observable sans l'attendre, et sans
    dépendre de la vitesse de la machine, qu'un `sleep` réel aurait laissé décider du verdict.
    """

    def __init__(self) -> None:
        self.instant = 0.0

    def __call__(self) -> float:
        return self.instant


class HorlogeUtc:
    """L'horloge de l'application (`app.state.clock`), qu'on avance à la main.

    Elle part de l'instant présent : un jeton d'accès émis à cet instant se vérifie sur l'horloge
    murale, celle de PyJWT. L'avancer déplace l'inactivité d'une session, jamais un jeton d'accès.
    """

    def __init__(self) -> None:
        self.instant = datetime.now(UTC).replace(microsecond=0)

    def __call__(self) -> datetime:
        return self.instant


@pytest.fixture
def horloge_utc(app: FastAPI) -> HorlogeUtc:
    """Substitue à l'horloge de l'application une horloge qu'on avance à la main."""
    horloge = HorlogeUtc()
    app.state.clock = horloge
    return horloge


def sub_neuf() -> str:
    """Un `sub` Google qu'aucun autre test ne porte : 70 bits d'aléa, écrits en chiffres."""
    return str(secrets.randbits(70))


Ouvrir = Callable[..., Awaitable[OpenedSession]]
"""Ouvre une session — pour un compte neuf, ou pour le `sub` donné."""


@pytest.fixture
async def ouvrir(app: FastAPI) -> AsyncIterator[Ouvrir]:
    """Ouvre des sessions par le service de la connexion, sans Google, à l'instant de l'horloge de
    l'application ; leurs comptes sont supprimés après le test, sessions comprises, en cascade."""
    comptes: set[uuid.UUID] = set()

    async def ouvrir_une(sub: str | None = None) -> OpenedSession:
        async with fabrique_de(app)() as session:
            ouverte = await open_session(session, sub or sub_neuf(), app.state.clock())
            await session.commit()
        comptes.add(ouverte.account_id)
        return ouverte

    yield ouvrir_une
    async with fabrique_de(app)() as session:
        await session.execute(delete(Account).where(Account.id.in_(comptes)))
        await session.commit()


async def ouvrir_remplacee(ouvrir: Ouvrir) -> OpenedSession:
    """Une session remplacée : le même joueur se reconnecte (ADR `backend-09`, décision 2)."""
    sub = sub_neuf()
    premiere = await ouvrir(sub)
    await ouvrir(sub)
    return premiere


async def lire_session(app: FastAPI, ouverte: OpenedSession) -> AuthSession | None:
    """La session telle qu'elle est en base — ``None`` si elle n'y est plus."""
    async with fabrique_de(app)() as session:
        return await session.get(AuthSession, ouverte.session_id)


async def relire_session(app: FastAPI, ouverte: OpenedSession) -> AuthSession:
    """La session telle qu'elle est en base, où elle doit encore être."""
    lue = await lire_session(app, ouverte)
    assert lue is not None, "la session n'est plus en base"
    return lue


async def modifier_session(app: FastAPI, ouverte: OpenedSession, **valeurs: object) -> None:
    """Écrit ces colonnes sur la session, et commet."""
    async with fabrique_de(app)() as session:
        await session.execute(
            update(AuthSession).where(AuthSession.id == ouverte.session_id).values(**valeurs)
        )
        await session.commit()


async def poser_statut(app: FastAPI, ouverte: OpenedSession, statut: str) -> None:
    """Pose le statut du compte de cette session — `banned`, ou `active` pour le lever."""
    async with fabrique_de(app)() as session:
        await session.execute(
            update(Account).where(Account.id == ouverte.account_id).values(status=statut)
        )
        await session.commit()


def jeton_d_acces(settings: Settings, ouverte: OpenedSession) -> str:
    """Un jeton d'accès valide de cette session, émis maintenant."""
    ttl = settings.auth_access_token_ttl_seconds
    cle = settings.auth_access_token_key.get_secret_value()
    return issue_access_token(cle, ouverte.account_id, ouverte.session_id, datetime.now(UTC), ttl)


def autorisation(settings: Settings, ouverte: OpenedSession) -> dict[str, str]:
    """L'en-tête `Authorization` d'une route à jeton d'accès, pour cette session."""
    return {"Authorization": f"Bearer {jeton_d_acces(settings, ouverte)}"}


def pseudo_neuf() -> str:
    """Un pseudo qu'aucun autre test ne prend : une empreinte réservée ne se libère jamais, même
    quand la suite supprime le compte qui la porte. Treize caractères, `p` puis de l'hexadécimal,
    sans séparateur : seule une entrée longue du filtre faite de chiffres et de `a` à `f` pourrait
    s'y loger — la liste réelle n'en a pas."""
    return f"p{secrets.token_hex(6)}"


async def choisir(
    client: AsyncClient, settings: Settings, ouverte: OpenedSession, pseudo: str
) -> Response:
    """Choisit ce pseudo pour le compte de cette session, par `PUT /v1/compte/pseudo`."""
    return await client.put(
        "/v1/compte/pseudo", json={"pseudo": pseudo}, headers=autorisation(settings, ouverte)
    )


def refus(code: str) -> dict[str, dict[str, str]]:
    """Le corps d'un refus de l'api (ADR `backend-09`, décision 4)."""
    return {"detail": {"code": code}}


Inscrire = Callable[..., Awaitable[OpenedSession]]
"""Inscrit un joueur : son compte — neuf, ou celui du `sub` donné —, son pseudo et sa session."""


@pytest.fixture
def inscrire(app: FastAPI, ouvrir: Ouvrir, parties_nettoyees: None) -> Inscrire:
    """Inscrit des joueurs, prêts à jouer ; leurs parties, puis leurs comptes, sont retirés après
    le test."""

    async def inscrire_un(sub: str | None = None) -> OpenedSession:
        ouverte, pseudo = await ouvrir(sub), pseudo_neuf()
        async with fabrique_de(app)() as session:
            await choose_pseudo(session, ouverte.account_id, pseudo, ())
            await session.commit()
        return ouverte._replace(pseudo=pseudo)

    return inscrire_un


async def creer_partie(
    app: FastAPI, joueur: OpenedSession, duree: int = 86_400, couleur: int = 1
) -> ActiveGame:
    """Crée une partie au nom de ce joueur, à l'instant de l'horloge de l'application, et commet."""
    async with fabrique_de(app)() as session:
        partie = await create_game(session, joueur.account_id, duree, couleur, app.state.clock())
        await session.commit()
    return partie


async def rejoindre_partie(
    app: FastAPI, joueur: OpenedSession, code: str, couleur: int
) -> ActiveGame:
    """Fait entrer ce joueur dans la partie de ce code, à la même horloge, et commet."""
    async with fabrique_de(app)() as session:
        partie = await join_game(session, joueur.account_id, code, couleur, app.state.clock())
        await session.commit()
    return partie


async def faire_partir(app: FastAPI, joueur: OpenedSession, partie: ActiveGame) -> None:
    """Fait quitter cette partie au joueur, à la même horloge, et commet."""
    async with fabrique_de(app)() as session:
        await leave_game(session, joueur.account_id, partie.id, app.state.clock())
        await session.commit()


async def remplir_partie(
    app: FastAPI, inscrire: Inscrire, code: str, couleurs: Iterable[int]
) -> None:
    """Fait entrer dans la partie de ce code un joueur neuf par couleur."""
    for couleur in couleurs:
        await rejoindre_partie(app, await inscrire(), code, couleur)


@pytest.fixture
async def moi(app: FastAPI, inscrire: Inscrire, horloge_utc: HorlogeUtc) -> OpenedSession:
    """Un joueur entré dans sa partie il y a une heure, sans position reçue."""
    joueur = await inscrire()
    await creer_partie(app, joueur)
    horloge_utc.instant += timedelta(hours=1)
    return joueur


@pytest.fixture
def maintenant(moi: OpenedSession, horloge_utc: HorlogeUtc) -> datetime:
    return horloge_utc.instant


@pytest.fixture
async def alice(app: FastAPI, inscrire: Inscrire, moi: OpenedSession) -> OpenedSession:
    """Une joueuse entrée à l'instant dans la partie de `moi`."""
    joueuse = await inscrire()
    async with fabrique_de(app)() as session:
        code = await session.scalar(
            select(Game.code)
            .join(PlayerGame, PlayerGame.game_id == Game.id)
            .where(PlayerGame.account_id == moi.account_id)
        )
    assert code is not None
    await rejoindre_partie(app, joueuse, code, 2)
    return joueuse


@pytest.fixture
async def commune(app: FastAPI, moi: OpenedSession, maintenant: datetime) -> ActiveGame:
    """La partie de `moi`, et d'`alice` quand le test la demande."""
    async with fabrique_de(app)() as session:
        partie = await active_game(session, moi.account_id, maintenant)
    assert partie is not None
    return partie


Suivre = Callable[..., Awaitable[Flux]]
"""Ouvre un flux de la partie de `moi`, en son nom, sauf à nommer l'un ou l'autre ; `curseur` est
son `Last-Event-ID`."""


@pytest.fixture
async def suivre(
    app: FastAPI, settings: Settings, moi: OpenedSession, commune: ActiveGame
) -> AsyncIterator[Suivre]:
    # Une connexion par flux : le serveur ferme celle d'un flux en erreur, qui ne se réemploie pas.
    limites = Limits(max_keepalive_connections=0)
    async with (
        servir(app) as adresse,
        AsyncClient(base_url=adresse, timeout=None, limits=limites) as client,
    ):

        async def ouvrir_un(
            curseur: str | None = None,
            joueur: OpenedSession = moi,
            partie: object = commune.id,
            jeton: str | None = None,
        ) -> Flux:
            return await ouvrir_flux(
                client, partie, jeton or jeton_d_acces(settings, joueur), curseur
            )

        yield ouvrir_un


async def carte_de(app: FastAPI, joueur: OpenedSession, partie: ActiveGame) -> Carte:
    """L'état complet, tel que ce joueur le lit maintenant."""
    en_tetes = autorisation(app.state.settings, joueur)
    async with client_de(app) as client:
        reponse = await client.get(f"/v1/partie/{partie.id}/etat", headers=en_tetes)
    assert reponse.status_code == 200
    return Carte(reponse.json())


@contextmanager
def apres_la_requete(
    app: FastAPI, rang: int, geste: Callable[[], Awaitable[object]]
) -> Iterator[list[str]]:
    """Joue ce geste juste après la requête de ce rang, avant que son lecteur ne reprenne la main.
    Rend les requêtes vues, celles du geste exceptées."""
    moteur, vues, en_cours = app.state.engine.sync_engine, list[str](), False

    def apres(connexion: Any, _: Any, requete: str, *__: Any) -> None:
        nonlocal en_cours
        if en_cours:
            return
        vues.append(requete)
        if len(vues) == rang:
            en_cours = True
            connexion.connection.dbapi_connection.run_async(lambda _: geste())
            en_cours = False

    event.listen(moteur, "after_cursor_execute", apres)
    try:
        yield vues
    finally:
        event.remove(moteur, "after_cursor_execute", apres)


async def attendre_un_verrou(app: FastAPI, tache: asyncio.Task[Any]) -> None:
    """Attend qu'une transaction de la base soit en attente d'un verrou — celle de `tache`."""
    async with app.state.engine.connect() as connexion:
        for _ in range(500):
            if tache.done():
                break
            en_attente = await connexion.scalar(
                text(
                    "SELECT count(*) FROM pg_stat_activity "
                    "WHERE datname = current_database() AND wait_event_type = 'Lock'"
                )
            )
            if en_attente:
                return
            # PostgreSQL fige `pg_stat_activity` à la première lecture d'une transaction : la
            # suivante s'y tromperait jusqu'au bout.
            await connexion.rollback()
            await asyncio.sleep(0.01)
    pytest.fail("la transaction concurrente n'a attendu aucun verrou : la course n'a pas eu lieu")


async def en_concurrence[T, U](
    app: FastAPI,
    premiere: Callable[[AsyncSession], Awaitable[T]],
    seconde: Callable[[AsyncSession], Coroutine[Any, Any, U]],
) -> tuple[T, U]:
    """Deux transactions qui se disputent une ligne : la première écrit sans commettre, la seconde
    part et attend son verrou, puis la première commet, et la seconde finit et commet à son tour.

    Rend ce que chacune a rendu. Une exception de l'une ou de l'autre remonte, sans commit de
    celle qui l'a levée.
    """
    fabrique = fabrique_de(app)
    async with fabrique() as une, fabrique() as autre:
        resultat = await premiere(une)
        concurrente = asyncio.create_task(seconde(autre))
        await attendre_un_verrou(app, concurrente)
        await une.commit()
        rattrape = await concurrente
        await autre.commit()
    return resultat, rattrape


class TransportEnMemoire(Transport):
    """Garde les événements au lieu de les envoyer : ce qui serait parti est ce qu'on lit.

    L'événement y arrive **tel que le SDK le construit** — sérialisation, échantillonnage, piles,
    variables locales comprises —, et non tel qu'on le croit quand on écrit un dictionnaire à la
    main.
    """

    def __init__(self) -> None:
        super().__init__()
        self.evenements: list[dict[str, Any]] = []

    def capture_envelope(self, envelope: Any) -> None:
        for element in envelope.items:
            self.evenements.append(json.loads(element.payload.get_bytes()))


def client_sentry(
    taux: float = 1.0, **options: Any
) -> tuple[sentry_sdk.Client, TransportEnMemoire]:
    """Un client Sentry local, aux options que `configure_sentry` passe à `init`, sur un transport
    en mémoire.

    `init` est doublé le temps de lire ses options : c'est la frontière qui touche le processus.
    """
    recues: list[dict[str, Any]] = []
    with pytest.MonkeyPatch.context() as patch:
        patch.setattr(sentry_sdk, "init", lambda **kw: recues.append(kw))
        dsn = "https://cle-de-projet@o0.ingest.sentry.io/1"
        configure_sentry(reglages_surcharges({"sentry_dsn": dsn, "sentry_sample_rate": taux}))
    transport = TransportEnMemoire()
    return sentry_sdk.Client(**recues[0], **options, transport=transport), transport


@contextmanager
def sentry_local(taux: float = 1.0) -> Iterator[TransportEnMemoire]:
    """Le client de `client_sentry`, à la portée du contexte, toutes intégrations actives."""
    client, transport = client_sentry(taux)
    with sentry_sdk.isolation_scope() as portee:
        portee.set_client(client)
        yield transport


KID = "cle-locale-de-test"
"""Le `kid` sous lequel le faux JWKS publie la clé de la suite — Google sans Google (ADR
`backend-12`) : `JwksLocal`, `Forge` et leurs fixtures servent la connexion et la suppression
web."""

ISSUER = "https://accounts.google.com"


class Jeton(NamedTuple):
    """Un jeton tel qu'il se loge : sous sa clé, avec la valeur qu'on écrit, et ce qui ne doit pas
    sortir — le jeton nu, que l'en-tête `Authorization` porte derrière `Bearer`."""

    cle: str
    valeur: str
    secret: str


def _id_token(cle_rsa: rsa.RSAPrivateKey) -> Jeton:
    maintenant = int(time.time())
    jeton = jwt.encode(
        {"iss": ISSUER, "sub": "1", "iat": maintenant, "exp": maintenant},
        cle_rsa,
        algorithm="RS256",
        headers={"kid": KID},
    )
    return Jeton("id_token", jeton, jeton)


def _refresh_token(_: rsa.RSAPrivateKey) -> Jeton:
    jeton = new_refresh_token()
    return Jeton("refresh_token", jeton, jeton)


def _authorization(_: rsa.RSAPrivateKey) -> Jeton:
    cle = secrets.token_urlsafe(32)
    acces = issue_access_token(cle, uuid.uuid4(), uuid.uuid4(), datetime.now(UTC), 900)
    return Jeton("Authorization", f"Bearer {acces}", acces)


JETONS: dict[str, Callable[[rsa.RSAPrivateKey], Jeton]] = {
    "id_token": _id_token,
    "refresh_token": _refresh_token,
    "authorization": _authorization,
}
"""Les trois jetons qu'aucun journal ni Sentry ne doit porter (décision 1 de #154), chacun sous sa
forme réelle : un JWT RS256, un jeton de rafraîchissement tiré par `new_refresh_token` — si sa
forme change, le masquage rougit au lieu de laisser passer la nouvelle —, et un jeton d'accès
derrière `Bearer`."""

R42, R43, R44 = (secrets.token_urlsafe(48)[:taille] for taille in (42, 43, 44))
"""Des suites base64url de 42, 43 et 44 caractères : seule la longueur de `token_urlsafe(32)`,
43, est celle d'un jeton."""


class Porteur:
    """Un objet qui n'est ni chaîne ni conteneur, et dont le `repr` porte un jeton."""

    def __init__(self, jeton: str) -> None:
        self.jeton = jeton

    def __repr__(self) -> str:
        return f"Porteur(refresh_token={self.jeton!r})"


def nouvelle_cle_rsa() -> rsa.RSAPrivateKey:
    """Une clé RSA de 2 048 bits, la taille des clés de Google — tirée en mémoire, sans réseau."""
    return rsa.generate_private_key(public_exponent=65537, key_size=2048)


@pytest.fixture(scope="session")
def cle_rsa() -> rsa.RSAPrivateKey:
    """La clé RSA de la suite, tirée une fois : chaque tirage cherche deux grands premiers."""
    return nouvelle_cle_rsa()


ABSENT = object()
"""Une revendication retirée du jeton, plutôt que posée à une valeur."""


class JwksLocal(GoogleKeys):
    """La source de clés de Google, servie depuis la mémoire : la vraie `GoogleKeys`, cache,
    recherche du `kid` et pannes compris, dont seule la lecture réseau est remplacée.

    `fetch_data` est le point d'extension que PyJWT prévoit (`jwks_client.py`, `get_jwk_set` :
    « `fetch_data()` may be overridden by a subclass »). Elle note le fil qui la lit.
    """

    def __init__(self, jwks: dict[str, Any]) -> None:
        super().__init__("https://jwks.invalid/certs")
        self._jwks = jwks
        self.fils: list[int] = []

    def fetch_data(self) -> Any:
        self.fils.append(threading.get_ident())
        return self._jwks


def jwks_de(cle: rsa.RSAPrivateKey) -> dict[str, Any]:
    publique = jwt.algorithms.RSAAlgorithm.to_jwk(cle.public_key(), as_dict=True)
    return {"keys": [{**publique, "kid": KID, "alg": "RS256", "use": "sig"}]}


@pytest.fixture
def google(app: FastAPI, cle_rsa: rsa.RSAPrivateKey) -> JwksLocal:
    """Substitue à la source de clés de Google celle de la clé locale."""
    source = JwksLocal(jwks_de(cle_rsa))
    app.state.google_keys = source
    return source


@pytest.fixture(scope="module")
def autre_cle_rsa() -> rsa.RSAPrivateKey:
    return nouvelle_cle_rsa()


@pytest.fixture
async def sub(app: FastAPI) -> AsyncIterator[str]:
    """Un `sub` Google neuf ; le compte qui le porte est supprimé après le test, en cascade."""
    valeur = sub_neuf()
    yield valeur
    async with fabrique_de(app)() as session:
        lies = select(AuthIdentity.account_id).where(AuthIdentity.provider_user_id == valeur)
        await session.execute(delete(Account).where(Account.id.in_(lies)))
        await session.commit()


@dataclass
class Forge:
    """De quoi forger un jeton d'identité : la clé, l'`aud`, un nonce vivant, un `sub`."""

    cle: rsa.RSAPrivateKey
    autre_cle: rsa.RSAPrivateKey
    audience: str
    nonce: str
    sub: str

    def revendications(self, **surcharges: object) -> dict[str, object]:
        maintenant = int(time.time())
        revendications: dict[str, object] = {
            "iss": ISSUER,
            "aud": self.audience,
            "sub": self.sub,
            "nonce": self.nonce,
            "iat": maintenant - 60,
            "exp": maintenant + 3600,
            **surcharges,
        }
        return {nom: valeur for nom, valeur in revendications.items() if valeur is not ABSENT}

    def jeton(
        self, cle: rsa.RSAPrivateKey | None = None, kid: str = KID, **surcharges: object
    ) -> str:
        return jwt.encode(
            self.revendications(**surcharges),
            cle or self.cle,
            algorithm="RS256",
            headers={"kid": kid},
        )


@pytest.fixture
async def forge(
    client: AsyncClient,
    google: JwksLocal,
    settings: Settings,
    cle_rsa: rsa.RSAPrivateKey,
    autre_cle_rsa: rsa.RSAPrivateKey,
    sub: str,
) -> Forge:
    """Une forge, son nonce obtenu par la route — comme le client l'obtient."""
    nonce = (await client.post("/v1/auth/nonce")).json()["nonce"]
    return Forge(cle_rsa, autre_cle_rsa, settings.google_web_client_id, nonce, sub)


class JwksEnPanne(JwksLocal):
    """Une source de clés dont la lecture échoue, ou rend autre chose qu'un jeu de clés."""

    def __init__(self, lire: Callable[[], Any]) -> None:
        super().__init__({})
        self._lire = lire

    def fetch_data(self) -> Any:
        return self._lire()


def fabrique_de(app: FastAPI) -> async_sessionmaker[AsyncSession]:
    """La fabrique de sessions que le cycle de vie a rangée dans ``app.state``."""
    fabrique: async_sessionmaker[AsyncSession] = app.state.sessionmaker
    return fabrique


async def evenements_persistes(app: FastAPI, partie: uuid.UUID) -> list[GameEvent]:
    """Ce que voit une session *neuve* — donc ce qui a réellement été commis."""
    async with fabrique_de(app)() as session:
        resultat = await session.execute(
            select(GameEvent).where(GameEvent.game_id == partie).order_by(GameEvent.seq)
        )
        return list(resultat.scalars())


async def statut_de(app: FastAPI, partie: ActiveGame) -> str | None:
    async with fabrique_de(app)() as session:
        return await session.scalar(select(Game.status).where(Game.id == partie.id))


async def participations_de(app: FastAPI, partie: ActiveGame) -> list[PlayerGame]:
    """Les participations de cette partie, par couleur : deux identifiants d'une même milliseconde
    ne diraient pas l'ordre des arrivées."""
    async with fabrique_de(app)() as session:
        lues = (
            select(PlayerGame).where(PlayerGame.game_id == partie.id).order_by(PlayerGame.color_id)
        )
        return list(await session.scalars(lues))


async def journal_de(app: FastAPI, partie: ActiveGame) -> list[tuple[str, dict[str, Any]]]:
    return [(e.type, e.payload) for e in await evenements_persistes(app, partie.id)]


async def ecrire_au_journal(
    app: FastAPI, partie: ActiveGame, type_: str, charge: dict[str, Any]
) -> None:
    """Un événement de cette partie, commis, sans le geste qui l'écrit d'ordinaire."""
    async with fabrique_de(app).begin() as session:
        await record_event(session, partie.id, type_, charge)


class MoteurEspion:
    """Un moteur qui n'ouvre rien et note seulement qu'on l'a libéré.

    Doublure de notre propre fabrique, et non d'une frontière du système : c'est le seul moyen
    d'observer une libération, `AsyncEngine.dispose` ne laissant aucune trace visible.
    """

    def __init__(self) -> None:
        self.libere = False

    async def dispose(self) -> None:
        self.libere = True


@pytest.fixture
def moteur_espion(monkeypatch: pytest.MonkeyPatch) -> MoteurEspion:
    """Substitue au moteur une doublure qui note sa libération.

    La substitution vise ``core.resources``, où les fabriques sont désormais appelées : c'est le
    module qui ouvre les ressources, quel que soit l'hôte qui les consomme.
    """
    moteur = MoteurEspion()
    monkeypatch.setattr(resources, "create_engine", lambda _: moteur)
    return moteur
