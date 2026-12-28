"""La carte de la direction « Maquette » (audit visuel d'Arpendo, direction d).

Usage
    python faire_carte.py            # écrit carte-clair.webp et carte-sombre.webp à côté de ce fichier
    python faire_carte.py --png      # écrit aussi les .png, pour les regarder

L'idée : la carte est une maquette d'architecte en carton, que les joueurs peignent.
    - le sol est un carton plus foncé, les rues du papier un peu plus clair (plus de blanc pur) ;
    - les immeubles sont des blocs de carte claire, leurs murs en sont la tranche ;
    - l'eau est une couche plus basse, avec la tranche de la berge en haut ; le parc, une couche vert-gris ;
    - un territoire est de la peinture : toits à la couleur exacte, sol un cran plus pâle, rues plus pâles
      encore mais teintées (la masse ne se casse plus) ;
    - la limite se lit DROITE, par-dessus les toits et les murs : la grille des tuiles est projetée au ras
      du sol pour tous les pixels. Bande plus soutenue à l'intérieur (6 dp pour le joueur, 4 dp pour les
      autres) et trait de découpe de 3 dp entre deux joueurs (papier en clair, presque noir en sombre) ;
    - l'apprêt : les tuiles libres qui touchent le territoire du joueur (une seule couronne) reçoivent une
      couche de blanc, comme une pièce de maquette qu'on apprête avant de la peindre, et leur contour ;
      c'est là qu'on peut aller. Plus aucun trait entre les autres tuiles libres ;
    - un trait de découpe léger sépare encore les tuiles d'un même joueur, au sol seulement.

Tout part de outils/carte.py : même capture, mêmes territoires, même perspective.
"""

import sys
from pathlib import Path

import numpy as np

ICI = Path(__file__).resolve().parent
sys.path.insert(0, str(ICI.parents[1] / "outils"))
from carte import DP, JOUEURS, TERRITOIRES, _au_sol, _hexagones, _proprietaires, enregistrer, rvb, scene  # noqa: E402

MOI = 7
SOL, EAU, TOIT, MUR, ROUTE = range(5)
# Le square de la place des Vosges, en haut à droite de la capture : la carte du téléphone ne distingue pas
# les parcs, il est repéré ici à la main (dans l'app : la couche « landuse = park » des tuiles Mapbox).
PARC = [(905, 92), (985, 33), (1080, 68), (1080, 124), (1032, 157)]

STYLES = {
    "clair": {
        "fond": {SOL: "#D6D0BE", EAU: "#A9B3BD", TOIT: "#F5F1E7", MUR: "#BDB7A4", ROUTE: "#E8E3D5"},
        "berge": "#8A949D", "parc": "#AEB4A0",
        "part_sol": 0.64, "part_route": 0.40, "part_eau": 0.50, "mur": 0.70,
        "bande": lambda c: c * 0.66,
        "decoupe": "#FDFBF6", "maille": lambda c: c * 0.68, "libre": "#6F6955",
        "appret": "#FDFBF6", "appret_sol": 0.52, "appret_route": 0.62, "appret_toit": 0.90,
    },
    "sombre": {
        "fond": {SOL: "#1A1F1B", EAU: "#0E1418", TOIT: "#2B312B", MUR: "#373F37", ROUTE: "#232924"},
        "berge": "#2B343B", "parc": "#2C382B",
        "part_sol": 0.66, "part_route": 0.50, "part_eau": 0.45, "mur": 0.62,
        "bande": lambda c: c * 0.70 + rvb("#EDEAE0") * 0.30,
        "decoupe": "#101310", "maille": lambda c: c * 0.72, "libre": "#A9B3A8",
        "appret": "#EDEAE0", "appret_sol": 0.17, "appret_route": 0.15, "appret_toit": 0.20,
    },
}


VOISINS = [(1, 0), (0, 1), (-1, 1), (-1, 0), (0, -1), (1, -1)]


def _tuiles(couleur=None):
    return {tuple(int(n) for n in cle.split(",")) for cle, c in TERRITOIRES.items() if couleur in (None, c)}


# Les tuiles apprêtées : libres, et voisines d'une tuile du joueur. Une seule couronne.
A_PRENDRE = {(q + dq, r + dr) for q, r in _tuiles(MOI) for dq, dr in VOISINS} - _tuiles()


def _dans(q, r, tuiles):
    masque = np.zeros(q.shape, dtype=bool)
    for a, b in tuiles:
        masque |= (q == a) & (r == b)
    return masque


def _au_ras_du_sol():
    """La grille des tuiles projetée au sol pour TOUS les pixels, toits et murs compris : elle trace les limites droites.
    Dans l'app : les côtés des tuiles dessinés une seconde fois, après les immeubles, sans test de profondeur."""
    q, r, vq, vr, bord = _hexagones(*_au_sol(0.0))
    pente = np.hypot(*np.gradient(bord))
    return q, r, vq, vr, bord / np.maximum(np.median(pente, axis=1, keepdims=True), 1e-6)


def _dans_le_polygone(points, forme):
    """Masque des pixels à l'intérieur d'un polygone convexe donné dans le sens des aiguilles d'une montre."""
    v, u = np.mgrid[0:forme[0], 0:forme[1]]
    dedans = np.ones(forme, dtype=bool)
    for (x0, y0), (x1, y1) in zip(points, points[1:] + points[:1]):
        dedans &= (x1 - x0) * (v - y0) - (y1 - y0) * (u - x0) >= 0
    return dedans


