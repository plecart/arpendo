"""Les journaux : un objet JSON par ligne, quel que soit le logger qui l'a émise."""

import io
import json
import logging
import sys
from collections.abc import Callable
from typing import Any

import pytest
import structlog
from alembic import command
from alembic.config import Config
from conftest import Lignes, reglages_surcharges

from arpendo_api.core.logs import LOST_LINE, UVICORN_LOGGERS, JsonHandler, configure_logging
from arpendo_api.core.redaction import REDACTED
from arpendo_api.core.settings import Settings


def test_une_ligne_structlog_est_un_objet_json_a_cles_stables(lignes: Lignes) -> None:
    configure_logging()

    structlog.get_logger("arpendo_api.essai").info("partie créée", hexagones=3)

    (ligne,) = lignes()
    assert ligne["event"] == "partie créée"
    assert ligne["level"] == "info"
    assert ligne["logger"] == "arpendo_api.essai"
    assert ligne["hexagones"] == 3
    assert str(ligne["timestamp"]).endswith("Z")


def test_une_ligne_de_la_stdlib_passe_par_le_meme_rendu(lignes: Lignes) -> None:
    """Le journal d'Alembic, celui du worker et le nôtre doivent être **un seul** flux.

    C'est ce qui fait parler `just migrate`, muet jusqu'ici : Alembic journalise ses « Running
    upgrade … » par la stdlib, et aucun handler ne les recueillait.
    """
    configure_logging()

    logging.getLogger("alembic.runtime.migration").info("Running upgrade -> ada3c4690df8")

    (ligne,) = lignes()
    assert ligne["event"] == "Running upgrade -> ada3c4690df8"
    assert ligne["level"] == "info"
    assert ligne["logger"] == "alembic.runtime.migration"
    assert str(ligne["timestamp"]).endswith("Z")


def test_la_configuration_reprend_les_loggers_que_uvicorn_a_deja_poses(lignes: Lignes) -> None:
    """uvicorn configure ses loggers **avant** d'appeler la fabrique d'application.

    Il leur pose ses propres handlers de texte et coupe leur propagation. Les laisser en l'état
    ferait deux formats sur la même sortie, dont un seul serait indexé par un agrégateur. Le test
    monte donc cet état de départ, sans quoi il ne prouverait rien : dans un processus de test,
    uvicorn n'a jamais tourné et ces loggers sont vierges.
    """
    for nom in UVICORN_LOGGERS:
        logger = logging.getLogger(nom)
        logger.addHandler(logging.StreamHandler(io.StringIO()))
        logger.propagate = False

    configure_logging()

    logging.getLogger("uvicorn.access").info("GET /health 200")

    (ligne,) = lignes()
    assert ligne["event"] == "GET /health 200"
    assert ligne["logger"] == "uvicorn.access"


def test_une_pile_demandee_est_rendue_sous_la_meme_cle_quelle_que_soit_l_origine(
    lignes: Lignes,
) -> None:
    """`stack_info=True` doit rendre une **pile**, et la même clé des deux côtés.

    C'est le seul endroit où les deux origines ne peuvent pas partager le même processeur :
    `StackInfoRenderer` recalcule la pile depuis sa propre frame, ce qui est juste au moment de
    l'appel et faux au moment du formatage. Sans ce test, deux régressions passent inaperçues —
    le retirer de la chaîne structlog rend `"stack_info": true` au lieu de la pile (mesuré), et
    le poser dans la `foreign_pre_chain` remplace la pile exacte de la stdlib par celle du
    handler.
    """
    configure_logging()

    structlog.get_logger("arpendo_api.essai").info("côté structlog", stack_info=True)
    logging.getLogger("arpendo_api.essai").info("côté stdlib", stack_info=True)

    piles = {ligne["event"]: ligne for ligne in lignes()}
    for evenement in ("côté structlog", "côté stdlib"):
        ligne = piles[evenement]
        assert "stack_info" not in ligne, f"{evenement} : la clé n'a pas été unifiée"
        frames = [f for f in str(ligne.get("stack", "")).splitlines() if f.startswith("  File ")]
        assert frames, f"{evenement} : aucune pile rendue"
        assert "test_logs.py" in frames[-1], (
            f"{evenement} : la pile ne s'arrête pas au point d'appel mais à « {frames[-1]} » — "
            "elle a été capturée au formatage, donc dans la plomberie du handler"
        )


def test_configurer_deux_fois_n_ajoute_pas_un_second_handler(lignes: Lignes) -> None:
    """Trois points d'entrée appellent cette fonction, et rien ne garantit qu'un seul le fera.

    Un second handler ne casserait rien de visible : il doublerait chaque ligne, ce qui se paie en
    volume d'agrégation et se découvre tard.
    """
    configure_logging()
    configure_logging()

    logging.getLogger("uvicorn.error").info("démarrage")

    assert len(lignes()) == 1


