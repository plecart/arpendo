"""Le magasin que la suite se réserve pour elle seule, et rien d'autre : sa base PostgreSQL.

Deux suites lancées en même temps sur un poste visaient la même base PostgreSQL (#94). Elles s'y
détruisaient par **deux** mécanismes, et le second dit pourquoi l'unité d'isolation est la base et
non la clé : les lignes du journal étaient alors purgées par préfixe de type ; et le test des
migrations **redescend le schéma à `base`** pendant que la voisine écrit dedans. Une clé de suite
portée par les préfixes aurait couvert le premier — on ne partitionne pas une table par une clé de
ligne quand c'est la table qu'on supprime.

**Module neutre, sans fixture.** La fixture qui l'appelle vit dans ``conftest.py``, où pytest la
découvre ; ici ne vivent que la réservation et sa libération, appelables et lisibles seules.

Le point d'entrée est :func:`magasins_de_la_suite`, qui rend les variables d'environnement à poser
**avant toute lecture de la configuration** par qui que ce soit dans le processus : les fixtures,
l'``env.py`` d'Alembic et le test des migrations. C'est ce qui permet à l'isolation de tenir en un
seul point sans qu'aucune ligne d'``api/src/`` ne change : tout le paquet lit sa configuration par
``Settings``, et ``Settings`` lit l'environnement.
"""

import asyncio
import os
import uuid
from collections.abc import Iterator
from contextlib import contextmanager

from sqlalchemy import text
from sqlalchemy.engine import make_url
from sqlalchemy.ext.asyncio import create_async_engine

# ─── Identité de l'exécution ──────────────────────────────────────────────────

JETON_DE_LA_SUITE = uuid.uuid4().hex
"""L'identité de **cette** exécution de la suite, tirée une fois au chargement du module.

Elle nomme la base PostgreSQL de la suite, si bien qu'une base orpheline se rattache à l'œil à
l'exécution qui l'a laissée. Sous pytest-xdist, chaque processus charge ce module : autant de
jetons, donc de bases, que de processus.

**Aléatoire, et surtout pas le pid.** Un pid se réattribue, et ce qu'il faudrait écrire pour
survivre à sa réattribution serait précisément ce qu'on ne veut pas ici — une destruction avant
création. Le raisonnement complet, et les deux options écartées, sont dans le README d'`api/`,
section « Tester et vérifier » : y aller avant de croire qu'un identifiant plus lisible ferait
aussi bien.
"""

# ─── Magasin PostgreSQL — une base par suite ──────────────────────────────────

DATABASE_URL = os.environ["DATABASE_URL"]
"""Le DSN PostgreSQL de l'environnement, **capté avant que la suite ne pose le sien**.

Lu à l'import — donc à la collecte, avant toute fixture. C'est le point de vue de l'administrateur :
le serveur sur lequel la base de la suite se crée et se détruit.
"""

PREFIXE_BASE = "arpendo_test_"
"""Ce qui distingue une base de suite d'une base d'application, à l'œil et au `\\l`.

Nommer les orphelines d'un préfixe commun est ce qui rend leur nettoyage manuel possible — c'est la
seule chose que leur nom ait besoin de dire, puisque le processus qui l'a créée est mort. Voir le
README d'`api/`, section « Tester et vérifier ».
"""

BASE_DE_LA_SUITE = f"{PREFIXE_BASE}{JETON_DE_LA_SUITE}"
"""Le nom de la base de cette suite. 45 caractères, bien sous les 63 d'un identifiant PostgreSQL."""

DSN_DE_LA_SUITE = (
    make_url(DATABASE_URL).set(database=BASE_DE_LA_SUITE).render_as_string(hide_password=False)
)
"""Le DSN d'origine, pointé sur la base de la suite — identifiants, hôte et port inchangés.

``hide_password=False`` : ce DSN est remis à SQLAlchemy, jamais affiché. C'est ``Settings`` qui le
masque partout où les réglages se lisent, en le portant dans un ``SecretStr``.
"""