def _meler(image, masque, couleur, part=1.0):
    """Mêle `couleur` (une teinte, ou une image de teintes) à `image` là où `masque` est vrai."""
    teinte = couleur[masque] if getattr(couleur, "ndim", 1) == 3 else couleur
    force = part[masque][:, None] if getattr(part, "ndim", 0) == 2 else part
    image[masque] = image[masque] * (1 - force) + teinte * force


# Les zones que l'interface couvrait sur la capture : outils/carte.py les rebouche en traînées. Ici, chacune
# reprend en miroir la ville qui la borde (x0, y0, x1, y1, axe du miroir, côté d'où vient la copie).
REPRISES = [(0, 2318, 1080, 2400, 0, -1), (0, 290, 26, 556, 1, 1)]


def _surface_reprise(surface):
    surface = surface.copy()
    for x0, y0, x1, y1, axe, cote in REPRISES:
        if axe == 0:
            haut = y1 - y0
            surface[y0:y1, x0:x1] = surface[y0 - haut:y0, x0:x1][::-1]
        else:
            large = x1 - x0
            surface[y0:y1, x0:x1] = surface[y0:y1, x1:x1 + large][:, ::-1]
    return surface


def composer(mode):
    style, s = STYLES[mode], scene()
    surface, bord = _surface_reprise(s["surface"]), s["bord_px"]
    a_qui = _proprietaires(s["q"], s["r"], TERRITOIRES)
    voisin = _proprietaires(s["voisin_q"], s["voisin_r"], TERRITOIRES)
    pris = a_qui > 0

    image = np.stack([rvb(style["fond"][i]) for i in range(5)])[surface]
    parc = _dans_le_polygone(PARC, surface.shape) & (surface == SOL)
    image[parc] = rvb(style["parc"])
    # L'eau est une couche plus basse : la tranche de la berge se voit sur 2 dp, sous son bord haut.
    eau = surface == EAU
    berge = np.zeros_like(eau)
    for pas in range(1, 2 * DP + 1):
        berge |= eau & ~np.roll(eau, pas, axis=0)
    image[berge] = rvb(style["berge"])

    # L'apprêt : une couche de blanc sur les tuiles libres qui touchent le territoire du joueur.
    appret = _dans(s["q"], s["r"], A_PRENDRE) & ~parc
    for quoi, part in ((SOL, "appret_sol"), (ROUTE, "appret_route"), (TOIT, "appret_toit")):
        _meler(image, appret & (surface == quoi), rvb(style["appret"]), style[part])

    # La peinture : une teinte par joueur, posée surface par surface.
    palette = np.zeros((11, 3))
    for numero, hexa in JOUEURS.items():
        palette[numero] = rvb(hexa)
    teinte = palette[a_qui]
    _meler(image, pris & (surface == SOL), teinte, style["part_sol"])
    _meler(image, pris & (surface == ROUTE), teinte, style["part_route"])
    _meler(image, pris & eau, teinte, style["part_eau"])
    _meler(image, pris & (surface == TOIT), teinte)
    _meler(image, pris & (surface == MUR), teinte * style["mur"])

    a_plat = surface != MUR
    # Le trait entre deux tuiles d'un même joueur : au sol seulement, il ne passe pas sur les murs.
    interne = pris & (voisin == a_qui) & a_plat & (bord < 0.6 * DP)
    _meler(image, interne, style["maille"](teinte), 0.7)

    # Tout ce qui suit se trace au ras du sol, DROIT, par-dessus les toits : c'est ce qui fait relire l'hexagone.
    gq, gr, gvq, gvr, gbord = _au_ras_du_sol()
    sol_a_qui, sol_voisin = _proprietaires(gq, gr, TERRITOIRES), _proprietaires(gvq, gvr, TERRITOIRES)
    # Le contour des tuiles apprêtées (celles qu'on peut aller prendre), côté libre.
    contour = (sol_a_qui == 0) & (sol_voisin == 0) & (_dans(gq, gr, A_PRENDRE) | _dans(gvq, gvr, A_PRENDRE)) & (gbord < 0.9 * DP)
    _meler(image, contour, rvb(style["libre"]), 0.85)
    # La bande à l'intérieur de la limite : 6 dp pour le joueur, 4 dp pour les autres.
    largeur = np.where(sol_a_qui == MOI, 6, 4) * DP
    limite = (sol_a_qui > 0) & (sol_voisin != sol_a_qui) & (gbord < largeur)
    _meler(image, limite, style["bande"](palette[sol_a_qui]), 0.94)
    # Le trait de découpe entre deux joueurs : 3 dp, 1,5 de chaque côté.
    decoupe = (sol_a_qui > 0) & (sol_voisin > 0) & (sol_voisin != sol_a_qui) & (gbord < 1.5 * DP)
    _meler(image, decoupe, rvb(style["decoupe"]), 0.96)
    return image


if __name__ == "__main__":
    for mode in STYLES:
        image = composer(mode)
        enregistrer(image, ICI / f"carte-{mode}.webp")
        if "--png" in sys.argv:
            enregistrer(image, ICI / f"carte-{mode}.png")