def test_la_configuration_laisse_en_place_un_handler_tiers(lignes: Lignes) -> None:
    """Mesuré : `basicConfig(force=True)` vide le handler de capture de pytest.

    Le handler d'un tiers — la capture de pytest, un agrégateur, un débogueur — est là pour une
    raison que cette fonction ne connaît pas. Elle ajoute le sien, elle ne fait pas le ménage.
    """
    tiers = logging.NullHandler()
    logging.getLogger().addHandler(tiers)

    configure_logging()

    assert tiers in logging.getLogger().handlers


def test_le_handler_d_un_tiers_ne_fait_pas_passer_la_configuration_pour_faite(
    lignes: Lignes,
) -> None:
    """Le prédicat d'idempotence doit reconnaître **notre** handler, pas un genre de handler.

    Un `ProcessorFormatter` n'appartient à personne : le SDK Sentry, un agrégateur, un tiers
    quelconque peut en poser un. Si la garde s'y fiait, `configure_logging` rendrait la main sans
    poser son `JSONRenderer`, sans reprendre les loggers d'uvicorn et sans poser le niveau — soit
    les deux formats sur la même sortie que ce module existe pour empêcher, et précisément dans
    l'environnement où l'on a le plus besoin des journaux.
    """
    imposteur = logging.NullHandler()
    imposteur.setFormatter(
        structlog.stdlib.ProcessorFormatter(processors=[structlog.dev.ConsoleRenderer()])
    )
    logging.getLogger().addHandler(imposteur)

    configure_logging()

    logging.getLogger("uvicorn.access").info("GET /health 200")

    (ligne,) = lignes()
    assert ligne["event"] == "GET /health 200"


def _notre_handler_seul() -> JsonHandler:
    """Pose le rendu JSON et retire le handler de capture de pytest, qui **lève** sur un gabarit
    fautif (`LogCaptureHandler.handleError`), avant que le nôtre ne soit appelé."""
    configure_logging()
    racine = logging.getLogger()
    (notre,) = [handler for handler in racine.handlers if isinstance(handler, JsonHandler)]
    racine.handlers[:] = [notre]
    return notre


LATITUDE, LONGITUDE = 48.858370, 2.294481

GABARITS_FAUTIFS: dict[str, tuple[str, tuple[object, ...]]] = {
    "argument-de-trop": ("position %s", (LATITUDE, LONGITUDE)),
    "argument-manquant": ("position %s %s %s", (LATITUDE, LONGITUDE)),
    "type-faux": ("position %d", (f"{LATITUDE}, {LONGITUDE}",)),
    "format-inconnu": ("position %y", (f"{LATITUDE}, {LONGITUDE}",)),
    "cle-absente": ("position %(x)s", ({"lat": LATITUDE, "lon": LONGITUDE},)),
}
"""Les façons dont un gabarit et ses arguments ne s'accordent pas."""

ORIGINES: dict[str, Callable[[], Any]] = {
    "structlog": lambda: structlog.get_logger("arpendo_api.essai"),
    "stdlib": lambda: logging.getLogger("arpendo_api.essai"),
}


@pytest.mark.parametrize("origine", ORIGINES.values(), ids=ORIGINES)
@pytest.mark.parametrize("avec_trace", [False, True], ids=["info", "exception"])
@pytest.mark.parametrize(("gabarit", "arguments"), GABARITS_FAUTIFS.values(), ids=GABARITS_FAUTIFS)
def test_un_gabarit_fautif_rend_une_ligne_sans_ses_arguments(
    lignes: Lignes,
    capsys: pytest.CaptureFixture[str],
    origine: Callable[[], Any],
    avec_trace: bool,
    gabarit: str,
    arguments: tuple[object, ...],
) -> None:
    """La stdlib écrirait sinon sur stderr une trace et « Arguments: (…) », hors de la chaîne.

    structlog ne rend jamais le gabarit : ses arguments partent sous `positional_args`, où la règle
    des positions les lit. La ligne reprise de la stdlib dit la même chose sous la même clé."""
    _notre_handler_seul()
    journal = origine()

    try:
        raise RuntimeError("lot refusé")
    except RuntimeError:
        (journal.exception if avec_trace else journal.info)(gabarit, *arguments)

    sortie, erreur = capsys.readouterr()
    assert erreur == ""
    (ligne,) = [json.loads(texte) for texte in sortie.splitlines()]
    assert ligne["event"] == gabarit
    assert REDACTED in json.dumps(ligne["positional_args"], ensure_ascii=False)
    assert ("RuntimeError: lot refusé" in ligne.get("exception", "")) is avec_trace
    assert str(LATITUDE) not in sortie
    assert str(LONGITUDE) not in sortie


