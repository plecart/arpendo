"""Tire la carte de la direction « f — Tirage » : la vraie carte du téléphone, imprimée en trois encres.

    python tirer_la_carte.py                # carte-clair.webp et carte-sombre.webp, 1080 de large
    python tirer_la_carte.py --essai x.png --mode clair     # un essai, sans toucher aux deux fichiers

Part de outils/carte.py (surfaces de la capture, territoires, caméra), qu'il ne modifie pas. La ville est
celle du SDK, sans retouche : ni cour retirée, ni boulevard fondu. Ce qui change : le sol et la rue ne font
qu'une teinte ; le mur s'efface au loin ; la tuile de chaque pixel se lit AU SOL, toits compris ; l'eau est en
lignes de près, en aplat au loin ; un trait d'encre sépare deux joueurs ; un point évidé marque chaque tuile libre voisine. Seul le bas,
que l'attribution masquait sur la capture, est complété à la main.
"""

import argparse
import sys
from functools import lru_cache
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ICI = Path(__file__).resolve().parent
sys.path.insert(0, str(ICI.parents[1] / "outils"))
import carte  # noqa: E402

SOL, EAU, TOIT, MUR, RUE = range(5)
LARGE, HAUT = 1080, 2400
TRAIT = 3.0  # dp, entre deux joueurs
TRAIT_LIBRE = 2.0  # dp, entre un joueur et le terrain libre
RESERVE = 1.6  # dp de papier laissés nus à l'intérieur de MA limite
JOINT = 1.1  # dp de papier entre deux tuiles d'un même joueur
DECALAGE = 0.7  # dp : l'encre noire tombe un peu à côté de l'encre de couleur
POINT = 0.21  # largeur du point évidé d'une tuile libre voisine, en part de la tuile
ANNEAU = 0.075  # épaisseur de son trait, en part de la tuile
LOIN, PRES = 260, 1150  # lignes de la capture entre lesquelles le mur passe de la teinte du toit à la sienne
EAU_LOIN, EAU_PRES = 180, 420  # lignes entre lesquelles les lignes d'eau remplacent l'aplat
FIN = 2  # le tirage se calcule deux fois plus fin, puis se réduit : les bords sont lissés
MOI = 7

ENCRES = {
    "clair": {
        "papier": "#FDFBF6", "encre": "#1A1D18",
        "fond": {TOIT: "#E1DAC9", MUR: "#B7B09E", RUE: "#FDFBF6"},
        "eau": ("#E6EADF", "#5E7A64"),
        "rue_prise": 0.46, "mur_pris": 0.22,
    },
    "sombre": {
        "papier": "#EDEAE0", "encre": "#0B0D0B",
        "fond": {TOIT: "#2A302A", MUR: "#424A42", RUE: "#101310"},
        "eau": ("#101511", "#5F7D62"),
        "rue_prise": 0.46, "mur_pris": 0.26,
    },
}


def rvb(hexa):
    return carte.rvb(hexa)


def meler(a, b, part):
    """La couleur a, avec « part » de b."""
    return rvb(a) * (1 - part) + rvb(b) * part


def _finir_le_bas(surface):
    """La capture est masquée sous l'attribution : on y prolonge les rues du bas, relevées à l'œil."""
    haut = 2308
    zone = Image.fromarray(np.full((HAUT - haut, LARGE), TOIT, dtype="uint8"))
    trace = ImageDraw.Draw(zone)
    for (x0, y0), (x1, y1), epais in [((146, 2308), (70, 2404), 34), ((362, 2300), (366, 2404), 42),
                                      ((562, 2300), (586, 2404), 30), ((672, 2300), (590, 2404), 34),
                                      ((712, 2300), (712, 2404), 42)]:
        trace.line([(x0, y0 - haut), (x1, y1 - haut)], fill=RUE, width=epais)
    bas = surface[haut:].copy()
    bas[:, :810] = np.asarray(zone)[:, :810]
    bas[68:, 940:] = TOIT  # la mention « Development Build » de la capture
    surface[haut:] = bas
    return surface


@lru_cache(maxsize=1)
def surfaces():
    """La ville brute. Le sol et la rue ne font qu'un : le boulevard et ses trottoirs se lisent d'un seul tenant."""
    s = _finir_le_bas(carte.scene()["surface"].copy())
    s[s == SOL] = RUE
    return s


@lru_cache(maxsize=1)
def fines():
    """La surface de chaque pixel, deux fois plus fine, bords lissés."""
    s = surfaces()
    meilleur, choix = None, None
    for n in range(5):
        plan = Image.fromarray(np.where(s == n, 255, 0).astype("uint8"))
        plan = plan.resize((LARGE * FIN, HAUT * FIN), Image.BICUBIC).filter(ImageFilter.GaussianBlur(2.5))
        plan = np.asarray(plan).astype("int16")
        if meilleur is None:
            meilleur, choix = plan, np.zeros(plan.shape, dtype="uint8")
        else:
            mieux = plan > meilleur
            choix[mieux] = n
            meilleur = np.maximum(meilleur, plan)
    return choix


