# /// script
# requires-python = ">=3.12"
# dependencies = ["numpy==2.4.2", "shapely==2.2.0"]
# ///
"""Produit les formes que dessine Arpendo.Client.Interface.Forme : le relief de la page verte et la
trame du signe vu de près, en maillages déjà triangulés.

Depuis la racine du dépôt :

    uv run "client/Assets/Arpendo/Client/Interface/Formes/Outils~/preparer_formes.py"

Source : les tracés du dessin validé, documents/audit-visuel. Un second passage rend les mêmes octets ;
Unity ignore ce dossier, dont le nom finit par « ~ ». Un fichier par teinte, au format que dit formes.py.
"""

import re

import numpy as np
import shapely
from formes import CENTRE, DEPOT, RAYON_DE_L_ANNEAU, TRAIT, dans_le_carre, ecrire, trianguler
from shapely.geometry import Point, Polygon, box

DESSIN = DEPOT / "documents/audit-visuel/directions"

# Le relief est un carré de 1560 de côté, le signe au centre, dont le côté y vaut 120
# (documents/audit-visuel/directions/a/relief.py, DEMI et COTE_SIGNE).
DEMI_DU_RELIEF, SIGNE_DU_RELIEF = 780, 120

# Ce qu'un écran peut en montrer, depuis le centre du signe à la place que fixe la spec UX §4, du téléphone
# le plus étroit (9:24) à une tablette (3:4). La trame, elle, est déjà tirée pour l'écran.
FENETRE_DU_RELIEF = box(-210, -200, 152, 160)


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


for sens in ("lumiere", "ombre"):
    courbes = lire(f"a/ressources/relief-{sens}.svg", "")
    fenetre = shapely.affinity.translate(FENETRE_DU_RELIEF, DEMI_DU_RELIEF, DEMI_DU_RELIEF)
    places, indices = trianguler(
        [courbe.intersection(fenetre) for courbe in courbes],
        lambda point: (point - DEMI_DU_RELIEF) / SIGNE_DU_RELIEF + dans_le_carre(CENTRE),
    )
    ecrire(f"relief-{sens}", places, indices)

disque, trou = (Point(CENTRE).buffer(RAYON_DE_L_ANNEAU + cote * TRAIT / 2, 256) for cote in (1, -1))
trame = lire("g/ressources/trames.svg", '<path id="t-pres"[^>]*')
ecrire("trame", *trianguler([point & (disque - trou) for point in trame]))
