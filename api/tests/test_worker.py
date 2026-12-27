"""Le worker : ce qu'il déroule, et comment il s'arrête."""

import asyncio
import logging
import os
import signal
from collections.abc import Callable
from pathlib import Path
from types import FrameType
from typing import cast

import pytest
from conftest import MoteurEspion
from sqlalchemy import text
from sqlalchemy.exc import ArgumentError

from arpendo_api import worker
from arpendo_api.core.resources import Resources
from arpendo_api.core.settings import Settings
from arpendo_api.worker import TASKS, run, stop_on_sigterm
from arpendo_api.worker import __main__ as point_d_entree

RESSOURCES_INUTILISEES = cast(Resources, None)
"""Ce que reçoit une tâche qui n'a besoin de rien.

Le battement n'écrit qu'un fichier : lui ouvrir un moteur pour l'éprouver donnerait à croire qu'il
en dépend.
"""

INTERVALLE_TRES_LONG = 3600.0
"""Un intervalle qu'aucun test ne peut se permettre d'attendre.

C'est ce qui rend observable la promesse de `_repeat` : l'attente entre deux tours porte sur
l'événement d'arrêt, pas sur le temps. Avec un `sleep`, le test expirerait.
"""

DELAI = 5.0
"""Secondes accordées à un `run` qu'on attend arrêté.

Un worker qui ne s'arrête pas attendrait indéfiniment, et une suite qui pend ne dit pas ce qui
manque. Très au-dessus du coût réel d'un tour de boucle sur des intervalles de test.
"""


async def test_run_passe_les_ressources_ouvertes_a_la_tache_qu_il_deroule() -> None:
    """Une tâche reçoit de quoi travailler — les mêmes ressources que l'api, ouvertes par `run`.

    Elle pose elle-même l'événement d'arrêt : c'est le seul moyen d'observer *un* tour de boucle
    sans temporisation, et donc sans dépendre de la vitesse de la machine. Elle se sert de ce
    qu'elle reçoit pendant son tour, tant que `run` le tient ouvert : un aller-retour prouve que
    les ressources servent, pas seulement qu'elles existent.
    """
    arret = asyncio.Event()
    lues: list[object] = []

    async def lire(ressources: Resources) -> None:
        async with ressources.sessionmaker() as session:
            lues.append(await session.scalar(text("SELECT 1")))
        arret.set()

    async with asyncio.timeout(DELAI):
        await run({"lire": (0.01, lire)}, arret)

    assert lues == [1]


async def test_une_tache_qui_leve_ne_fait_tomber_ni_sa_boucle_ni_les_autres(
    caplog: pytest.LogCaptureFixture,
) -> None:
    """Une purge qui échoue sur un hoquet de la base ne doit priver personne des autres tâches.

    C'est la règle du serveur : plusieurs joueurs en dépendent, et l'échec d'un tour est un
    incident local, pas une raison d'arrêter le worker. La tâche fautive reprend au tour
    suivant, les autres n'en savent rien.

    L'erreur n'est pas pour autant avalée — elle part sur le journal de la stdlib, que
    `configure_logging` rend en JSON depuis le point d'entrée du worker. Ce point est **assuré par
    une assertion** et non par une intention : la garde supprime l'échec du plan de contrôle, donc
    cette trace est la seule chose qui reste. Mesuré —
    un `except Exception: pass` laisserait tout le reste de ce test au vert, et une tâche
    définitivement cassée boucherait alors dans le vide en silence. La trace **nomme la tâche** :
    avec plusieurs tâches réelles, un message identique pour toutes obligerait à lire la pile.
    """
    arret = asyncio.Event()
    tours: list[str] = []

    async def qui_leve(_: Resources) -> None:
        tours.append("échec")
        raise RuntimeError("hoquet de la base")

    async def survivante(_: Resources) -> None:
        tours.append("ok")
        if tours.count("ok") == 3:
            arret.set()

    with caplog.at_level(logging.ERROR):
        async with asyncio.timeout(DELAI):
            await run({"qui_leve": (0.001, qui_leve), "survivante": (0.001, survivante)}, arret)

    assert tours.count("ok") == 3
    assert tours.count("échec") >= 3
    echecs = [trace for trace in caplog.records if trace.exc_info]
    assert echecs, "l'échec du tour n'a laissé aucune trace"
    assert "qui_leve" in echecs[0].getMessage()


