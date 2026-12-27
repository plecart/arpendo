"""Les règles de capture (cadrage §4.1 à §4.3 ; décisions 4 à 7 et 13 de #226), contre la table
partagée avec le client."""

import copy
import uuid
from datetime import UTC, datetime, timedelta
from typing import Any

import pytest
from conftest import table_de_contrat

from arpendo_api.domains.territoire import rules
from arpendo_api.domains.territoire.grid import cell_at, cell_to_hex
from arpendo_api.domains.territoire.rules import OwnedTile, Position, Replay, State, replay, score

CAS: list[dict[str, Any]] = table_de_contrat("regles-de-capture.json")["cas"]
"""La table de cas, que `dotnet test` lira avec #231 ; `rules.py` garde ses propres valeurs."""

CAS_DE_CAPTURE = 53
"""Le nombre de cas de la table, épinglé : sans lui, un cas retiré passerait sans un mot."""

ORIGINE = datetime(2026, 12, 27, 10, 0, tzinfo=UTC)


def par_cas(cas: list[dict[str, Any]]) -> pytest.MarkDecorator:
    return pytest.mark.parametrize("cas", cas, ids=[un_cas["nom"] for un_cas in cas])


def heure(secondes: int) -> datetime:
    return ORIGINE + timedelta(seconds=secondes)


def joueur(nom: str) -> uuid.UUID:
    return uuid.uuid5(uuid.NAMESPACE_OID, nom)


def position(ligne: dict[str, Any]) -> Position:
    return Position(
        at=heure(ligne["heure"]),
        cell=int(ligne["tuile"], 16),
        latitude=ligne["latitude"],
        longitude=ligne["longitude"],
        accuracy=ligne["marge"],
        is_mock=ligne["simulee"],
    )


def positions(cas: dict[str, Any]) -> list[Position]:
    return [position(ligne) for ligne in cas["entree"]["positions"]]


def etat(cas: dict[str, Any]) -> State:
    entree = cas["entree"]
    return State(
        player=joueur("moi"),
        tiles={
            int(tuile["tuile"], 16): OwnedTile(
                owner=joueur(tuile["proprietaire"]),
                owner_active=not tuile["parti"],
                captured_at=heure(tuile["heure"]),
            )
            for tuile in entree["tuiles"]
        },
        last_steals={joueur(nom): heure(vol) for nom, vol in entree["derniers_vols"].items()},
        trail=[position(ligne) for ligne in entree["precedentes"]],
        steal_cooldown=timedelta(seconds=entree["verrou"]),
        max_accuracy=entree["marge_max"],
    )


def sortie(rejeu: Replay) -> dict[str, Any]:
    """Le rejeu sous la forme de la table, les victimes par leur identifiant."""
    return {
        "captures": [
            (cell_to_hex(capture.cell), capture.captured_at, capture.victim)
            for capture in rejeu.captures
        ],
        "trop_rapide": rejeu.too_fast,
    }


def sortie_attendue(cas: dict[str, Any]) -> dict[str, Any]:
    return {
        "captures": [
            (
                capture["tuile"],
                heure(capture["heure"]),
                None if capture["victime"] is None else joueur(capture["victime"]),
            )
            for capture in cas["sortie"]["captures"]
        ],
        "trop_rapide": cas["sortie"]["trop_rapide"],
    }


def cas_nomme(nom: str) -> dict[str, Any]:
    (trouve,) = [cas for cas in CAS if cas["nom"] == nom]
    return trouve


# ─── La table ─────────────────────────────────────────────────────────────────


def test_la_table_porte_ses_cas_sous_des_noms_uniques() -> None:
    noms = [cas["nom"] for cas in CAS]

    assert len(noms) == CAS_DE_CAPTURE
    assert len(set(noms)) == len(noms), "un nom de cas identifie un test : il est unique"


@par_cas(CAS)
def test_la_tuile_ecrite_est_celle_des_coordonnees(cas: dict[str, Any]) -> None:
    ecrites = [*cas["entree"]["precedentes"], *cas["entree"]["positions"]]

    assert [ligne["tuile"] for ligne in ecrites] == [
        cell_to_hex(cell_at(ligne["latitude"], ligne["longitude"])) for ligne in ecrites
    ]


