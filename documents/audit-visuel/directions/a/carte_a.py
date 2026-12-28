"""La carte de la direction « a » : la vraie carte du téléphone, encrée comme une feuille topographique.

    python carte_a.py          # écrit ressources/carte-{clair,sombre}.webp et ressources/apercu-{clair,sombre}.webp

La ville est celle du téléphone, sans retouche. Trois idées, toutes faisables dans le shader (URP, sans éclairage) :
1. l'appartenance se lit au point du SOL vu par le pixel, pas à la hauteur du toit : les bords d'une tuile
   restent droits par-dessus les immeubles et les rues, comme sur un calque posé sur la carte ;
2. dans un territoire, sol et rue ont la même teinte, celle du joueur (éclaircie en clair, assombrie en sombre) :
   les terre-pleins disparaissent d'eux-mêmes et la masse tient ;
3. le bord d'un territoire se dessine comme un rivage sur une carte ancienne : des filets parallèles qui
   s'espacent vers l'intérieur. Mon territoire a en plus un trait de réserve clair tout autour.

Tous les traits se déduisent de la distance aux six côtés de la tuile et, par côté, de quelques oui ou non : ce
côté sépare-t-il deux propriétaires, touche-t-il mon territoire, donne-t-il sur une tuile libre ? C'est ce que le
maillage des tuiles (#215) peut porter : aucune lecture de voisin dans le shader.
"""

import sys
from pathlib import Path

import cv2
import numpy as np

ICI = Path(__file__).resolve().parent
sys.path.insert(0, str(ICI.parents[1] / "outils"))
import carte  # noqa: E402

SOL, EAU, TOIT, MUR, ROUTE = range(5)
MOI = 7
PRISE = "0,-2"
DP = 1 / 1.13                                  # mètres au sol pour un dp, au centre

PAPIER, ENCRE, NUIT = "#FDFBF6", "#1A1D18", "#101310"
STYLES = {
    "clair": {
        "fond": {"sol": "#E9E4D6", "eau": "#CDDDE5", "toit": "#D8D2C2", "mur": "#C6BFAE", "route": "#FDFBF6"},
        "encre": ENCRE, "reserve": PAPIER,
        "sol_possede": (PAPIER, 0.33), "mur_possede": (ENCRE, 0.24),
        "bord": (ENCRE, 0.46), "maille_possedee": (PAPIER, 0.42), "maille_libre": 0.20, "prenable": (PAPIER, 0.62), "tirete": "#3B6DF4",
    },
    "sombre": {
        "fond": {"sol": "#1B201B", "eau": "#142F3D", "toit": "#2A302A", "mur": "#171B17", "route": "#434B42"},
        "encre": "#EDEAE0", "reserve": "#EDEAE0",
        "sol_possede": (NUIT, 0.42), "mur_possede": (NUIT, 0.34),
        "bord": ("#EDEAE0", 0.42), "maille_possedee": (NUIT, 0.42), "maille_libre": 0.20, "prenable": ("#3B6DF4", 0.15), "tirete": "#7B9AEB",
    },
}


def meler(a, b, part):
    return a * (1 - part) + b * part


# Les six côtés d'une tuile : la normale du côté, et le voisin qui est derrière.
R3 = np.sqrt(3) / 2
COTES = [((1, 0), (1, 0)), ((0.5, R3), (0, 1)), ((-0.5, R3), (-1, 1)),
         ((-1, 0), (-1, 0)), ((-0.5, -R3), (0, -1)), ((0.5, -R3), (1, -1))]


def tuiles():
    """Par pixel : sa tuile, sa distance (en mètres) à chacun des six côtés, et sa place le long du plus proche."""
    est, nord = carte._au_sol(0.0)
    c, s = np.cos(carte.ROTATION), np.sin(carte.ROTATION)
    q, r, _, _, _ = carte._hexagones(est, nord)
    dx = (est * c + nord * s) / carte.ARETE - (np.sqrt(3) * q + R3 * r)
    dy = (nord * c - est * s) / carte.ARETE - 1.5 * r
    cotes = np.stack([R3 - (dx * a + dy * b) for (a, b), _ in COTES]) * carte.ARETE
    normales = np.array([n for n, _ in COTES])[cotes.argmin(axis=0)]
    return q, r, cotes, dy * normales[..., 0] - dx * normales[..., 1]


def distance_aux(cotes, lesquels):
    """La distance au plus proche des côtés retenus (un oui ou non par côté) ; très loin s'il n'y en a aucun."""
    return np.where(lesquels, cotes, 1e9).min(axis=0)