def test_un_gabarit_fautif_perd_aussi_un_argument_que_la_regle_ne_reconnait_pas(
    lignes: Lignes,
) -> None:
    _notre_handler_seul()

    logging.getLogger("arpendo_api.essai").info("position", 48.8)

    (ligne,) = lignes()
    assert (ligne["event"], ligne["positional_args"]) == ("position", REDACTED)


def test_un_gabarit_fautif_laisse_l_enregistrement_intact_aux_autres_handlers(
    lignes: Lignes,
) -> None:
    enregistrement = logging.LogRecord("x", logging.INFO, "x.py", 1, "position", (LATITUDE,), None)

    _notre_handler_seul().handle(enregistrement)

    assert enregistrement.args == (LATITUDE,)


class Illisible:
    """Un objet que le rendu ne sait pas écrire, et dont l'erreur porte une position."""

    def __repr__(self) -> str:
        raise ValueError(f"illisible : {LATITUDE}, {LONGITUDE}")


def _flux_ferme() -> None:
    flux = io.StringIO()
    flux.close()
    _notre_handler_seul().setStream(flux)


def _objet_illisible() -> None:
    _notre_handler_seul()
    structlog.contextvars.bind_contextvars(objet=Illisible())


@pytest.mark.parametrize("panne", [_flux_ferme, _objet_illisible])
@pytest.mark.parametrize("arguments", [(LATITUDE, LONGITUDE), ()], ids=["fautif", "sans-argument"])
def test_une_ligne_que_rien_ne_rend_laisse_une_ligne_fixe_sur_stderr(
    lignes: Lignes,
    capsys: pytest.CaptureFixture[str],
    panne: Callable[[], None],
    arguments: tuple[object, ...],
) -> None:
    panne()

    logging.getLogger("arpendo_api.essai").info("position", *arguments)

    assert capsys.readouterr() == ("", LOST_LINE)


def test_une_ligne_perdue_sans_stderr_ne_leve_pas(
    lignes: Lignes, monkeypatch: pytest.MonkeyPatch
) -> None:
    _flux_ferme()
    monkeypatch.setattr(sys, "stderr", None)

    logging.getLogger("arpendo_api.essai").info("position", LATITUDE, LONGITUDE)


TEMOINS = {
    "database_url": "dsn-temoin-que-rien-ne-doit-imprimer",
    "sentry_dsn": "https://cle-temoin-que-rien-ne-doit-imprimer@o0.ingest.sentry.io/1",
}
"""Des secrets choisis pour être **introuvables ailleurs** dans une ligne de journal.

Les valeurs du `.env` du poste ne conviennent pas : la sienne est `arpendo`, sous-chaîne du nom du
paquet, donc présente dans le champ `logger` de chaque ligne. Le test échouerait sur une fuite
qui n'en est pas, et la vraie fuite passerait inaperçue au milieu du bruit.
"""


def test_une_exception_journalisee_sort_rendue_sans_divulguer_les_reglages(lignes: Lignes) -> None:
    """Une trace est le chemin le plus court entre un objet de configuration et un agrégateur.

    Les réglages y arrivent par la variable locale d'une frame, par un `extra`, ou — comme ici —
    parce que quelqu'un les a liés à la ligne. L'emballage `SecretStr` doit survivre au rendu
    JSON, qui sérialise par son `repr` tout objet qu'il ne sait pas convertir.
    """
    reglages: Settings = reglages_surcharges(TEMOINS)
    configure_logging()

    try:
        raise RuntimeError("connexion refusée")
    except RuntimeError:
        structlog.get_logger("arpendo_api.essai").exception("échec", reglages=reglages)

    (ligne,) = lignes()
    rendu = json.dumps(ligne)
    assert "RuntimeError: connexion refusée" in str(ligne["exception"])
    assert not [secret for secret in TEMOINS.values() if secret in rendu]


def test_l_environnement_des_migrations_ouvre_les_journaux_a_son_tour(
    lignes: Lignes, alembic_config: Config
) -> None:
    """`env.py` est le troisième point d'entrée, et le seul dont c'est la **raison d'être**.

    L'api et le worker journaliseraient de toute façon quelque chose ; Alembic, lui, était
    entièrement muet — ses « Running upgrade … » partent sur un logger qu'aucun handler ne
    recueillait, et `just migrate` ne parlait que par son code de retour.

    Le test n'appelle **pas** `configure_logging()` : c'est tout l'objet, il éprouve le *câblage*.
    Mesuré : sans l'appel dans `env.py`, la suite entière reste au vert.

    `upgrade` sur un schéma déjà à `head` n'applique aucune migration mais journalise quand même
    son ouverture de contexte — c'est ce qui rend ce test rapide et sans effet de bord.
    """
    command.upgrade(alembic_config, "head")

    emetteurs = {ligne["logger"] for ligne in lignes()}
    assert "alembic.runtime.migration" in emetteurs
