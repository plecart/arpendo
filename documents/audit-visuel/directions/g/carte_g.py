"""La carte de la direction « g », d'après les choix du mainteneur.

    python carte_g.py              # écrit ressources/carte-{clair,sombre}{,-masse}.webp et apercu-{clair,sombre}.webp
    python carte_g.py --etats      # écrit ressources/cartes/, non versionné : pour chacune des dix couleurs du
                                   # joueur, carte-<mode>-<color_id>.webp et apercu-<mode>-<color_id>.webp ;
                                   # apercu-<mode>-libre.webp, avant tout choix ; et une carte par situation (SITUATIONS)

Même méthode que la direction « a » (carte_a.py : appartenance lue au sol, distance aux six côtés), autre dessin :
- le sol et la rue d'un territoire à la teinte du joueur, la rue un peu plus claire (UX §3.3, choisi à l'essai de #247) ;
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
ALICE, BOB, CHLOE, SAM = 5, 3, 10, 9
SOUS_MES_PIEDS = "0,0"
BORD_QUI_PULSE = 8  # dp, au plus fort de la pulsation ; UX §3.3 en laisse la valeur au téléphone


def deplacer(territoires, dq, dr):
    """La caméra regarde ailleurs : tout le monde glisse d'autant de tuiles."""
    coordonnees = {tuile: tuple(map(int, tuile.split(","))) for tuile in territoires}
    return {f"{q + dq},{r + dr}": territoires[tuile] for tuile, (q, r) in coordonnees.items()}


# Ce que la carte montre dans un état du Jeu : ses territoires, et la tuile dont le bord pulse.
CHEZ_ALICE = {**carte.TERRITOIRES, "0,-1": ALICE, SOUS_MES_PIEDS: ALICE}
PRISE = {**CHEZ_ALICE, SOUS_MES_PIEDS: MOI}
SITUATIONS = {
    "chez-alice": (CHEZ_ALICE, None),  # une tuile d'Alice sous mes pieds
    "prise": (PRISE, None),
    "pulse": (PRISE, SOUS_MES_PIEDS),
    "perte": ({**carte.TERRITOIRES, "0,-1": ALICE, "1,0": CHLOE}, None),  # deux tuiles de moins
    "bilan": ({**carte.TERRITOIRES, "0,-1": ALICE, "-1,0": ALICE, "1,0": CHLOE, "1,1": BOB}, None),  # quatre de moins
    # Chez Alice, et moi hors de l'écran ; Sam remplit la gauche.
    "ailleurs": ({**deplacer(carte.TERRITOIRES, 2, 1), **dict.fromkeys(("-1,1", "-1,2", "-2,2", "-2,3"), SAM)}, None),
    "sans-moi": ({tuile: joueur for tuile, joueur in carte.TERRITOIRES.items() if joueur != MOI}, None),
    "seul": ({tuile: joueur for tuile, joueur in carte.TERRITOIRES.items() if joueur == MOI}, None),
}
# « tirete » : ce qui se mêle à ma couleur, et sa part. Le bleu garde sa teinte écrite, que cette règle rendrait à 2 près sur une
# composante : les cartes versionnées se repeignent ainsi à l'octet.
STYLES = {
    "clair": {
        "fond": {"sol": "#EAE5D8", "eau": "#CCDCE4", "toit": "#E3E0D7", "mur": "#D7D2C5", "route": "#FDFBF6"},
        "sol_possede": (PAPIER, 0.20), "rue_possedee": (PAPIER, 0.18),
        "mur_possede": (ENCRE, 0.20), "bord": (ENCRE, 0.42), "reserve": (PAPIER, 1.0),
        "fil": (PAPIER, 0.62), "masse": (ENCRE, 0.10), "libre": (ENCRE, 0.09), "prenable": (PAPIER, 0.55),
        "tirete": (ENCRE, 0.0), "tirete_du_bleu": "#3B6DF4",
    },
    "sombre": {
        "fond": {"sol": "#1B201B", "eau": "#142F3D", "toit": "#2A302A", "mur": "#171B17", "route": "#3C433C"},
        "sol_possede": (NUIT, 0.25), "rue_possedee": (CRAIE, 0.10),
        "mur_possede": (NUIT, 0.32), "bord": (CRAIE, 0.38), "reserve": (NUIT, 1.0),
        "fil": (CRAIE, 0.45), "masse": (NUIT, 0.22), "libre": (CRAIE, 0.08), "prenable": (MA_COULEUR, 0.14),
        "tirete": (CRAIE, 0.36), "tirete_du_bleu": "#7B9AEB",
    },
}