@par_cas(CAS)
def test_le_rejeu_rend_la_sortie_de_chaque_cas(cas: dict[str, Any]) -> None:
    assert sortie(replay(positions(cas), etat(cas))) == sortie_attendue(cas)


def rejeu_sur_place(cas: dict[str, Any]) -> Replay:
    """Le rejeu du cas, chaque position gardant sa tuile mais toutes aux mêmes coordonnées : la
    vitesse est toujours nulle, comme pour un code qui l'ignore."""

    def sur_place(position: Position) -> Position:
        return position._replace(latitude=0.0, longitude=0.0)

    depart = etat(cas)
    return replay(
        [sur_place(position) for position in positions(cas)],
        depart._replace(trail=[sur_place(position) for position in depart.trail]),
    )


@par_cas([cas for cas in CAS if not cas["vitesse"]])
def test_un_cas_hors_vitesse_a_la_meme_sortie_pour_qui_ignore_la_vitesse(
    cas: dict[str, Any],
) -> None:
    assert sortie(rejeu_sur_place(cas)) == sortie_attendue(cas)


def test_un_rejeu_sur_place_ignore_bien_la_vitesse() -> None:
    """Témoin du test précédent : sur place, aucun excès de la table ne reste."""
    exces = [cas for cas in CAS if cas["sortie"]["trop_rapide"]]

    assert exces
    assert not any(rejeu_sur_place(cas).too_fast for cas in exces)


# ─── Ce que la table ne dit pas ───────────────────────────────────────────────


@par_cas(CAS)
def test_le_rejeu_ne_modifie_pas_l_etat_recu(cas: dict[str, Any]) -> None:
    recu, lot = etat(cas), positions(cas)
    avant = copy.deepcopy((recu, lot))

    replay(lot, recu)

    assert (recu, lot) == avant


ACCEPTEES = {
    "position simulée": [],
    "marge d'erreur juste au-dessus du seuil": [],
    "position antérieure à la dernière acceptée": [],
    "position au même instant que la dernière acceptée": [100],
    "positions dans le désordre": [1000, 1100],
    "tuile déjà à soi": [100],
    "écart de 30 s, trop rapide": [0, 30],
    "position imprécise qui ne sert pas d'ancre": [0, 70],
}


@pytest.mark.parametrize(("nom", "heures"), ACCEPTEES.items(), ids=ACCEPTEES)
def test_le_rejeu_rend_les_positions_acceptees_dans_l_ordre(nom: str, heures: list[int]) -> None:
    """Une position trop rapide reste acceptée ; une position écartée ne l'est pas."""
    cas = cas_nomme(nom)

    acceptees = replay(positions(cas), etat(cas)).accepted

    assert [position.at for position in acceptees] == [heure(secondes) for secondes in heures]


def test_a_25_km_h_juste_la_position_capture(monkeypatch: pytest.MonkeyPatch) -> None:
    """250 m en 36 s. La distance est imposée : celle de deux coordonnées ne tomberait juste qu'au
    gré des arrondis de la plateforme."""
    monkeypatch.setattr(rules, "distance_m", lambda *_: 250.0)
    depart, arrivee = positions(cas_nomme("écart de 30 s, trop rapide"))

    rejeu = replay([depart, arrivee._replace(at=heure(36))], etat(cas_nomme("aucune position")))

    assert len(rejeu.captures) == 2
    assert not rejeu.too_fast


def test_une_marge_d_erreur_qui_n_est_pas_un_nombre_ecarte_la_position() -> None:
    cas = cas_nomme("première position d'un joueur")
    (sans_marge,) = [position._replace(accuracy=float("nan")) for position in positions(cas)]

    assert replay([sans_marge], etat(cas)).accepted == []


@pytest.mark.parametrize(("tuiles", "points"), [(0, 0), (1, 100), (124, 12_400)])
def test_une_tuile_vaut_cent_points(tuiles: int, points: int) -> None:
    assert score(tuiles) == points
