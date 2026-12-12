"""Réglages de l'application, lus dans l'environnement et nulle part ailleurs."""

from typing import Annotated, Self

from pydantic import (
    AfterValidator,
    BeforeValidator,
    Field,
    SecretStr,
    ValidationError,
    model_validator,
)
from pydantic_settings import BaseSettings, SettingsConfigDict


def _reject_blank(secret: SecretStr) -> SecretStr:
    """Rejette une valeur que le shell a posée mais qui ne porte rien.

    ``DATABASE_URL="   "`` n'est pas une variable absente : elle existe, elle est non vide, et
    une longueur minimale la laisserait passer. Elle ne désigne pourtant rien. Refuser le blanc
    ramène ce cas à celui qu'on sait déjà traiter — un démarrage qui échoue bruyamment.

    Args:
        secret: la valeur lue dans l'environnement, déjà emballée.

    Returns:
        Le secret reçu, inchangé. On ne le rogne pas : c'est une validation, pas une correction,
        et rogner en silence masquerait un ``.env`` mal écrit au lieu de le signaler.

    Raises:
        ValueError: si la valeur ne contient que des blancs. Le message ne cite jamais la valeur —
            pydantic nomme le champ, pas son contenu.
    """
    if not secret.get_secret_value().strip():
        raise ValueError("valeur vide ou faite uniquement de blancs")
    return secret


Secret = Annotated[SecretStr, AfterValidator(_reject_blank)]
"""Une chaîne requise et non blanche, mais **masquée** partout où les réglages s'affichent.

Le type de tout réglage sensible : ``repr``, ``str`` et ``model_dump()`` en rendent
``SecretStr('**********')``, donc ni une trace, ni un journal, ni un rapport d'erreur qui
sérialise les réglages ne peut le divulguer. La valeur ne s'obtient que par un
``.get_secret_value()`` explicite, et seule la fabrique qui la consomme a une raison de l'écrire.

Tout futur secret — clé de session, jeton FCM — se déclare avec cet alias. **Une règle ajoutée ici
ne doit jamais rejeter sur le contenu** : pydantic recopie l'entrée *brute* dans le ``input_value``
de sa ``ValidationError``, avant l'emballage. Refuser le blanc est sûr — la valeur imprimée est
alors du blanc ; refuser un format ferait imprimer le secret dans la trace même que cet alias
existe pour assainir.

``hide_input_in_errors`` (voir ``Settings.model_config``) retire cette entrée du **message**, et
:func:`_describe` la retire de ``errors()`` sur le chemin de démarrage — mais la règle ci-dessus
reste la bonne : ni l'une ni l'autre ne couvre le ``msg``, que pydantic compose à partir du texte
du ``ValueError`` levé dans le validateur. Un validateur qui rejette sur le contenu fuit par là,
quelles que soient les exclusions.

**Le DSN Sentry fait exception et n'utilise pas cet alias** : celui-ci refuse le blanc, alors
qu'une valeur vide y est un état légitime — Sentry désactivé. Voir ``OptionalSecret``.
"""


def _none_if_blank(value: object) -> object:
    """Ramène une valeur blanche à ``None``, et ne rejette jamais rien.

    Mesuré au triage : sans ce validateur, ``SENTRY_DSN=`` dans un ``.env`` donne
    ``SecretStr('')`` — une valeur *présente* et fausse. La branche « désactivé » ne se
    déclencherait alors jamais, ni avec le ``.env.example``, ni en CI, et le SDK recevrait un DSN
    vide au lieu de ne pas être initialisé du tout.

    ``before`` et non ``after`` : il doit voir la chaîne brute, avant l'emballage ``SecretStr``.
    Il ne lève jamais, donc il n'a aucune valeur à imprimer — la règle de ``Secret`` sur les
    validateurs qui rejettent sur le contenu ne s'applique pas à lui.

    Args:
        value: la valeur brute lue dans l'environnement, ou ``None`` si la variable est absente.

    Returns:
        ``None`` pour une absence ou une chaîne blanche, la valeur inchangée sinon.
    """
    if isinstance(value, str) and not value.strip():
        return None
    return value