async def test_une_tache_est_repetee_jusqu_a_l_arret(settings: Settings) -> None:
    """« Périodique » est ce que cette boucle promet — encore faut-il l'observer.

    Sans ce test, un `_repeat` qui exécuterait la tâche **une seule fois** puis rendrait la main
    passerait tous les autres au vert : ils posent tous l'événement d'arrêt dès le premier appel.

    L'arrêt vient du compteur et non d'une temporisation : le test dure ce que durent trois tours,
    pas une durée choisie d'avance.

    Les réglages sont passés explicitement, comme une application de test les passe à `create_app` :
    c'est ce qui permet d'éprouver le worker contre un environnement décrit plutôt que contre celui
    de la machine.
    """
    arret = asyncio.Event()
    tours = 0

    async def compter(_: Resources) -> None:
        nonlocal tours
        tours += 1
        if tours == 3:
            arret.set()

    async with asyncio.timeout(DELAI):
        await run({"compter": (0.001, compter)}, arret, settings)

    assert tours == 3


async def test_run_libere_les_ressources_avant_de_rendre_la_main(
    moteur_espion: MoteurEspion,
) -> None:
    """Un worker qui rend la main sans fermer ses connexions les laisserait ouvertes côté serveur.

    La table est vide et l'arrêt déjà posé : ce test n'observe pas un arrêt, il observe que le
    chemin de sortie libère — c'est délibérément le cas le plus dépouillé.

    La libération ne se voit pas de l'extérieur — `AsyncEngine.dispose` ne laisse aucune trace —
    d'où la doublure, qui est celle du démarrage de l'api : les deux hôtes ouvrent et libèrent par
    le même chemin, donc le même espion les observe.
    """
    arret = asyncio.Event()
    arret.set()

    async with asyncio.timeout(DELAI):
        await run({}, arret)

    assert moteur_espion.libere


async def test_le_battement_cree_le_fichier_puis_en_rafraichit_la_date(
    tmp_path: Path, monkeypatch: pytest.MonkeyPatch
) -> None:
    """Le healthcheck du conteneur ne lit rien d'autre que l'âge de ce fichier.

    Les deux moitiés comptent : le créer prouve que le worker a démarré, en **rafraîchir la date**
    prouve qu'il tourne encore. Un battement qui ne ferait que créer laisserait un conteneur mort
    passer pour vivant jusqu'à ce que quelqu'un regarde.

    La date est reculée à la main plutôt qu'attendue : deux `touch` consécutifs peuvent tomber dans
    la même graduation d'horloge, et le test deviendrait alors une loterie.
    """
    fichier = tmp_path / "battement"
    monkeypatch.setattr(worker, "HEARTBEAT", fichier)
    _, battre = TASKS["battement"]

    await battre(RESSOURCES_INUTILISEES)
    assert fichier.exists()

    os.utime(fichier, (0, 0))
    await battre(RESSOURCES_INUTILISEES)

    assert fichier.stat().st_mtime > 0


