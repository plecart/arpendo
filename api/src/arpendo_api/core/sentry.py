"""Sentry côté serveur : l'initialisation, les alertes, et ce qu'on retire avant d'envoyer.

Deux filets superposés, parce qu'aucun ne suffit seul (cadrage §13.10 — « le scrubbing PII doit
être configuré explicitement, sinon on reconstruit exactement l'historique de localisation que
§12.3 interdit ») :

- ``EventScrubber``, fourni par le SDK, travaille **par clé** — il vide ``password``, ``token``,
  ``authorization``, et les clés de position et de jeton qu'on lui ajoute. Il ne regarde ni le
  message, ni la valeur d'une exception : mesuré, il les laisse passer entiers. Il est posé sous la
  forme de ``TokenScrubber``, qui retire d'abord tout jeton et la valeur de toute clé de position de
  l'événement entier (``core/redaction.py``), comme la chaîne des journaux.
- ``scrub``, en ``before_send``, travaille **par motif** sur tout le corps de l'événement. C'est
  lui qui attrape une coordonnée noyée dans un message, ou le secret qu'une ``ValidationError``
  de pydantic recopie en clair dans son texte.
"""

import re
from collections.abc import Callable
from typing import Any, Literal, cast

import sentry_sdk
from sentry_sdk.scrubber import DEFAULT_DENYLIST, EventScrubber
from sentry_sdk.types import Event, Hint

from arpendo_api.core.redaction import (
    POSITION_KEYS,
    POSITION_PATTERNS,
    redact,
    redact_degree_pair,
    redact_text,
)
from arpendo_api.core.settings import Settings

PROJECT_KEYS = [
    *POSITION_KEYS,
    "email",
    "refresh_token",
    "id_token",
    "access_token",
]
"""Les clés que **ce projet** ajoute au denylist du SDK : la position, l'adresse e-mail, et les
trois champs de jeton des corps de l'authentification.

Nommées par leur provenance et non par leur nature — « les clés de position » exclurait ``email``,
qui est là pour la même raison sans être une position.

``token``, ``authorization``, ``password``, ``cookie`` et 29 autres y sont **déjà** : les répéter
ici donnerait à croire qu'ils n'y seraient pas sans nous. ``token`` n'y couvre pas
``refresh_token`` : la comparaison est exacte, sans la casse (``scrub_dict`` de
``sentry_sdk/scrubber.py``).
"""

DENYLIST = [*DEFAULT_DENYLIST, *PROJECT_KEYS]
"""Le denylist complet passé à ``EventScrubber``.

Il **remplace** celui du SDK et ne s'y ajoute pas — lu dans ``sentry_sdk/scrubber.py`` :
``self.denylist = DEFAULT_DENYLIST.copy() if denylist is None else denylist``. N'y poser que les
clés du projet retirerait donc en silence les **33** du SDK, en croyant en ajouter huit.

Les quatre clés d'adresse IP (``x_forwarded_for``, ``x_real_ip``, ``ip_address``, ``remote_addr``)
ne sont pas concernées : ``EventScrubber`` les ajoute **toujours** ici, quel que soit le denylist
qu'on lui passe — mesuré. Elles dépendent du paramètre ``send_default_pii`` de *son constructeur*,
qu'on ne lui passe pas et dont le défaut est faux ; ce n'est pas l'option homonyme d'``init``.
"""


class TokenScrubber(EventScrubber):
    """``EventScrubber``, précédé du masquage des jetons et des clés de position
    (``core/redaction.py``) sur l'événement entier.

    Les clés de position y sont, bien qu'au denylist : le SDK ne le lit que sous ``request``,
    ``extra``, ``user``, les fils d'Ariane, les variables et les spans, et jamais dans un corps JSON
    dont la racine est une liste (``scrub_event`` et ``scrub_request``, ``scrubber.py``, SDK
    2.68.1). Les arguments d'une ligne de journal et un contexte lui échappent.

    Posé en ``event_scrubber`` et non en ``before_send``, où ``scrub`` reste seul : sa table de
    cas est partagée avec le client (``contrats/filtrage-sentry.json``). Le client du SDK appelle
    ``scrub_event`` **avant** de sérialiser l'événement, puis d'appeler ``before_send``
    (``client.py``, ``_prepare_event``, SDK 2.68.1) : un paramètre de journal y est encore un
    objet, que ``redact`` remplace par son ``repr`` assaini quand ce ``repr`` porte un jeton.

    Le masquage passe le premier : une clé que le denylist retire aussi finit annotée par le SDK
    (``AnnotatedValue``), que Sentry affiche comme une valeur retirée.
    """

    def scrub_event(self, event: Event) -> None:
        raw = cast(dict[str, Any], event)
        raw.update(cast(dict[str, Any], redact(raw)))
        super().scrub_event(event)


