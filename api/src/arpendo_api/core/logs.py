"""Les journaux du paquet : un objet JSON par ligne, sur la sortie standard, et rien d'autre.

Un seul rendu pour **tous** les loggers du processus — le nôtre, celui d'uvicorn, celui d'Alembic,
ceux des bibliothèques. Docker collecte la sortie standard ; il n'y a donc ni fichier, ni rotation,
ni second flux à déclarer quelque part.

**Deux exceptions**, sur stderr : une ligne perdue, réduite à ``LOST_LINE``, et le refus de
démarrage. Les points d'entrée lisent leur configuration *avant* d'appeler ``configure_logging``,
donc la ``ConfigurationError`` de ``core.settings`` sort en traceback — c'est délibéré, et c'est ce
qui garantit que la valeur fautive ne traverse jamais cette chaîne de rendu.
"""

import contextlib
import logging
import sys
from collections.abc import MutableMapping
from typing import TextIO

import structlog
from structlog.typing import Processor

from arpendo_api.core.redaction import REDACTED, redact_line

UVICORN_LOGGERS = ("uvicorn", "uvicorn.error", "uvicorn.access")
"""Les loggers qu'uvicorn configure **avant** d'appeler la fabrique d'application.

Il leur pose ses propres handlers de texte : les laisser en place ferait deux formats sur la même
sortie. On les désarme et on les fait propager jusqu'au handler racine, ce qui évite d'avoir à
passer un ``--log-config`` — une troisième déclaration, qu'il faudrait tenir à jour dans le
Dockerfile, dans le compose et sur le poste.
"""

SHARED_PROCESSORS: tuple[Processor, ...] = (
    structlog.contextvars.merge_contextvars,
    structlog.stdlib.add_logger_name,
    structlog.stdlib.add_log_level,
    structlog.processors.TimeStamper(fmt="iso", utc=True),
    structlog.processors.format_exc_info,
    redact_line,
)
"""Ce qui compose une ligne, avant son rendu — et pour les deux origines à la fois.

La même liste sert de chaîne structlog et de ``foreign_pre_chain`` du formateur : c'est ce qui
donne les **mêmes clés** à une ligne venue d'un ``logging.Logger`` et à une ligne structlog. Deux
listes divergeraient au premier ajout, et la divergence ne se verrait que dans l'agrégateur.

``merge_contextvars`` en tête : c'est lui qui verse dans la ligne le contexte lié à la requête en
cours — l'identifiant de requête, et demain la partie ou le compte. Un contexte de plus s'ajoute
par un ``bind_contextvars`` dans le domaine qui le connaît, sans toucher à cette liste.

``redact_line`` en dernier (``core/redaction.py``) : il voit la ligne entière — le contexte versé,
le message, les arguments, la trace que ``format_exc_info`` vient d'écrire, la pile — et en retire
tout jeton (décision 1 de #154) et toute position (ADR ``backend-06``, « Décision », point 3), pour
les deux origines.

Le rendu de la pile, lui, **ne peut pas** être partagé : voir ``_rename_stack_info``.
"""


def _rename_stack_info(
    _: object, __: str, event: MutableMapping[str, object]
) -> MutableMapping[str, object]:
    """Range sous ``stack`` la pile qu'une ligne de la stdlib porte sous ``stack_info``.

    C'est le seul endroit où les deux origines ne peuvent pas partager le même processeur, et la
    raison mérite d'être écrite. ``StackInfoRenderer`` de structlog ne *transporte* pas la pile :
    il la **recalcule depuis sa propre frame** (vérifié dans ``structlog/processors.py``). Sur la
    chaîne structlog il s'exécute au moment de l'appel, donc la pile est celle de l'appelant, la
    bonne. Dans la ``foreign_pre_chain`` il s'exécuterait au moment du *formatage*, dans la pile du
    handler : il jetterait la pile exacte que ``ProcessorFormatter`` vient de recopier depuis
    l'enregistrement, pour la remplacer par une pile fausse.

    D'où ce renommage à la place : la stdlib garde sa pile — celle du point d'appel réel — et les
    deux origines rendent la même clé, ce que la promesse de clés stables exige.
    """
    if (pile := event.pop("stack_info", None)) is not None:
        event["stack"] = pile
    return event


LOST_LINE = '{"event": "ligne de journal perdue", "level": "error"}\n'
"""Ce qui part sur stderr quand une ligne ne peut ni se rendre ni s'écrire. Fixe : rien de ce qui a
échoué n'y figure."""


