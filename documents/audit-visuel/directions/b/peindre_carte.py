"""Peint la carte de la direction b, « Emprise », à partir de la vraie carte du téléphone.

Usage
    python peindre_carte.py            # écrit carte-clair.webp et carte-sombre.webp à côté de ce fichier

S'appuie sur outils/carte.py (la surface de chaque pixel, la caméra, la grille des tuiles), sans le modifier.

Un territoire est un aplat posé SUR la ville : chaque pixel prend la tuile que le regard atteint au sol
derrière lui, toit et mur compris. Les limites sont donc droites et passent par-dessus les immeubles.
Dans un shader URP sans éclairage : le rayon caméra -> pixel est prolongé jusqu'au sol (une division), une
texture donne le propriétaire de la tuile trouvée, et la surface du maillage (sol, eau, toit, mur, route)
choisit le ton. Les traits (bande, filet, joint, anneau) sont des seuils sur la distance au bord de cette
tuile au sol : le même calcul dans tous les matériaux, donc aucun maillage de plus.
Le prix : au bord d'un territoire, la couleur d'un toit glisse d'environ 7 m quand la caméra tourne.
"""

import sys
from pathlib import Path

import numpy as np

ICI = Path(__file__).resolve().parent
sys.path.insert(0, str(ICI.parents[1] / "outils"))
from carte import DP, JOUEURS, TERRITOIRES, _au_sol, _hexagones, enregistrer, rvb, scene  # noqa: E402

MOI = 7
SOL, EAU, TOIT, MUR, ROUTE = range(5)
VOISINES = ((1, 0), (0, 1), (-1, 1), (-1, 0), (0, -1), (1, -1))

# Le fond : la rue et le sol ne font qu'un seul réseau clair, le bâti est un relief discret.
FONDS = {
    False: {"sol": "#F3F0E6", "eau": "#A9B1C4", "toit": "#E2DED1", "mur": "#CBC7B9", "route": "#FDFBF6"},
    True: {"sol": "#161A16", "eau": "#1F3260", "toit": "#262B26", "mur": "#343A34", "route": "#101310"},
}
PAPIER, ENCRE = rvb("#FDFBF6"), rvb("#1A1D18")
NUIT, CREME = rvb("#101310"), rvb("#EDEAE0")


def meler(a, b, part):
    return a * (1 - part) + b * part


def proprietaires(q, r):
    sortie = np.zeros(q.shape, dtype=int)
    for cle, couleur in TERRITOIRES.items():
        a, b = (int(n) for n in cle.split(","))
        sortie[(q == a) & (r == b)] = couleur
    return sortie


def au_sol():
    """La tuile vue au sol derrière chaque pixel, sa voisine la plus proche, et la distance au bord en dp."""
    q, r, voisin_q, voisin_r, metres = _hexagones(*_au_sol(0.0))
    pente = np.hypot(*np.gradient(metres))
    return q, r, voisin_q, voisin_r, metres / np.maximum(np.median(pente, axis=1, keepdims=True), 1e-6) / DP


def peindre(sombre):
    surface = scene()["surface"]
    q, r, voisin_q, voisin_r, bord = au_sol()
    fond = {nom: rvb(hexa) for nom, hexa in FONDS[sombre].items()}
    image = np.stack([fond[nom] for nom in ("sol", "eau", "toit", "mur", "route")])[surface]
    a_qui, voisin = proprietaires(q, r), proprietaires(voisin_q, voisin_r)
    clair, fonce = (CREME, NUIT) if sombre else (PAPIER, ENCRE)

    for numero in sorted(set(TERRITOIRES.values())):
        couleur = rvb(JOUEURS[numero])
        chez = a_qui == numero
        # 1. L'aplat : couleur exacte sur les toits, rue et sol un ton à côté, murs plus sombres.
        image[chez & (surface == TOIT)] = couleur
        image[chez & ((surface == SOL) | (surface == ROUTE) | (surface == EAU))] = meler(
            couleur, fonce if sombre else clair, 0.26 if sombre else 0.20)
        image[chez & (surface == MUR)] = couleur * (0.62 if sombre else 0.74)
        # 2. Le joint entre deux tuiles du même joueur : on compte ses tuiles d'un coup d'œil.
        joint = chez & (voisin == numero) & (bord < 0.9)
        image[joint] = meler(image[joint], fonce if sombre else clair, 0.42 if sombre else 0.50)
        # 3. La limite : une bande intérieure, d'un seul trait, plus soutenue en clair, éclaircie en sombre.
        limite = chez & (voisin != numero)
        bande = 4.5 if numero == MOI else 3.0
        image[limite & (bord < bande)] = meler(couleur, clair, 0.42) if sombre else meler(couleur, fonce, 0.42)
        # 4. « C'est à moi » : mon territoire seul porte un second trait, clair, à l'intérieur du premier.
        if numero == MOI:
            image[limite & (bord >= bande) & (bord < bande + 2.0)] = clair

    # 5. La tuile à prendre : une tuile libre qui touche mon territoire porte UN contour à ma couleur, en
    #    retrait de son bord. Les autres tuiles libres ne portent rien : l'app n'a pas à les connaître.
    a_prendre = np.zeros(surface.shape, dtype=bool)
    for dq, dr in VOISINES:
        a_prendre |= proprietaires(q + dq, r + dr) == MOI
    image[(a_qui == 0) & a_prendre & (bord >= 4.0) & (bord < 6.0)] = rvb(JOUEURS[MOI])
    return image


if __name__ == "__main__":
    for sombre in (False, True):
        sortie = ICI / f"carte-{'sombre' if sombre else 'clair'}.webp"
        enregistrer(peindre(sombre), sortie, 1080)
        print(sortie)