tuiles = lru_cache(maxsize=1)(tuiles)  # la même géométrie pour toutes les cartes d'un processus


def teinte_du_tirete(style, moi):
    if moi == MOI:
        return carte.rvb(style["tirete_du_bleu"])
    melee, part = style["tirete"]
    return meler(carte.rvb(carte.JOUEURS[moi]), carte.rvb(melee), part)


def territoires_pour(moi):
    """Le même scénario, joué à une autre couleur : le voisin qui la portait prend le bleu, que je quitte."""
    echange = {MOI: moi, moi: MOI}
    return {tuile: echange.get(joueur, joueur) for tuile, joueur in carte.TERRITOIRES.items()}


def composer(style, territoires, maille="fil", prenables=True, moi=MOI, pulse=None):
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
        rue = meler(sol, carte.rvb(style["rue_possedee"][0]), style["rue_possedee"][1])
        couleurs[a_qui == joueur] = np.stack([sol, sol, c, mur, rue])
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
        if pulse and territoires[pulse] == joueur:
            encrer(bande(bord, BORD_QUI_PULSE) * (carte._proprietaires(q, r, {pulse: joueur}) > 0), fonce)
        encrer(bande(frontiere, 0.7) * (a_qui == joueur), carte.rvb(style["reserve"][0]), style["reserve"][1])
    return image


def apercu(style, moi):
    """Le morceau de carte de la page des couleurs ; sans joueur, ses trois tuiles sont libres."""
    return composer(style, dict.fromkeys(TUILES_DE_L_APERCU, moi) if moi else {}, "masse", prenables=False)[100:1000]


def fichiers_des_etats():
    """Chaque image non versionnée : son fichier, son mode, son genre, et ce qu'elle montre — un joueur, une situation, ou « libre »."""
    cas = [*product(STYLES, ("carte",), (*carte.JOUEURS, *SITUATIONS)), *product(STYLES, ("apercu",), (*carte.JOUEURS, "libre"))]
    return {ICI / "ressources" / "cartes" / f"{genre}-{mode}-{quoi}.webp": (mode, genre, quoi) for mode, genre, quoi in cas}


def peindre_un_etat(travail):
    fichier, (mode, genre, quoi) = travail
    style = STYLES[mode]
    if genre == "apercu":
        image = apercu(style, None if quoi == "libre" else quoi)
    elif quoi in SITUATIONS:
        territoires, pulse = SITUATIONS[quoi]
        image = composer(style, territoires, "masse", pulse=pulse)
    else:
        image = composer(style, territoires_pour(quoi), "masse", moi=quoi)
    carte.enregistrer(image, fichier)


def peindre_les_etats():
    fichiers = fichiers_des_etats()
    next(iter(fichiers)).parent.mkdir(parents=True, exist_ok=True)
    with ProcessPoolExecutor(5) as equipe:  # cinq : chacun tient la scène entière en mémoire
        list(equipe.map(peindre_un_etat, fichiers.items()))


def peindre_le_bleu():
    for mode, style in STYLES.items():
        for maille, suffixe in (("fil", ""), ("masse", "-masse")):
            carte.enregistrer(composer(style, carte.TERRITOIRES, maille), ICI / "ressources" / f"carte-{mode}{suffixe}.webp")
        carte.enregistrer(apercu(style, MOI), ICI / "ressources" / f"apercu-{mode}.webp")


if __name__ == "__main__":
    if "--etats" in sys.argv:
        peindre_les_etats()
    else:
        peindre_le_bleu()