OptionalSecret = Annotated[SecretStr | None, BeforeValidator(_none_if_blank)]
"""Un secret **masqué comme les autres, mais dont l'absence est une décision, pas un trou.**

Un seul réglage le porte aujourd'hui, et c'est délibéré : le DSN Sentry, où « vide » veut dire
« ne pas initialiser Sentry ». Partout ailleurs, une variable manquante est une configuration
trouée et doit faire échouer le démarrage — c'est ``Secret`` qu'il faut, pas celui-ci.
"""


SampleRate = Annotated[float, Field(gt=0, le=1)]
"""Un taux d'échantillonnage, dans ``]0, 1]`` — les deux bornes pour des raisons opposées.

Zéro ne veut pas dire « moins d'événements », il veut dire **aucun** : un Sentry configuré,
facturé, et muet — la panne la plus coûteuse d'un outil d'observabilité, puisqu'elle ne se
constate que le jour où l'on cherche une erreur qui n'a jamais été envoyée. Au-dessus de 1, la
valeur n'a pas de sens : mesuré, le SDK ne l'écrête pas, il la **retient telle quelle** et se
comporte comme à 1 — donc un ``1.5`` posé pour « envoyer plus » resterait sans effet et sans
signal. La borne le dit au démarrage, en nommant le champ.
"""


Threshold = Annotated[int, Field(ge=1)]
"""Un réglage entier dont zéro n'est pas une valeur.

Le type de toute borne de limitation : un quota de zéro requête, ou une fenêtre de zéro seconde,
ne limite pas, il ferme. Et celui de tout **numéro de build** : la numérotation commence à 1, si
bien qu'un seuil de zéro ne désigne aucune version publiable. Dans les deux cas c'est une
configuration qu'on ne peut avoir voulue, et la refuser au démarrage évite de la découvrir en
production — une requête rejetée à la fois, ou une flotte entière renvoyée au magasin. La borne
est ici et non au point d'usage : un réglage impossible ne doit pas exister, plutôt que d'être
rattrapé à chaque lecture.
"""


