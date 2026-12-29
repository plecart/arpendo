"""La carte de la direction « g », d'après les choix du mainteneur.

    python carte_g.py              # écrit ressources/carte-{clair,sombre}{,-masse}.webp et apercu-{clair,sombre}.webp
    python carte_g.py --couleurs   # écrit ressources/couleurs/, non versionné : pour chacune des dix couleurs du
                                   # joueur, carte-<mode>-<color_id>.webp et apercu-<mode>-<color_id>.webp ; plus
                                   # apercu-<mode>-libre.webp, avant tout choix

Même méthode que la direction « a » (carte_a.py : appartenance lue au sol, distance aux six côtés), autre dessin :
- une seule limite par territoire, ni épaisse ni fine : 3 dp de la couleur du joueur, assombrie, et un cheveu clair ;
- entre mes tuiles, un fil blanc (variante « fil ») ou presque rien (variante « masse ») ;
- la tuile à prendre est un brouillon : le sol pâli et un tireté léger à ma couleur.
"""

import sys
from concurrent.futures import ProcessPoolExecutor
from functools import lru_cache
from itertools import product
from pathlib import Path

import cv2
import numpy as np

ICI = Path(__file__).resolve().parent
sys.path[:0] = [str(ICI.parents[1] / "outils"), str(ICI.parent / "a")]
import carte  # noqa: E402
from carte_a import COTES, DP, distance_aux, meler, tuiles  # noqa: E402

MOI = 7
PAPIER, ENCRE, NUIT, CRAIE = "#FDFBF6", "#1A1D18", "#101310", "#EDEAE0"
MA_COULEUR = None  # dans un style : la couleur du joueur, connue au moment de peindre
TUILES_DE_L_APERCU = ("-1,2", "-1,3", "0,2")
# « tirete » : ma couleur, et ce qui l'éclaircit la nuit. La teinte du bleu a été arrondie à la main avant cette règle
# (elle en est à 2 près sur une composante) : elle reste écrite, pour que les cartes versionnées se repeignent à l'octet.
STYLES = {
    "clair": {
        "fond": {"sol": "#EAE5D8", "eau": "#CCDCE4", "toit": "#E3E0D7", "mur": "#D7D2C5", "route": "#FDFBF6"},
        "sol_possede": (PAPIER, 0.30), "mur_possede": (ENCRE, 0.20), "bord": (ENCRE, 0.42), "reserve": (PAPIER, 1.0),
        "fil": (PAPIER, 0.62), "masse": (ENCRE, 0.10), "libre": (ENCRE, 0.09), "prenable": (PAPIER, 0.55), "tirete": (ENCRE, 0.0), "tirete_du_bleu": "#3B6DF4",
    },
    "sombre": {
        "fond": {"sol": "#1B201B", "eau": "#142F3D", "toit": "#2A302A", "mur": "#171B17", "route": "#3C433C"},
        "sol_possede": (NUIT, 0.36), "mur_possede": (NUIT, 0.32), "bord": (CRAIE, 0.38), "reserve": (NUIT, 1.0),
        "fil": (CRAIE, 0.45), "masse": (NUIT, 0.22), "libre": (CRAIE, 0.08), "prenable": (MA_COULEUR, 0.14),
        "tirete": (CRAIE, 0.36), "tirete_du_bleu": "#7B9AEB",
    },
}


tuiles = lru_cache(maxsize=1)(tuiles)


def teinte_du_tirete(style, moi):
    if moi == MOI:
        return carte.rvb(style["tirete_du_bleu"])
    melee, part = style["tirete"]
    return meler(carte.rvb(carte.JOUEURS[moi]), carte.rvb(melee), part)


def territoires_pour(moi):
    """Le même scénario, joué à une autre couleur : le voisin qui la portait prend le bleu, que je quitte."""
    echange = {MOI: moi, moi: MOI}
    return {tuile: echange.get(joueur, joueur) for tuile, joueur in carte.TERRITOIRES.items()}


