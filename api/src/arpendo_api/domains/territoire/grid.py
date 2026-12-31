"""La grille de tuiles, H3 en résolution 10 (cadrage §4.1) : le seul module qui importe ``h3``.

``h3`` refuse une coordonnée infinie ou NaN (``ValueError``), mais replie sur le globe une latitude
ou une longitude hors bornes : à l'appelant de les borner.
"""

import h3.api.basic_int as h3

_TILE_RESOLUTION = 10


def cell_at(latitude: float, longitude: float) -> int:
    """La tuile qui contient ce point, en degrés."""
    cell: int = h3.latlng_to_cell(latitude, longitude, _TILE_RESOLUTION)
    return cell


def parent_cells(cell: int) -> tuple[int, int]:
    """Les cellules parentes d'une tuile, de résolutions 7 et 5 (cadrage §13.6)."""
    return h3.cell_to_parent(cell, 7), h3.cell_to_parent(cell, 5)


def cell_to_hex(cell: int) -> str:
    """L'index en hexadécimal, sans préfixe : sa forme d'échange.

    Le texte de ``h3.int_to_str``, que Python écrit deux fois plus vite.
    """
    return f"{cell:x}"


def distance_m(start: tuple[float, float], end: tuple[float, float]) -> float:
    """La distance à vol d'oiseau, en mètres, entre deux points (latitude, longitude)."""
    distance: float = h3.great_circle_distance(start, end, unit="m")
    return distance