PATTERNS = (
    re.compile(r"\bBearer\s+[\w\-._~+/]+=*", re.IGNORECASE),
    *POSITION_PATTERNS,
    re.compile(r"\b[\w.%+-]+@[\w.-]+\.[A-Za-z]{2,}\b"),
)
"""Les motifs retirés des **chaînes**, quel que soit l'endroit de l'événement où elles logent.

Les positions sont celles de ``POSITION_PATTERNS`` (``core/redaction.py``), que les journaux
partagent, et passent après le jeton, comme là-bas. L'adresse e-mail vient en dernier : elle
emporterait la longitude d'une paire qui lui est collée, et laisserait la latitude.

Les motifs sont recopiés caractère pour caractère dans le domaine du client
(``client/Assets/Arpendo/Domaine/Rapports/FiltrageSentry.cs``), sans y être strictement
équivalents : .NET lit le texte en unités UTF-16, Python en points de code, et leurs classes
Unicode diffèrent. Les deux codes divergent donc aux marges d'Unicode, **dans les deux sens** :
le serveur retire seul des chiffres hors du plan multilingue de base, un séparateur de onze
émojis, un exposant (²) dans un jeton porteur ou une adresse e-mail, un séparateur d'information
(``\\x1c``–``\\x1f``) après « Bearer » ; le client retire seul une marque combinante (catégorie
``Mn``) dans une adresse e-mail — mesuré sous .NET 10 contre Python le 15 décembre 2026
(remarques de ``FiltrageSentry``). Au contact d'un nom de coordonnée, le serveur retire seul après
une marque combinante, le client après un exposant (mesuré de même le 27 décembre 2026). Pas de
``re.ASCII`` pour les rapprocher : ce serait réduire la protection du serveur.

Une position voyage aussi sous forme de **nombres** : ``redact_degree_pair`` les retire.
"""


def _scrub_value(value: Any) -> Any:
    """Descend dans la structure, et en assainit les chaînes et les paires de degrés.

    Générique par nécessité, pas par goût : le protocole Sentry range le texte à des endroits qui
    changent d'une version à l'autre — ``logentry``, ``exception.values[].value``,
    ``breadcrumbs.values[].data``, ``extra``, ``request``, et ceux qu'une intégration ajoutera. Une
    traversée qui nomme ses emplacements est une liste à tenir à jour, et le jour où elle manque
    un emplacement, personne ne le voit : l'événement part.
    """
    if isinstance(value, str):
        return redact_text(value, PATTERNS)
    if isinstance(value, dict):
        siblings = redact_degree_pair(value.values())
        return {key: _scrub_value(inner) for key, inner in zip(value, siblings, strict=True)}
    if isinstance(value, list):
        return [_scrub_value(inner) for inner in redact_degree_pair(value)]
    return value


def scrub(event: Any, hint: Any = None) -> Any:
    """Le ``before_send`` : rend une copie assainie de l'événement, sans jamais toucher l'original.

    **Pure**, et c'est ce qui la rend éprouvable : un test la nourrit d'un dictionnaire écrit à la
    main, sans réseau, sans ``init``, sans projet Sentry. La copie est **structurelle et gratuite**
    — ``_scrub_value`` reconstruit chaque dictionnaire et chaque liste au lieu de les modifier, ce
    qui rend l'original intact sans qu'un ``deepcopy`` soit nécessaire. Mesuré : le retirer ne fait
    rougir aucun test, parce qu'il ne servait à rien.

    Args:
        event: l'événement que le SDK s'apprête à envoyer.
        hint: le contexte que le SDK joint à l'événement (exception d'origine, enregistrement de
            journal). Non lu — la signature l'exige, ``before_send`` étant appelé avec deux
            arguments.

    Returns:
        L'événement assaini. Jamais ``None`` : ce module ne décide pas d'abandonner un événement,
        c'est le rôle de l'échantillonnage.
    """
    return _scrub_value(event)


ALERT = "alerte"
"""Le premier élément de l'empreinte de toute alerte — ce que l'échantillonneur reconnaît.

Une **alerte** est un événement que le serveur émet de lui-même — la surveillance des sauvegardes
(ADR `backend-03`, décision 2), une session perdue en partie (ADR `backend-09`, décision 6) : un
seul ticket par cause, et jamais tiré au sort (décision 5 de #153) — une panne de sauvegarde vue
une fois sur cent serait une panne invisible.
"""


