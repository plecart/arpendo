"""La datation d'une position à l'heure du serveur : la fenêtre hors ligne et l'horloge du téléphone
(cadrage §10.2 ; étude 04, §2, « Horodatage »)."""

from datetime import UTC, datetime, timedelta, timezone

import pytest

from arpendo_api.domains.territoire.rules import corrected_time

ARRIVEE = datetime(2026, 12, 27, 10, 0, tzinfo=UTC)
ENTREE = ARRIVEE - timedelta(days=1)
MICROSECONDE = timedelta(microseconds=1)
FENETRE = timedelta(minutes=5, seconds=15)
AVANCE = timedelta(seconds=2)


@pytest.mark.parametrize(
    "heure",
    [
        ARRIVEE - FENETRE,
        ARRIVEE - FENETRE + MICROSECONDE,
        ARRIVEE,
        ARRIVEE + AVANCE - MICROSECONDE,
        ARRIVEE + AVANCE,
    ],
)
def test_une_position_dans_la_fenetre_garde_son_heure(heure: datetime) -> None:
    assert corrected_time(heure, ARRIVEE, ARRIVEE, ENTREE) == heure


@pytest.mark.parametrize(
    "heure", [ARRIVEE - FENETRE - MICROSECONDE, ARRIVEE + AVANCE + MICROSECONDE]
)
def test_une_position_hors_de_la_fenetre_est_ecartee(heure: datetime) -> None:
    assert corrected_time(heure, ARRIVEE, ARRIVEE, ENTREE) is None


@pytest.mark.parametrize(
    "decalage", [timedelta(hours=1), timedelta(hours=-1)], ids=["avancé", "retardé"]
)
@pytest.mark.parametrize("age", [timedelta(0), timedelta(minutes=2), FENETRE])
def test_un_telephone_mal_a_l_heure_date_ses_positions_comme_un_autre(
    decalage: timedelta, age: timedelta
) -> None:
    envoi = ARRIVEE + decalage

    assert corrected_time(envoi - age, envoi, ARRIVEE, ENTREE) == ARRIVEE - age


def test_un_reessai_qui_refait_son_heure_d_envoi_garde_l_heure_de_la_position() -> None:
    position = ARRIVEE - timedelta(seconds=10)
    reessai = ARRIVEE + timedelta(minutes=3)

    assert corrected_time(position, ARRIVEE, ARRIVEE, ENTREE) == position
    assert corrected_time(position, reessai, reessai, ENTREE) == position


def test_la_latence_du_reseau_decale_la_position_d_autant() -> None:
    position = ARRIVEE - timedelta(seconds=10)
    latence = timedelta(seconds=1)

    assert corrected_time(position, ARRIVEE - latence, ARRIVEE, ENTREE) == position + latence


def test_une_position_compte_des_l_instant_de_l_entree_en_partie_pas_avant() -> None:
    entree = ARRIVEE - timedelta(minutes=1)

    assert corrected_time(entree, ARRIVEE, ARRIVEE, entree) == entree
    assert corrected_time(entree - MICROSECONDE, ARRIVEE, ARRIVEE, entree) is None


PREMIERE_DATE = datetime.min.replace(tzinfo=timezone(timedelta(hours=14)))
DERNIERE_DATE = datetime.max.replace(tzinfo=timezone(timedelta(hours=-12)))
"""Les deux dates extrêmes, chacune dans le fuseau qui la pousse hors du calendrier en UTC."""


@pytest.mark.parametrize(
    ("position", "envoi"),
    [
        (PREMIERE_DATE, ARRIVEE),
        (DERNIERE_DATE, ARRIVEE),
        (ARRIVEE, PREMIERE_DATE),
        (ARRIVEE, DERNIERE_DATE),
        (PREMIERE_DATE, DERNIERE_DATE),
        (DERNIERE_DATE, PREMIERE_DATE),
    ],
)
def test_une_date_extreme_est_ecartee_sans_lever(position: datetime, envoi: datetime) -> None:
    assert corrected_time(position, envoi, ARRIVEE, ENTREE) is None


def test_une_horloge_a_une_date_extreme_date_quand_meme_ses_positions() -> None:
    assert corrected_time(PREMIERE_DATE, PREMIERE_DATE, ARRIVEE, ENTREE) == ARRIVEE
    assert corrected_time(DERNIERE_DATE, DERNIERE_DATE, ARRIVEE, ENTREE) == ARRIVEE