@lru_cache(maxsize=1)
def au_sol():
    """Pour chaque pixel fin, le point du sol visé : mètres, tuile, voisine la plus proche, distance au bord."""
    v, u = np.mgrid[0:HAUT * FIN, 0:LARGE * FIN]
    x = ((u + 0.5) / FIN - 540) / carte.FOCALE
    y = ((v + 0.5) / FIN - 1200) / carte.FOCALE
    c, s = np.cos(carte.INCLINAISON), np.sin(carte.INCLINAISON)
    t = carte.DISTANCE * s / (y * c + s)
    est, nord = t * x, -carte.DISTANCE * c + t * (c - y * s)
    q, r, vq, vr, bord = carte._hexagones(est, nord)
    cr, sr = np.cos(carte.ROTATION), np.sin(carte.ROTATION)
    gx, gy = (est * cr + nord * sr) / carte.ARETE, (nord * cr - est * sr) / carte.ARETE
    dx, dy = gx - (np.sqrt(3) * q + np.sqrt(3) / 2 * r), gy - 1.5 * r
    echelle = carte.FOCALE / t  # pixels de la capture par mètre, de côté
    return {"est": est, "nord": nord, "q": q, "r": r, "vq": vq, "vr": vr, "bord": bord,
            "echelle": echelle,
            # 0 au centre de la tuile, 1 sur son bord : un hexagone plus petit, posé au sol.
            "coeur": np.maximum(np.abs(dx), np.abs(dx) / 2 + np.abs(dy) * np.sqrt(3) / 2) / (np.sqrt(3) / 2)}


def voisines(territoires, qui):
    """Les tuiles libres qui touchent celles d'un joueur."""
    prises = {tuple(int(n) for n in cle.split(",")): c for cle, c in territoires.items()}
    pas = [(1, 0), (0, 1), (-1, 1), (-1, 0), (0, -1), (1, -1)]
    return {(q + a, r + b) for (q, r), c in prises.items() if c == qui for a, b in pas} - set(prises)


def tirer(mode):
    e = ENCRES[mode]
    s, g = fines(), au_sol()
    papier, encre = rvb(e["papier"]), rvb(e["encre"])
    nu = rvb(e["fond"][RUE])  # le papier nu : crème le jour, noir la nuit
    territoires = carte.TERRITOIRES
    a_qui = carte._proprietaires(g["q"], g["r"], territoires)
    chez = carte._proprietaires(g["vq"], g["vr"], territoires)
    image = np.zeros(s.shape + (3,), dtype="float32")
    for n, couleur in e["fond"].items():
        image[s == n] = rvb(couleur)
    # Le mur donne leur épaisseur aux îlots de près ; au loin, il rejoint la teinte du toit, sinon il grouille.
    ligne_image = np.arange(HAUT * FIN)[:, None, None] / FIN
    proche = np.clip((ligne_image - LOIN) / (PRES - LOIN), 0, 1)

    def poser_les_murs(ou, toit, mur):
        image[ou] = (toit + (mur - toit) * proche * np.ones(s.shape + (1,), dtype="float32"))[ou]

    poser_les_murs(s == MUR, rvb(e["fond"][TOIT]), rvb(e["fond"][MUR]))
    dp = carte.DP * FIN
    # L'eau : des lignes d'encre horizontales, posées au sol ; au loin, la teinte moyenne des lignes, en aplat.
    metres = 5.0 * 2 ** np.clip(np.round(np.log2(1.55 / g["echelle"])), 0, 3)
    ligne = np.abs((g["nord"] / metres) % 1 - 0.5) > 0.30
    nettete = np.clip((ligne_image - EAU_LOIN) / (EAU_PRES - EAU_LOIN), 0, 1)
    encrage = (0.4 * (1 - nettete) + ligne[..., None] * nettete)[s == EAU]
    image[s == EAU] = rvb(e["eau"][0]) * (1 - encrage) + rvb(e["eau"][1]) * encrage
    # Le territoire : l'encre du joueur, plus claire sur la rue, plus foncée sur les murs.
    for n in set(territoires.values()):
        teinte, chez_lui = rvb(carte.JOUEURS[n]), a_qui == n
        image[chez_lui] = teinte
        poser_les_murs(chez_lui & (s == MUR), teinte, teinte * (1 - e["mur_pris"]) + encre * e["mur_pris"])
        image[chez_lui & (s == RUE)] = teinte * (1 - e["rue_prise"]) + nu * e["rue_prise"]
        image[chez_lui & (s == EAU) & ligne] = teinte * 0.7 + encre * 0.3
    # Les traits, par-dessus tout : ni la rue ni le toit ne les coupe.
    pente = np.median(np.hypot(*np.gradient(g["bord"])), axis=1, keepdims=True)
    bord = g["bord"] / np.maximum(pente, 1e-6)
    limite = a_qui != chez
    image[(a_qui > 0) & ~limite & (bord < JOINT * dp / 2)] = nu
    image[limite & (a_qui == MOI) & (bord < (TRAIT / 2 + RESERVE) * dp)] = papier
    noir = limite & (bord < np.where((a_qui > 0) & (chez > 0), TRAIT, TRAIT_LIBRE) * dp / 2)
    ecart = round(DECALAGE * dp)
    decale = np.zeros_like(noir)
    decale[ecart:, ecart:] = noir[:-ecart, :-ecart]
    image[decale] = encre
    # Un point évidé au centre de chaque tuile libre voisine : la place y est, l'encre pas encore.
    for q, r in voisines(territoires, MOI):
        ici = (g["q"] == q) & (g["r"] == r)
        for rayon, teinte in ((POINT + 0.03, papier), (POINT, rvb(carte.JOUEURS[MOI])), (POINT - ANNEAU, papier)):
            image[ici & (g["coeur"] < rayon)] = teinte
    return Image.fromarray(np.clip(image, 0, 255).astype("uint8")).resize((LARGE, HAUT), Image.LANCZOS)


if __name__ == "__main__":
    lecteur = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    lecteur.add_argument("--essai")
    lecteur.add_argument("--mode", default="clair", choices=ENCRES)
    options = lecteur.parse_args()
    if options.essai:
        tirer(options.mode).save(options.essai)
    else:
        for mode in ENCRES:
            tirer(mode).save(ICI / f"carte-{mode}.webp", quality=90, method=6)