def composer(style, territoires, moi=MOI, prenables=True):
    q, r, cotes, le_long = tuiles()
    s = carte.scene()["surface"]
    a_qui = carte._proprietaires(q, r, territoires)
    voisins = np.stack([carte._proprietaires(q + dq, r + dr, territoires) for _, (dq, dr) in COTES])
    contact = (a_qui == 0) & (voisins == moi).any(axis=0)       # tuile libre qui touche mon territoire
    bord = cotes.min(axis=0)
    frontiere = distance_aux(cotes, voisins != a_qui)
    meme_camp = distance_aux(cotes, voisins == a_qui)
    ma_rive = distance_aux(cotes, voisins == moi)               # n'a de sens que hors de chez moi

    # Un trait peint au sol : plus fin au loin, jamais sous un pixel.
    metre = np.median(1 / np.maximum(np.hypot(*np.gradient(bord)), 1e-6), axis=1)[:, None]   # px par mètre, par ligne
    metre = cv2.GaussianBlur(np.repeat(metre, 3, axis=1).astype("float32"), (1, 61), 0)[:, :1]

    def filet(distance, centre, large):
        demi = np.maximum(large * DP / 2, 0.55 / metre)
        return np.clip((demi - np.abs(distance - centre * DP)) * metre + 0.5, 0, 1)

    def bande(distance, large):
        return np.clip((large * DP - distance) * metre + 0.5, 0, 1)

    couleurs = np.zeros(q.shape + (len(carte.SURFACES), 3), dtype="float32")
    couleurs[:] = np.stack([carte.rvb(style["fond"][n]) for n in carte.SURFACES])
    for joueur in set(territoires.values()):
        c = carte.rvb(carte.JOUEURS[joueur])
        sol, mur = (meler(c, carte.rvb(style[n][0]), style[n][1]) for n in ("sol_possede", "mur_possede"))
        couleurs[a_qui == joueur] = np.stack([sol, sol, c, mur, sol])   # sol, eau, toit, mur, route
    if prenables:
        teinte, part = style["prenable"]
        couleurs[contact] = meler(couleurs[contact], carte.rvb(teinte), part)
    poids = np.stack([cv2.GaussianBlur((s == k).astype("float32"), (0, 0), 0.75) for k in range(len(carte.SURFACES))], axis=-1)
    poids /= poids.sum(axis=-1, keepdims=True)
    image = (couleurs * poids[..., None]).sum(axis=2).astype(float)

    def encrer(masque, couleur, opacite):
        nonlocal image
        part = (masque * opacite)[..., None]
        image = image * (1 - part) + couleur * part

    encre, reserve = carte.rvb(style["encre"]), carte.rvb(style["reserve"])
    maille = filet(meme_camp, 0, 1.1)
    encrer(maille * (a_qui > 0), carte.rvb(style["maille_possedee"][0]), style["maille_possedee"][1])
    encrer(maille * (a_qui == 0), encre, style["maille_libre"])
    if prenables:
        # À prendre : un tireté à ma couleur, le trait des limites non encore établies sur une carte. Il ne court
        # que vers une tuile libre : un côté déjà bordé, par moi ou par un autre, n'en a pas besoin.
        tirete = np.clip((0.062 - np.abs((le_long + 5) % 0.2 - 0.1)) * carte.ARETE * metre + 0.5, 0, 1)
        encrer(bande(meme_camp, 2.4) * (meme_camp <= bord) * tirete * contact, carte.rvb(style["tirete"]), 1.0)
    # Le rivage : un bord franc, puis des filets qui s'espacent et s'éteignent.
    for joueur in set(territoires.values()):
        c = carte.rvb(carte.JOUEURS[joueur])
        fonce = meler(c, carte.rvb(style["bord"][0]), style["bord"][1])
        ici = a_qui == joueur
        a_moi = joueur == moi
        encrer(bande(frontiere, 4.2 if a_moi else 2.6) * ici, fonce, 1.0)
        for centre, large, opacite in ((8.6, 1.5, 0.85), (13.8, 1.2, 0.6), (20.6, 1.0, 0.38)) if a_moi else ((6.4, 1.2, 0.55),):
            encrer(filet(frontiere, centre, large) * ici, fonce, opacite)
    encrer(bande(ma_rive, 2.5) * (a_qui != moi), reserve, 1.0)
    return image


if __name__ == "__main__":
    for mode, style in STYLES.items():
        image = composer(style, carte.TERRITOIRES)
        carte.enregistrer(image, ICI / "ressources" / f"carte-{mode}.webp")
        if "--png" in sys.argv:
            carte.enregistrer(image, sys.argv[-1] + f"/carte-{mode}.png")
        apercu = composer(style, {"-1,2": MOI, "-1,3": MOI, "0,2": MOI}, prenables=False)[150:900, 30:1050]   # sans la bande que l'interface couvrait
        carte.enregistrer(apercu, ICI / "ressources" / f"apercu-{mode}.webp", 1020)
        # La même carte, la tuile voisine prise : la planche s'en sert pour montrer la capture.
        prise = composer(style, {**carte.TERRITOIRES, PRISE: MOI})
        lignes, colonnes = np.nonzero(np.abs(prise - image).max(axis=2) > 3)
        x0, x1, y0, y1 = colonnes.min(), colonnes.max() + 1, lignes.min(), lignes.max() + 1
        carte.enregistrer(prise[y0:y1, x0:x1], ICI / "ressources" / f"prise-{mode}.webp", x1 - x0)
        print(mode, "prise :", [round(100 * v, 2) for v in (x0 / 1080, y0 / 2400, (x1 - x0) / 1080, (y1 - y0) / 2400)], "% de l'écran")
