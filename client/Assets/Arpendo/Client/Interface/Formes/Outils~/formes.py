"""Ce que partagent les scripts de ce dossier : les constantes du signe, et l'écriture d'une forme que lit
Arpendo.Client.Interface.Forme.

Une forme, en petit-boutien : int32 sommets, int32 indices, puis les places en float32 (x, y), puis les indices
en int32, trois par triangle. Une place se compte en côtés du signe, depuis le coin haut gauche du carré de
signe-arpendo.svg : (0, 0) et (1, 1) en sont les coins, et une forme peut en déborder.
"""

from pathlib import Path

import numpy as np
import shapely

SORTIE = Path(__file__).resolve().parents[1]
DEPOT = SORTIE.parents[5]

# signe-arpendo.svg : le coin et le côté de son carré, le centre de l'hexagone, l'anneau et son trait.
COIN, COTE, CENTRE = np.array([24.3, 22.3]), 62, np.array([54, 51])
RAYON_DE_L_ANNEAU, TRAIT = 19, 3

SOMMETS_AU_PLUS = 65535  # la limite de MeshGenerationContext.Allocate


def dans_le_carre(point):
    """La place d'un point du tracé de signe-arpendo.svg."""
    return (point - COIN) / COTE


def trianguler(surfaces, vers_le_signe=dans_le_carre):
    """Les places et les indices de surfaces d'une même teinte, chaque sommet écrit une fois."""
    rangs, indices = {}, []
    for surface in surfaces:
        for triangle in shapely.constrained_delaunay_triangles(surface).geoms:
            # Dans le sens des aiguilles d'une montre à l'écran, où y descend.
            for point in shapely.orient_polygons(triangle, exterior_cw=False).exterior.coords[:3]:
                place = tuple(np.round(vers_le_signe(np.array(point)), 6))
                indices.append(rangs.setdefault(place, len(rangs)))
    return list(rangs), indices


def ecrire(nom, places, indices, en_tete=()):
    """Écrit la forme, derrière les entiers d'en_tete s'il y en a."""
    if not 0 < len(places) <= SOMMETS_AU_PLUS:
        raise ValueError(f"{nom} : {len(places)} sommets")
    octets = (
        np.array([*en_tete, len(places), len(indices)], "<i4").tobytes()
        + np.array(places, "<f4").tobytes()
        + np.array(indices, "<i4").tobytes()
    )
    (SORTIE / f"{nom}.bytes").write_bytes(octets)
    print(f"{nom} : {len(places)} sommets, {len(indices) // 3} triangles, {len(octets)} octets")