def composer(style, territoires, maille="fil", prenables=True, moi=MOI):
    q, r, cotes, le_long = tuiles()
    surface = carte.scene()["surface"]
    a_qui = carte._proprietaires(q, r, territoires)
    voisins = np.stack([carte._proprietaires(q + dq, r + dr, territoires) for _, (dq, dr) in COTES])
    contact = (a_qui == 0) & (voisins == moi).any(axis=0)
    bord = cotes.min(axis=0)
    frontiere, meme_camp = distance_aux(cotes, voisins != a_qui), distance_aux(cotes, voisins == a_qui)
    metre = np.median(1 / np.maximum(np.hypot(*np.gradient(bord)), 1e-6), axis=1)[:, None]
    metre = cv2.GaussianBlur(np.repeat(metre, 3, axis=1).astype("float32"), (1, 61), 0)[:, :1]

    def bande(distance, large):
        return np.clip((np.maximum(large * DP, 0.6 / metre) - distance) * metre + 0.5, 0, 1)

    couleurs = np.zeros(q.shape + (len(carte.SURFACES), 3), dtype="float32")
    couleurs[:] = np.stack([carte.rvb(style["fond"][n]) for n in carte.SURFACES])
    for joueur in set(territoires.values()):
        c = carte.rvb(carte.JOUEURS[joueur])
        sol, mur = (meler(c, carte.rvb(style[n][0]), style[n][1]) for n in ("sol_possede", "mur_possede"))
        couleurs[a_qui == joueur] = np.stack([sol, sol, c, mur, sol])
    if prenables:
        pale, part = style["prenable"]
        couleurs[contact] = meler(couleurs[contact], carte.rvb(carte.JOUEURS[moi] if pale is MA_COULEUR else pale), part)
    poids = np.stack([cv2.GaussianBlur((surface == k).astype("float32"), (0, 0), 0.75) for k in range(len(carte.SURFACES))], axis=-1)
    image = (couleurs * (poids / poids.sum(axis=-1, keepdims=True))[..., None]).sum(axis=2).astype(float)

    def encrer(masque, couleur, opacite=1.0):
        nonlocal image
        part = (masque * opacite)[..., None]
        image = image * (1 - part) + couleur * part

    encrer(bande(meme_camp, 0.55) * (a_qui > 0), carte.rvb(style[maille][0]), style[maille][1])
    encrer(bande(meme_camp, 0.5) * (a_qui == 0), carte.rvb(style["libre"][0]), style["libre"][1])
    if prenables:
        tirete = np.clip((0.055 - np.abs((le_long + 5) % 0.2 - 0.1)) * carte.ARETE * metre + 0.5, 0, 1)
        encrer(bande(meme_camp, 1.7) * (meme_camp <= bord) * tirete * contact, teinte_du_tirete(style, moi), 0.95)
    for joueur in set(territoires.values()):
        fonce = meler(carte.rvb(carte.JOUEURS[joueur]), carte.rvb(style["bord"][0]), style["bord"][1])
        encrer(bande(frontiere, 3.6 if joueur == moi else 3.0) * (a_qui == joueur), fonce)
        encrer(bande(frontiere, 0.7) * (a_qui == joueur), carte.rvb(style["reserve"][0]), style["reserve"][1])
    return image


def apercu(style, moi):
    """Le morceau de carte de la page des couleurs ; sans joueur, ses trois tuiles sont libres."""
    return composer(style, dict.fromkeys(TUILES_DE_L_APERCU, moi) if moi else {}, "masse", prenables=False)[100:1000]


def fichiers_des_couleurs():
    """Chaque image non versionnée : son fichier, son mode, son genre, son joueur (aucun : l'aperçu avant tout choix)."""
    cas = [*product(STYLES, ("carte", "apercu"), carte.JOUEURS), *product(STYLES, ("apercu",), (None,))]
    return {ICI / "ressources" / "couleurs" / f"{genre}-{mode}-{moi or 'libre'}.webp": (mode, genre, moi) for mode, genre, moi in cas}


def peindre_une_couleur(travail):
    fichier, (mode, genre, moi) = travail
    style = STYLES[mode]
    image = apercu(style, moi) if genre == "apercu" else composer(style, territoires_pour(moi), "masse", moi=moi)
    carte.enregistrer(image, fichier)


def peindre_les_couleurs():
    fichiers = fichiers_des_couleurs()
    next(iter(fichiers)).parent.mkdir(parents=True, exist_ok=True)
    with ProcessPoolExecutor(5) as equipe:  # cinq : chacun tient la scène entière en mémoire
        list(equipe.map(peindre_une_couleur, fichiers.items()))


def peindre_le_bleu():
    for mode, style in STYLES.items():
        for maille, suffixe in (("fil", ""), ("masse", "-masse")):
            carte.enregistrer(composer(style, carte.TERRITOIRES, maille), ICI / "ressources" / f"carte-{mode}{suffixe}.webp")
        carte.enregistrer(apercu(style, MOI), ICI / "ressources" / f"apercu-{mode}.webp")


if __name__ == "__main__":
    peindre_les_couleurs() if "--couleurs" in sys.argv else peindre_le_bleu()