DETRUIRE_LA_BASE = f'DROP DATABASE IF EXISTS "{BASE_DE_LA_SUITE}" WITH (FORCE)'
"""L'ordre de sortie, joué **une seule fois** et sur une base dont on sait qu'elle est à nous.

Ce qui le rend sûr n'est pas le nom mais l'ordre des opérations : on ne l'atteint qu'après un
``CREATE DATABASE`` réussi, donc la base qu'il détruit est celle que **cette** session a créée.
Une destruction jouée *avant* la création n'aurait pas cette propriété — voir
:func:`_base_postgresql`.

``WITH (FORCE)`` coupe les connexions qui traîneraient : sans lui, un moteur qu'un test aurait
oublié de libérer ferait échouer la destruction, et une orpheline naîtrait d'une suite **terminée
normalement**.
"""


def nom_de_base(url: str) -> str | None:
    """Le nom de la base que désigne un DSN SQLAlchemy.

    Args:
        url: un DSN au format SQLAlchemy, ``postgresql+asyncpg://…/nom``.

    Returns:
        Le nom de la base, ou ``None`` si le DSN n'en nomme aucune — rendu tel quel plutôt que
        ramené à la chaîne vide : un repli que rien n'atteint est du code mort, et ``None`` se lit
        mieux dans le message d'un garde que deux apostrophes accolées.
    """
    return make_url(url).database


def _administrer(ordre: str) -> None:
    """Exécute un ordre d'administration sur le serveur, hors de toute transaction.

    ``AUTOCOMMIT`` n'est pas une préférence : PostgreSQL refuse ``CREATE DATABASE`` et
    ``DROP DATABASE`` dans un bloc transactionnel, et SQLAlchemy en ouvre un par défaut. Le moteur
    naît et meurt avec l'ordre — il n'y a pas de pool à garder chaud pour deux instructions par
    session, et une connexion qui survivrait empêcherait la destruction de la base.

    Synchrone, comme la fixture qui l'appelle : celle-ci doit rendre la main avant ``schema``, qui
    joue Alembic par ``asyncio.run`` et ne tolère donc pas d'être appelée depuis une boucle en
    cours.

    Args:
        ordre: le SQL à exécuter. Il n'est **jamais** composé depuis une donnée extérieure : les
            seuls ordres de ce module nomment :data:`BASE_DE_LA_SUITE`, dérivé d'un jeton tiré
            par ce module. Un identifiant SQL ne se paramètre pas, donc rien d'autre ne doit
            arriver ici.
    """

    async def _executer() -> None:
        moteur = create_async_engine(DATABASE_URL, isolation_level="AUTOCOMMIT")
        try:
            async with moteur.connect() as connexion:
                await connexion.execute(text(ordre))
        finally:
            await moteur.dispose()

    asyncio.run(_executer())


@contextmanager
def _base_postgresql() -> Iterator[str]:
    """Crée la base de la suite pour la durée de la session, et la détruit en sortant.

    **Une création, une destruction, et rien entre les deux** — le nom n'étant jamais réattribué
    (:data:`JETON_DE_LA_SUITE`), la création ne peut pas entrer en collision, et il n'y a donc ni
    idempotence à organiser ni erreur de doublon à rattraper. Le code qui manque ici est la moitié
    de l'intérêt du jeton.

    Le ``DROP`` de sortie ne s'atteint qu'après une création réussie : il ne porte donc que sur la
    base de cette session, jamais sur celle d'une voisine. Un ``kill -9`` ne l'atteint pas du tout
    et laisse une orpheline — inoffensive, et à balayer à la main : le README d'`api/` dit pourquoi
    et comment.

    Yields:
        Le DSN de la base de la suite, à poser dans ``DATABASE_URL``.
    """
    _administrer(f'CREATE DATABASE "{BASE_DE_LA_SUITE}"')
    try:
        yield DSN_DE_LA_SUITE
    finally:
        _administrer(DETRUIRE_LA_BASE)


# ─── Point d'entrée ───────────────────────────────────────────────────────────


@contextmanager
def magasins_de_la_suite() -> Iterator[dict[str, str]]:
    """Réserve les magasins de la suite, et rend l'environnement qui les désigne.

    Un seul aujourd'hui, la base PostgreSQL. Un second s'ajouterait ici, imbriqué dans le premier
    pour que la base déjà créée soit détruite si sa propre réservation échoue — et nulle part
    ailleurs.

    Yields:
        Les variables d'environnement à poser **avant toute lecture de la configuration**, par nom.
        Les poser suffit à dérouter tout le processus : le paquet ne lit sa configuration que par
        ``Settings``.
    """
    with _base_postgresql() as database_url:
        yield {"DATABASE_URL": database_url}