class Settings(BaseSettings):
    """Configuration de l'api, validée une fois pour toutes au démarrage.

    Seule porte d'entrée de la configuration : **rien** ne lit ``os.environ`` ailleurs. La classe
    ne déclare aucun ``env_file`` — le cadrage §13.9 règle 5 interdit tout fichier propre à une
    instance, pour qu'ajouter un serveur ne demande que des variables d'environnement. Le ``.env``
    du poste est chargé en amont, par le justfile en local et par Compose dans les conteneurs.

    **Un seul champ est facultatif**, ``sentry_dsn``, et c'est une décision qui se lit : absent, il
    veut dire « Sentry désactivé ». Tous les autres sont requis et refusent le vide — le blanc pour
    les chaînes, zéro pour les seuils et pour le taux d'échantillonnage : construire ``Settings``
    sans l'une de ces variables, ou avec une variable posée mais sans contenu utile, lève une
    ``pydantic.ValidationError``. Cet échec est voulu bruyant et immédiat — une api qui démarre
    avec une configuration trouée échoue plus tard, plus loin, et sur une erreur moins lisible.

    Les champs sensibles sont des ``Secret`` : afficher les réglages ne révèle aucun mot de passe.

    Attributs :
        database_url: DSN PostgreSQL au format SQLAlchemy async (``postgresql+asyncpg://…``).
            Sensible : il porte le mot de passe de la base.
        rate_limit_ip_requests: requêtes autorisées par adresse IP et par fenêtre.
        rate_limit_ip_window_seconds: durée de cette fenêtre, en secondes.
        client_build_min: numéro de build en deçà duquel l'application mobile est refusée —
            elle affiche un écran bloquant vers le magasin (cadrage §14.1, spec UX §11.2).
        client_build_recommended: numéro de build en deçà duquel une mise à jour est
            *suggérée*, par un bandeau que le joueur peut fermer. Jamais inférieur à
            ``client_build_min`` — voir :meth:`_reject_min_above_recommended`.
        sentry_dsn: le point de collecte Sentry. **Le seul réglage facultatif** : absent ou vide,
            Sentry n'est pas initialisé du tout. Sensible — l'URL porte la clé du projet.
        sentry_sample_rate: la part des événements réellement envoyés, dans ``]0, 1]``. Requis,
            et sans défaut : le §13.11 en fait un garde-fou de coût, donc une valeur qu'on choisit
            par environnement plutôt qu'une qu'on subit.

    Exemple :
        >>> Settings()  # doctest: +SKIP
        Settings(database_url=SecretStr('**********'), rate_limit_ip_requests=600,
                 rate_limit_ip_window_seconds=60, client_build_min=1,
                 client_build_recommended=1, sentry_dsn=None, sentry_sample_rate=1.0)
    """

    model_config = SettingsConfigDict(hide_input_in_errors=True)
    """Aucune ``ValidationError`` de cette classe ne montre la valeur qui l'a provoquée.

    Sans ce réglage, pydantic recopie l'entrée fautive dans le message : la valeur du champ pour
    un validateur de champ, et le **dictionnaire entier** pour un validateur de modèle — donc les
    secrets, avant tout emballage en ``SecretStr``, dont le masquage n'a alors pas encore de prise.
    Mesuré : `str(e)` laissait passer `{'database_url': 'p://s3c…`.

    Ce que la troncature de pydantic cachait, elle ne le cachait que par coïncidence — la longueur
    des valeurs du projet et celle du nom de champ qui les précède. Deux coïncidences qu'un champ
    renommé ou réordonné défait sans un mot.

    Le message reste parfaitement diagnostiquable : pydantic **nomme le champ** en cause, ce qui
    est tout ce dont a besoin la personne qui répare un ``.env``. Ce qu'on retire est la valeur,
    qu'elle connaît déjà.

    **Ne couvre pas** ``ValidationError.errors()`` ni ``json(include_input=True)``, qui portent
    toujours l'entrée brute. Le seul appelant du dépôt est :func:`_describe`, qui les ferme de son
    côté par ``include_input=False`` — les deux protections sont indépendantes et se recouvrent
    volontairement : celle-ci ferme le **message** de toute ``ValidationError``, où qu'elle soit
    levée, y compris hors du chemin de démarrage ; celle de :func:`load_settings` ferme le chemin
    de démarrage, où l'exception atteint les journaux du conteneur. Aucune ne rend l'autre
    superflue.
    """

    database_url: Secret
    rate_limit_ip_requests: Threshold
    rate_limit_ip_window_seconds: Threshold
    client_build_min: Threshold
    client_build_recommended: Threshold
    sentry_dsn: OptionalSecret = None
    sentry_sample_rate: SampleRate

    @model_validator(mode="after")
    def _reject_min_above_recommended(self) -> Self:
        """Refuse un plancher de version au-dessus de la version recommandée.

        Chacun des deux seuils est valide pris seul ; c'est leur **ordre** qui ne l'est pas, d'où
        un validateur de modèle et non de champ. La configuration fautive renverrait au magasin
        une flotte entière pour une mise à jour que le serveur ne présente que comme suggérée —
        un incident qui ne se voit pas côté serveur, puisque la route répond 200.

        Les deux seuils **égaux** passent : c'est l'état nominal, où la version publiée est à la
        fois le plancher et la cible.

        Le message ne cite que les noms des variables d'environnement. Ce qui l'y garantit n'est
        pas le masquage de ``SecretStr`` — un validateur de modèle voit le dictionnaire brut,
        avant tout emballage — mais ``hide_input_in_errors`` du ``model_config``, et un test
        l'éprouve sur une valeur assez courte pour survivre à la troncature de pydantic.

        Returns:
            Les réglages inchangés — un validateur ``after`` rend le modèle, il ne le remplace pas.

        Raises:
            ValueError: si ``client_build_min`` dépasse ``client_build_recommended``. pydantic
                l'emballe en ``ValidationError``, comme tout refus de validation.
        """
        if self.client_build_min > self.client_build_recommended:
            raise ValueError(
                "CLIENT_BUILD_MIN doit être inférieur ou égal à CLIENT_BUILD_RECOMMENDED : "
                "un build refusé ne peut pas être seulement recommandé"
            )
        return self