class JsonHandler(logging.StreamHandler[TextIO]):
    """Le handler que ce module pose : reconnaissable, et muet sur les arguments d'une ligne ratée.

    Un ``StreamHandler`` nu obligerait à reconnaître le nôtre à son *formateur*, or un
    ``ProcessorFormatter`` n'a rien qui nous appartienne : le SDK Sentry, un agrégateur ou un
    tiers quelconque peut en poser un. ``configure_logging`` se croirait alors déjà configurée et
    rendrait la main sans rien faire — sans ``JSONRenderer``, sans reprendre les loggers d'uvicorn,
    sans poser le niveau : exactement les deux formats sur la même sortie que ce module existe pour
    empêcher.

    C'est aussi ce qui permet aux tests de désinstaller *notre* handler sans toucher aux leurs,
    sans réécrire le prédicat d'idempotence de leur côté.
    """

    def handleError(self, record: logging.LogRecord) -> None:
        """Réémet une fois, sans ses arguments, une ligne qui n'a pas pu s'écrire.

        Le cas courant est un gabarit qui ne s'accorde pas avec ses arguments. La méthode d'origine
        écrit alors sur stderr une trace et « Arguments: (…) » (``logging/__init__.py``, Python
        3.13), hors de la chaîne, donc hors du masquage. Ici la ligne garde son gabarit, et
        ``positional_args``, la clé où structlog range les siens, dit qu'ils sont retirés.

        La copie laisse l'enregistrement intact aux handlers suivants. Un second échec — flux fermé,
        valeur liée que rien ne rend — ne laisse que ``LOST_LINE`` sur stderr, et ne lève jamais.
        """
        try:
            bare = logging.makeLogRecord({**record.__dict__, "args": ()})
            with structlog.contextvars.bound_contextvars(positional_args=REDACTED):
                line = self.format(bare)
            self.stream.write(line + self.terminator)
            self.flush()
        except Exception:
            with contextlib.suppress(Exception):
                sys.stderr.write(LOST_LINE)


def _already_configured(root: logging.Logger) -> bool:
    """Dit si le handler de ce module est déjà posé sur la racine.

    L'état vit dans l'arbre de logging, pas dans un drapeau de module : c'est le seul endroit où
    il reste vrai. Un drapeau survivrait au retrait du handler — par un test, par un tiers — et la
    configuration ne se reposerait jamais.
    """
    return any(isinstance(handler, JsonHandler) for handler in root.handlers)


def configure_logging() -> None:
    """Installe le rendu JSON sur la racine, une fois, sans déloger personne.

    Appelée par chaque point d'entrée du paquet — la fabrique d'application, le worker, la
    révocation des sessions et l'environnement des migrations, sans quoi ``alembic upgrade``
    resterait muet. Elle est donc **idempotente** : le second appel ne fait rien, plutôt que de
    doubler chaque ligne.

    Elle **ajoute** son handler et n'en retire aucun. Mesuré : un ``basicConfig(force=True)`` vide
    le handler de capture de pytest, et la suite perd ses assertions sur les journaux. Le handler
    d'un tiers est là pour une raison que cette fonction ne connaît pas. Elle pose en revanche le
    **niveau** de la racine, qu'elle écrase donc : sans cela, le défaut ``WARNING`` de la stdlib
    retiendrait les lignes ``info`` que tout ce module existe pour produire.

    Les loggers d'uvicorn font exception et sont désarmés : lui les configure avant d'appeler la
    fabrique, donc ne pas le faire laisserait deux formats sur la même sortie.

    Limite connue : la garde n'observe que le **handler**, pas la configuration structlog. Les deux
    sont posées ensemble et rien en production ne défait l'une sans l'autre ; un test qui appelle
    ``structlog.reset_defaults()`` sans retirer le handler obtiendrait, lui, une moitié de
    configuration — d'où la fixture qui fait les deux.
    """
    root = logging.getLogger()
    if _already_configured(root):
        return

    structlog.configure(
        processors=[
            # Avant la chaîne partagée : ``redact_line``, qui la finit, doit voir la pile.
            structlog.processors.StackInfoRenderer(),
            *SHARED_PROCESSORS,
            structlog.stdlib.ProcessorFormatter.wrap_for_formatter,
        ],
        logger_factory=structlog.stdlib.LoggerFactory(),
        wrapper_class=structlog.stdlib.BoundLogger,
    )

    handler = JsonHandler(sys.stdout)
    handler.setFormatter(
        structlog.stdlib.ProcessorFormatter(
            foreign_pre_chain=[*SHARED_PROCESSORS, _rename_stack_info],
            processors=[
                structlog.stdlib.ProcessorFormatter.remove_processors_meta,
                structlog.processors.JSONRenderer(),
            ],
        )
    )
    root.addHandler(handler)
    root.setLevel(logging.INFO)

    for name in UVICORN_LOGGERS:
        logger = logging.getLogger(name)
        logger.handlers.clear()
        logger.propagate = True
