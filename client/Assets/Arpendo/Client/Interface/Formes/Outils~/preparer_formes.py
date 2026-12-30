# /// script
# requires-python = ">=3.12"
# dependencies = ["numpy==2.4.2", "shapely==2.2.0"]
# ///
"""Produit les formes que dessine Arpendo.Client.Interface.Forme : le relief de la page verte et la
trame du signe vu de près, en maillages déjà triangulés.

Depuis la racine du dépôt :

    uv run "client/Assets/Arpendo/Client/Interface/Formes/Outils~/preparer_formes.py"

Source : les tracés du dessin validé, documents/audit-visuel. Un second passage rend les mêmes octets ;
Unity ignore ce dossier, dont le nom finit par « ~ ».

Un fichier par teinte, en petit-boutien : int32 sommets, int32 indices, puis les places en float32 (x, y),
puis les indices en int32, trois par triangle. Une place se compte en côtés du signe, depuis le coin haut
gauche du carré de signe-arpendo.svg : (0, 0) et (1, 1) en sont les coins, et une forme en déborde.
"""

import re
from pathlib import Path

import numpy as np
import shapely
from shapely.geometry import Point, Polygon, box

SORTIE = Path(__file__).resolve().parents[1]
DESSIN = SORTIE.parents[5] / "documents/audit-visuel/directions"

# signe-arpendo.svg : le coin et le côté de son carré, le centre de l'hexagone, l'anneau et son trait.
COIN, COTE, CENTRE = np.array([24.3, 22.3]), 62, np.array([54, 51])
RAYON_DE_L_ANNEAU, TRAIT = 19, 3

# Le relief est un carré de 1560 de côté, le signe au centre, dont le côté y vaut 120
# (documents/audit-visuel/directions/a/relief.py, DEMI et COTE_SIGNE).
DEMI_DU_RELIEF, SIGNE_DU_RELIEF = 780, 120

# Ce qu'un écran peut en montrer, depuis le centre du signe à la place que fixe la spec UX §4, du téléphone
# le plus étroit (9:24) à une tablette (3:4). La trame, elle, est déjà tirée pour l'écran.
FENETRE_DU_RELIEF = box(-210, -200, 152, 160)

SOMMETS_AU_PLUS = 65535  # la limite de MeshGenerationContext.Allocate


def contours(trace):
    """Les points de chaque contour d'un attribut d, réduit à M, L, l, v et z."""
    lus, place = [], np.zeros(2)
    for lettre, nombres in re.findall(r"([A-Za-z])([^A-Za-z]*)", trace):
        n = np.array(re.findall(r"-?\d*\.?\d+", nombres), dtype=float)
        if lettre in "Zz":
            continue
        if lettre not in "MLlv":
            raise ValueError(f"commande « {lettre} » inattendue")
        pas = np.column_stack([np.zeros_like(n), n]) if lettre == "v" else n.reshape(-1, 2)
        points = place + np.cumsum(pas, axis=0) if lettre in "lv" else pas
        if lettre == "M":
            lus.append([])
        lus[-1].extend(points)
        place = points[-1]
    return lus


def lire(fichier, avant):
    """Les polygones du premier tracé de fichier que précède le motif avant."""
    trace = re.search(avant + r' d="([^"]+)"', (DESSIN / fichier).read_text(encoding="utf-8"))[1]
    return [shapely.make_valid(Polygon(contour)) for contour in contours(trace) if len(contour) > 2]


def ecrire(nom, surfaces, vers_le_signe):
    """Triangule les surfaces, place chaque sommet dans le carré du signe et écrit la forme."""
    rangs, indices = {}, []
    for surface in surfaces:
        for triangle in shapely.constrained_delaunay_triangles(surface).geoms:
            # Dans le sens des aiguilles d'une montre à l'écran, où y descend.
            for point in shapely.orient_polygons(triangle, exterior_cw=False).exterior.coords[:3]:
                place = tuple(np.round(vers_le_signe(np.array(point)), 6))
                indices.append(rangs.setdefault(place, len(rangs)))
    if not 0 < len(rangs) <= SOMMETS_AU_PLUS:
        raise ValueError(f"{nom} : {len(rangs)} sommets")
    octets = (
        np.array([len(rangs), len(indices)], "<i4").tobytes()
        + np.array(list(rangs), "<f4").tobytes()
        + np.array(indices, "<i4").tobytes()
    )
    (SORTIE / f"{nom}.bytes").write_bytes(octets)
    print(f"{nom} : {len(rangs)} sommets, {len(indices) // 3} triangles, {len(octets)} octets")


for sens in ("lumiere", "ombre"):
    courbes = lire(f"a/ressources/relief-{sens}.svg", "")
    fenetre = shapely.affinity.translate(FENETRE_DU_RELIEF, DEMI_DU_RELIEF, DEMI_DU_RELIEF)
    ecrire(
        f"relief-{sens}",
        [courbe.intersection(fenetre) for courbe in courbes],
        lambda point: (point - DEMI_DU_RELIEF) / SIGNE_DU_RELIEF + (CENTRE - COIN) / COTE,
    )

disque, trou = (Point(CENTRE).buffer(RAYON_DE_L_ANNEAU + cote * TRAIT / 2, 256) for cote in (1, -1))
trame = lire("g/ressources/trames.svg", '<path id="t-pres"[^>]*')
ecrire("trame", [point & (disque - trou) for point in trame], lambda point: (point - COIN) / COTE)