class ConfigurationError(RuntimeError):
    """Un démarrage refusé, décrit sans jamais citer la valeur qui l'a fait refuser.

    Distincte de la ``ValidationError`` de pydantic, qui en est la *cause* : celle-là recopie
    l'entrée brute dans chacune de ses erreurs et dans son texte, celle-ci ne porte que le nom du
    champ et la nature du défaut. C'est le type qu'un point d'entrée laisse remonter jusqu'à
    l'arrêt du processus — donc le seul dont le texte atteigne les journaux du conteneur.
    """


def _describe(invalid: ValidationError) -> str:
    """Réduit une erreur de validation à ce qu'on a le droit d'écrire : où, et quoi.

    Ce rendu ne lit que ``loc`` et ``msg``. Les trois exclusions portent donc sur des champs qu'il
    n'ouvre pas : elles ferment la fuite **à la source**, pour que le jour où ce rendu s'enrichira
    d'un champ, il ne puisse pas se servir dans ce qu'on a interdit. ``include_input`` retire
    l'entrée brute — un secret y figure en clair, l'emballage ``SecretStr`` n'ayant pas encore eu
    lieu quand pydantic la recopie ; ``include_url`` retire un lien de documentation, sans valeur
    ici ; ``include_context`` retire l'exception d'origine.

    **Ce qu'elles ne ferment pas**, et qu'il ne faut pas se croire protégé d'avoir : ``msg`` porte
    lui aussi le texte de l'exception d'origine — pydantic rend ``"Value error, <message>"`` pour
    un ``ValueError`` levé dans un validateur. Un validateur dont le message citerait la valeur
    refusée fuirait par ``msg``, exclusions ou non. Ce qui l'interdit est ailleurs : la docstring
    de ``Secret`` proscrit tout validateur qui rejette sur le *contenu*. Vérifié — mesuré en
    retirant chacune des trois exclusions : la suite reste verte, elles sont une ceinture, pas la
    bretelle. La bretelle est le ``from None`` de l'appelant, qu'un test fait rougir.

    Args:
        invalid: l'erreur levée par la construction des réglages.

    Returns:
        Un fragment ``champ: nature du défaut`` par champ fautif, séparés par des points-virgules.
        Un champ imbriqué est rendu pointé, comme pydantic le nomme. Une erreur de **modèle** — la
        faute porte sur une combinaison de champs, et ``loc`` est alors vide — se réduit à sa
        nature, sans le séparateur qui n'introduirait plus rien.
    """
    fragments = []
    for error in invalid.errors(include_input=False, include_url=False, include_context=False):
        champ = ".".join(str(part) for part in error["loc"])
        # `loc` est **vide** pour une erreur de modèle : la faute porte sur une combinaison de
        # champs, pas sur l'un d'eux. Le fragment se réduit alors à sa nature, sans le
        # séparateur qui n'introduirait plus rien — le validateur de paire nomme lui-même les
        # variables en cause dans son message.
        fragments.append(f"{champ}: {error['msg']}" if champ else error["msg"])
    return "; ".join(fragments)


def load_settings() -> Settings:
    """Lit les réglages, ou refuse de démarrer sans écrire nulle part la valeur fautive.

    La porte d'entrée de la configuration pour les **trois** hôtes du paquet — l'api, le worker et
    l'environnement des migrations. ``Settings()`` reste utilisable et inchangé : c'est lui que les
    tests de validation éprouvent, et c'est sa ``ValidationError`` que ce chargeur traduit.

    Le chemin qu'il protège n'a aucun autre filet : à ce moment du démarrage, Sentry n'est pas
    initialisé — il lit son propre DSN dans ces réglages — donc aucun assainissement d'événement
    ne s'applique. ``from None`` n'est pas une commodité d'écriture : sans lui, l'interpréteur
    imprimerait la trace de la cause au-dessus de la nôtre, et cette trace-là porte l'entrée brute
    — soit exactement ce que la traduction vient de retirer.

    Returns:
        Les réglages validés.

    Raises:
        ConfigurationError: si l'environnement décrit une configuration que ``Settings`` refuse.
            Le message nomme chaque champ fautif et la nature de son défaut, jamais sa valeur.
    """
    try:
        return Settings()
    except ValidationError as invalid:
        raise ConfigurationError(f"Configuration invalide — {_describe(invalid)}") from None