async def test_le_gestionnaire_de_sigterm_pose_l_evenement_d_arret(
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    """Le câblage s'éprouve **sans envoyer de signal** : on appelle le gestionnaire qu'il a posé.

    Envoyer un vrai SIGTERM sous pytest tuerait la suite ou dépendrait de la plateforme. Ce qu'on
    veut vérifier n'est de toute façon pas que le système délivre les signaux, mais que *notre*
    gestionnaire pose l'événement.

    Les deux assertions qui encadrent le `sleep(0)` sont ce qui éprouve le **passage par la
    boucle** : `call_soon_threadsafe` dépose le réveil au lieu de l'exécuter sur place, donc
    l'événement n'est pas encore posé au retour du gestionnaire. Un `stop.set()` appelé
    directement — le raccourci qu'un gestionnaire de signal n'a pas le droit de prendre — le
    poserait immédiatement, et la première assertion tomberait.
    """
    poses: dict[int, Callable[[int, FrameType | None], object]] = {}
    monkeypatch.setattr(
        signal, "signal", lambda numero, gestionnaire: poses.setdefault(numero, gestionnaire)
    )

    arret = stop_on_sigterm()
    assert not arret.is_set()

    poses[signal.SIGTERM](signal.SIGTERM, None)
    assert not arret.is_set()

    await asyncio.sleep(0)

    assert arret.is_set()


async def test_les_taches_tournent_de_front_et_non_l_une_apres_l_autre() -> None:
    """Une tâche lente n'en retarde aucune autre — c'est ce que la table promet, ici éprouvé.

    Le montage est un interblocage volontaire : la première tâche attend un événement que seule la
    seconde pose. Déroulées l'une après l'autre, elles ne finiraient jamais et le délai rougirait ;
    de front, la seconde libère la première.
    """
    arret = asyncio.Event()
    debloquee = asyncio.Event()

    async def bloquante(_: Resources) -> None:
        await debloquee.wait()
        arret.set()

    async def liberatrice(_: Resources) -> None:
        debloquee.set()

    async with asyncio.timeout(DELAI):
        await run({"bloquante": (0.001, bloquante), "liberatrice": (0.001, liberatrice)}, arret)

    assert debloquee.is_set()


async def test_l_attente_entre_deux_tours_cede_immediatement_a_l_arret() -> None:
    """`docker compose stop` ne doit pas attendre le prochain réveil d'une tâche horaire.

    L'intervalle est d'une heure : si l'attente portait sur le temps plutôt que sur l'événement,
    ce test expirerait au bout de cinq secondes au lieu de rendre la main aussitôt.
    """
    arret = asyncio.Event()
    premier_tour = asyncio.Event()

    async def tache(_: Resources) -> None:
        premier_tour.set()

    async def poser_l_arret_apres_le_premier_tour() -> None:
        await premier_tour.wait()
        arret.set()

    async with asyncio.timeout(DELAI):
        async with asyncio.TaskGroup() as groupe:
            groupe.create_task(run({"lente": (INTERVALLE_TRES_LONG, tache)}, arret))
            groupe.create_task(poser_l_arret_apres_le_premier_tour())

    assert premier_tour.is_set()


@pytest.mark.parametrize("settings", [{"database_url": "pas-une-url"}], indirect=True)
async def test_run_ouvre_les_reglages_qu_on_lui_donne(settings: Settings) -> None:
    """Le paramètre `settings` n'a de valeur que si `run` s'en sert vraiment.

    L'environnement décrit ici est **invalide** : un DSN que SQLAlchemy refuse d'analyser à la
    création du moteur. Un `run` qui lirait l'environnement de la machine au lieu du paramètre
    démarrerait sans broncher, et ce test rougirait.
    """
    with pytest.raises(ArgumentError):
        await run({}, asyncio.Event(), settings)


async def test_le_point_d_entree_lit_les_reglages_puis_ouvre_les_journaux_puis_deroule(
    monkeypatch: pytest.MonkeyPatch, settings: Settings
) -> None:
    """Le conteneur worker fait trois choses avant sa première tâche, et l'ordre porte un sens.

    Les réglages d'abord — tout en dépend, et un démarrage refusé doit échouer avant que quoi que
    ce soit d'autre n'existe. Les journaux ensuite, pour que le premier tour ait déjà où écrire.
    Sans ce test, retirer purement `configure_logging()` du point d'entrée laisse la suite entière
    au vert (mesuré) : le worker partirait sans journaux JSON, alors que c'est précisément le
    processus dont cette issue existe pour formater les échecs de tâche.

    **Les cinq** symboles sont substitués dans l'espace de noms du point d'entrée, où ils ont été
    importés : c'est le câblage qu'on éprouve, pas ce que chacun fait — chacun a ses propres tests.
    `configure_sentry` en fait partie **parce qu'il rend la main aussitôt quand aucun DSN n'est
    configuré** — ce qui est le cas de la suite : le laisser réel ferait passer ce test sans rien
    prouver de son appel.
    Les trois arguments de `run` sont vérifiés, `stop_on_sigterm` compris : mesuré, sans son
    assertion, un point d'entrée qui passerait un `asyncio.Event()` nu — donc un worker qui ne
    s'arrêterait **jamais** sur `docker compose stop` — laissait ce test au vert.

    Substituer `stop_on_sigterm` sert aussi à ne rien poser sur le processus : le vrai appelle
    `signal.signal`, dont l'effet est global et n'est pas défait à la fin du test. Les tests d'arrêt
    plus haut dans ce fichier prennent la même précaution, pour la même raison.
    """
    appels: list[str] = []
    recus: dict[str, object] = {}
    arret_attendu = asyncio.Event()

    def reglages_espion() -> Settings:
        appels.append("réglages")
        return settings

    async def run_espion(taches: object, arret: object, reglages: object) -> None:
        appels.append("run")
        recus["taches"], recus["arret"], recus["reglages"] = taches, arret, reglages

    monkeypatch.setattr(point_d_entree, "load_settings", reglages_espion)
    monkeypatch.setattr(point_d_entree, "configure_logging", lambda: appels.append("journaux"))
    monkeypatch.setattr(point_d_entree, "configure_sentry", lambda _: appels.append("sentry"))
    monkeypatch.setattr(point_d_entree, "stop_on_sigterm", lambda: arret_attendu)
    monkeypatch.setattr(point_d_entree, "run", run_espion)

    await point_d_entree._main()

    assert appels == ["réglages", "journaux", "sentry", "run"]
    assert recus["taches"] is TASKS
    assert recus["arret"] is arret_attendu
    assert recus["reglages"] is settings
    assert signal.getsignal(signal.SIGTERM) is signal.SIG_DFL
