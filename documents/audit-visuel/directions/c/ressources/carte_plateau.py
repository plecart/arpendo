"""La carte de la direction « Plateau » : la tuile est une feuille posée à plat sur la ville.

    python -X utf8 carte_plateau.py [--rapide]      # écrit carte-clair.webp et carte-sombre.webp ici

Différence avec outils/carte.py : l'hexagone se calcule partout sur le plan du sol, même sous un toit. Son contour
reste donc droit d'un bout à l'autre, au lieu de se casser à chaque immeuble. Dans un shader : couper le rayon de vue
par le plan y = 0 et lire l'hexagone à ce point, au lieu de lire la position du fragment.
"""

import sys
from pathlib import Path

import numpy as np

ICI = Path(__file__).resolve().parent
sys.path.insert(0, str(ICI.parents[2] / "outils"))
import carte  # noqa: E402

CREME, PAPIER, ENCRE, GRIS, FILET = "#FDFBF6", "#F1EDE2", "#1A1D18", "#5C6157", "#C7C3B5"
DP = 3


def meler(a, b, t):
    return carte.rvb(a) * (1 - t) + carte.rvb(b) * t


CLAIR = {
    "fond": {"sol": meler(PAPIER, FILET, .45), "toit": meler(PAPIER, FILET, .80), "mur": meler(FILET, GRIS, .22),
             "eau": meler("#DCE2E8", GRIS, .30), "route": meler(PAPIER, FILET, .05)},
    "libre": (carte.rvb(CREME), (.62, .42)),        # le film crème des tuiles à prendre, première et seconde couronne
    "joint_libre": (carte.rvb(GRIS), (.90, .50)),
    "a_prendre": meler("#3B6DF4", ENCRE, .15),       # ma couleur, un peu foncée : elle se lit aussi avec un vert pomme
    "clair": carte.rvb(CREME),                       # vers quoi la rue d'un territoire s'éclaircit
    "route": .40, "sol": .13, "toit": 0.0, "mur": .74,
    "joint": (carte.rvb(CREME), .85),
    "limite": carte.rvb(ENCRE), "second": .50, "mien": 2.3,
}
SOMBRE = {
    "fond": {"sol": carte.rvb("#101310"), "toit": meler("#1A1E1A", "#3A403A", .28), "mur": meler("#1A1E1A", "#3A403A", .75),
             "eau": meler("#101310", "#3B6DF4", .14), "route": meler("#1A1E1A", "#3A403A", 1.0)},
    "libre": (carte.rvb("#9CA096"), (.20, .12)),
    "joint_libre": (carte.rvb("#9CA096"), (.80, .45)),
    "a_prendre": meler("#3B6DF4", CREME, .30),
    "clair": carte.rvb("#101310"),                   # en sombre, la rue s'assombrit : la couleur reste la lumière
    "route": .34, "sol": .12, "toit": 0.0, "mur": .72,
    "joint": (carte.rvb("#101310"), .80),
    "limite": carte.rvb("#EDEAE0"), "second": .70, "mien": 3.7,
}
MOI = 7
TOUR = 2.0                                          # dp de ma couleur autour d'une tuile à prendre, le long d'une limite
TROIS = ("-1,2", "0,2", "-1,3")
APERCU = (0, 200, 1080, 760)


def distance(q, r, a, b):
    dq, dr = q - a, r - b
    return (np.abs(dq) + np.abs(dr) + np.abs(dq + dr)) // 2


def geometrie():
    surface = carte._surfaces()
    est, nord = carte._au_sol(0.0)
    q, r, vq, vr, bord = carte._hexagones(est, nord)
    # Mètres par pixel, en chaque point : le plus grand des deux pas voisins, car la distance fait un V sur le bord.
    pas = []
    for axe in (0, 1):
        d = np.abs(np.diff(bord, axis=axe))
        pas.append(np.maximum(np.insert(d, 0, 0, axis=axe), np.insert(d, d.shape[axe], 0, axis=axe)))
    return surface, q, r, vq, vr, bord, bord / np.maximum(np.hypot(*pas), 1e-6)


def couronne_autour(q, r, territoires):
    """Combien de pas entre chaque tuile et mon territoire."""
    loin = np.full(q.shape, 99)
    for cle, qui in territoires.items():
        if qui == MOI:
            loin = np.minimum(loin, distance(q, r, *map(int, cle.split(","))))
    return loin