def capture_alert(cause: str, message: str, level: Literal["error", "warning"] = "error") -> None:
    """Émet une alerte : un événement dont l'empreinte nomme la cause.

    L'empreinte, fixe, groupe toutes les occurrences d'une cause en un ticket qui se répète ; le
    message porte le détail du moment.

    Args:
        cause: l'identifiant stable de la cause — `archivage-en-echec`, par exemple.
        message: ce que le ticket affiche.
        level: le niveau de l'événement ; il ne change rien à l'échantillonnage.
    """
    sentry_sdk.capture_event({"level": level, "message": message, "fingerprint": [ALERT, cause]})


def error_sampler(sample_rate: float) -> Callable[[Event, Hint], float]:
    """L'échantillonneur d'erreurs : 1 pour une alerte, `sample_rate` pour tout le reste.

    Posé, il **remplace** `sample_rate` dans `sentry_sdk.init` (doc Sentry pour Python,
    « Sampling » ; `_should_sample_error` du client 2.68.1 le lit à la place) : le taux du cadrage
    (§13.11, garde-fou de coût) passe donc par lui, entier, pour toute erreur qui n'est pas une
    alerte. L'alerte est reconnue à son empreinte, posée par `capture_alert` — le dictionnaire de
    l'événement est celui que le SDK passe à l'échantillonneur.

    Args:
        sample_rate: la part des erreurs ordinaires à garder, dans `]0, 1]`.
    """

    def sample(event: Event, hint: Hint) -> float:
        return 1.0 if event.get("fingerprint", [])[:1] == [ALERT] else sample_rate

    return sample


def configure_sentry(settings: Settings) -> None:
    """Initialise Sentry — ou ne fait **rien du tout**, si aucun DSN n'est configuré.

    « Désactivé » veut dire *aucun appel à* ``sentry_sdk.init``, et non un ``init`` avec un DSN
    vide : ce dernier installe quand même les intégrations, les handlers de journalisation et le
    hook d'exceptions non rattrapées. C'est une différence qu'on ne voit pas sur un poste de
    développement et qui compte partout ailleurs. C'est le validateur d'``OptionalSecret`` qui rend
    cette branche atteignable — sans lui, ``SENTRY_DSN=`` donnerait ``SecretStr('')``, une valeur
    présente et fausse.

    Appelée par les deux hôtes qui servent du trafic — la fabrique d'application et le worker —
    après ``configure_logging``. **Cet ordre est une convention, pas une contrainte** : mesuré, le
    SDK n'installe aucun handler sur la racine, il remplace ``logging.Logger.callHandlers``, ce qui
    le rend insensible à l'ordre. On va donc simplement du moins effectif au plus effectif :
    les réglages, puis les journaux, puis le seul des trois qui ouvre une porte vers le réseau.
    L'environnement des migrations ne l'appelle pas : un processus court, sans requête, dont
    l'échec se lit dans le code de retour.

    ``include_local_variables=False`` ferme **une** voie : le SDK joint par défaut les variables
    locales de chaque frame, et une ``position = (48.858370, 2.294481)`` en sortait telle quelle.
    Le prix est réel — les traces perdent leurs variables locales, partout et pas seulement dans
    Territoire — et il est assumé : §12.3 pèse plus lourd qu'un confort de débogage, et type,
    message, pile, fichier et ligne restent.

    **Ce n'est pas la seule voie, et il ne faut pas le croire.** Les autres sont fermées par
    ``TokenScrubber``, qui lit les clés, et par ``scrub``, dont la règle de la paire vaut pour les
    chaînes *et* pour les nombres — le détail est dans ``POSITION_PATTERNS`` et
    ``redact_degree_pair`` (``core/redaction.py``). Les formes connues sont épinglées par
    ``FORMES_DE_POSITION`` dans les tests, le corps d'une requête et une erreur de base par
    ``test_sentry_positions.py`` ; ce que la règle laisse est au README (« Journaux »). Reste
    ouvert, et documenté : le **contexte source** des frames, que le SDK joint aussi
    (``include_source_context``) — il porte du code, donc une donnée d'utilisateur ne peut pas s'y
    trouver, mais une valeur écrite en dur dans le code, si.

    Le taux d'échantillonnage passe par ``error_sampler`` et non par ``sample_rate`` : les alertes
    n'y sont jamais soumises, tout le reste l'est.

    Args:
        settings: les réglages validés. Seuls ``sentry_dsn`` et ``sentry_sample_rate`` sont lus.
    """
    if settings.sentry_dsn is None:
        return

    sentry_sdk.init(
        dsn=settings.sentry_dsn.get_secret_value(),
        error_sampler=error_sampler(settings.sentry_sample_rate),
        send_default_pii=False,
        include_local_variables=False,
        before_send=scrub,
        event_scrubber=TokenScrubber(denylist=DENYLIST, recursive=True),
    )
