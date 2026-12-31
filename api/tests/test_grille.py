"""La grille : la tuile d'une position, ses cellules parentes, son écriture et la distance."""

import math
import re

import h3.api.basic_int as h3
import pytest
from conftest import RACINE

from arpendo_api.domains.territoire.grid import cell_at, cell_to_hex, distance_m, parent_cells

TUILE_DE_LA_REPUBLIQUE = 0x8A1FB4662B17FFF

POSITIONS_PUBLIQUES = re.findall(
    r'PositionPublique\("(.+?)", (-?[\d.]+), (-?[\d.]+), "([0-9a-f]+)"\)',
    (
        RACINE
        / "client/Assets/Plugins/Android/Capture.androidlib/src/testCommun/kotlin"
        / "com/arpendo/capture/PositionsPubliques.kt"
    ).read_text(encoding="utf-8"),
)
"""Les positions dont `:capture` éprouve la tuile : téléphone et serveur ont la même grille."""


def test_les_positions_publiques_de_capture_sont_toutes_lues() -> None:
    assert len(POSITIONS_PUBLIQUES) == 6


@pytest.mark.parametrize(
    ("latitude", "longitude", "tuile"),
    [position[1:] for position in POSITIONS_PUBLIQUES],
    ids=[position[0] for position in POSITIONS_PUBLIQUES],
)
def test_une_position_a_la_tuile_que_lui_donne_le_telephone(
    latitude: str, longitude: str, tuile: str
) -> None:
    assert cell_to_hex(cell_at(float(latitude), float(longitude))) == tuile


def test_les_cellules_parentes_sont_celles_des_resolutions_7_et_5() -> None:
    """Un index H3 porte sa résolution dans son deuxième chiffre hexadécimal."""
    parentes = parent_cells(TUILE_DE_LA_REPUBLIQUE)

    assert [cell_to_hex(parente) for parente in parentes] == ["871fb4662ffffff", "851fb467fffffff"]


def test_l_ecriture_d_une_tuile_est_celle_de_h3() -> None:
    """Sur tout le globe : l'enfant central, en résolution 10, de chacune des 122 cellules mères."""
    tuiles = [h3.cell_to_center_child(mere, 10) for mere in h3.get_res0_cells()]

    assert len(tuiles) == 122
    assert [cell_to_hex(tuile) for tuile in tuiles] == [h3.int_to_str(tuile) for tuile in tuiles]


def test_un_degre_de_latitude_fait_111_km() -> None:
    assert distance_m((48.0, 2.0), (49.0, 2.0)) == pytest.approx(111_195, abs=1)


def test_la_distance_traverse_l_antimeridien() -> None:
    assert distance_m((0.0, 179.9995), (0.0, -179.9995)) == pytest.approx(111.2, abs=0.1)


@pytest.mark.parametrize("coordonnee", [math.nan, math.inf, -math.inf])
@pytest.mark.parametrize("place", ["latitude", "longitude"])
def test_une_coordonnee_qui_n_est_pas_un_nombre_fini_est_refusee(
    place: str, coordonnee: float
) -> None:
    with pytest.raises(ValueError):
        cell_at(**{"latitude": 0.0, "longitude": 0.0, place: coordonnee})