def composer(p, geo, territoires=carte.TERRITOIRES, a_prendre=True):
    surface, q, r, vq, vr, bord_m, bord_px = geo
    a_qui = carte._proprietaires(q, r, territoires)
    voisin = carte._proprietaires(vq, vr, territoires)
    image = np.stack([p["fond"][n] for n in carte.SURFACES])[surface]
    poser = carte._meler

    # Les tuiles libres, sur deux couronnes autour du territoire du joueur.
    loin, loin_voisin = couronne_autour(q, r, territoires), couronne_autour(vq, vr, territoires)
    film, parts = p["libre"]
    for couronne, part in zip((1, 2), parts):
        poser(image, (a_qui == 0) & (loin == couronne), film, part)

    # Un territoire : le toit à la couleur exacte, le sol et la rue éclaircis, le mur plus sombre.
    for c in set(territoires.values()):
        teinte = carte.rvb(carte.JOUEURS[c])
        for s, valeur in ((0, teinte * (1 - p["sol"]) + p["clair"] * p["sol"]), (1, teinte * (1 - p["sol"]) + p["clair"] * p["sol"]),
                          (2, teinte), (3, teinte * p["mur"]), (4, teinte * (1 - p["route"]) + p["clair"] * p["route"])):
            image[(a_qui == c) & (surface == s)] = valeur
        # Le bord de la tuile est plein : la rue s'y arrête, l'hexagone se lit d'un coup.
        image[(a_qui == c) & (bord_px < 3.2 * DP) & (surface != 3)] = teinte

    def trait(masque, couleur, dp, part):
        # Lissé sur un pixel et demi : un trait posé par le shader l'est par la dérivée.
        force = np.clip((dp * DP / 2 - bord_px) / 1.5 + .5, 0, 1) * part * masque
        image[:] = image * (1 - force[..., None]) + couleur * force[..., None]

    joint, part = p["joint"]
    trait((a_qui > 0) & (a_qui == voisin), joint, 1.4, part)
    couleur, parts = p["joint_libre"]
    libre = (a_qui == 0) & (voisin == 0)
    proche = np.minimum(loin, loin_voisin)
    trait(libre & (proche == 1), couleur, 1.6, parts[0])
    trait(libre & (proche == 2), couleur, 1.3, parts[1])
    # Une tuile libre qui touche mon territoire est la prochaine à prendre : elle est cernée de ma couleur.
    if a_prendre:
        trait(libre & (proche == 1), p["a_prendre"], 2.6, 1.0)
        trait((a_qui == 0) & (loin == 1) & (voisin > 0), p["a_prendre"], 2.6 + 2 * TOUR, 1.0)
    trait(a_qui != voisin, p["limite"], 2.6, 1.0)
    # Un second trait, juste à l'intérieur de la limite : la limite se voit sur les dix couleurs, claires ou foncées.
    # Chez moi, un trait crème franc en plus : « à moi » se lit avant « à qui ». En clair, il prend la place du second.
    def interieur(a_dp, ou, teinte, dp=1.3):
        force = np.clip((dp * DP / 2 - np.abs(bord_px - a_dp * DP)) / 1.5 + .5, 0, 1) * ou
        image[:] = image * (1 - force[..., None]) + teinte * force[..., None]

    for c in set(territoires.values()):
        interieur(2.3, (a_qui != voisin) & (a_qui == c), carte.rvb(carte.JOUEURS[c]) * (1 - p["second"]) + p["clair"] * p["second"])
    interieur(p["mien"], (a_qui != voisin) & (a_qui == MOI), carte.rvb(CREME))
    return image


if __name__ == "__main__":
    geo = geometrie()
    for nom, palette in (("clair", CLAIR), ("sombre", SOMBRE)):
        carte.enregistrer(composer(palette, geo), ICI / f"carte-{nom}.webp")
        # L'aperçu du choix de la couleur : la même carte, trois tuiles, vue de plus loin.
        x, y, large, haut = APERCU
        trois = composer(palette, geo, dict.fromkeys(TROIS, MOI), a_prendre=False)[y:y + haut, x:x + large]
        carte.enregistrer(trois, ICI / f"apercu-{nom}.webp", 720)
