"""La carte de la direction « Balisage », sur la vraie carte capturée (outils/carte.py).

    python carte_balisage.py                 # carte-clair.webp, carte-sombre.webp, apercu-*.webp…
    python carte_balisage.py --essai DOSSIER # images rapides

Après le jury, la ville n'est plus redessinée : les immeubles sont ceux de la capture, un par un. Restent deux réglages
que le SDK offre par classe de voie (filtre et largeur) et ce qu'un shader sans éclairage sait faire :
1. régler les voies : les files d'un boulevard se touchent, les voies de service les plus minces ne sont pas dessinées ;
2. peindre : la couleur du joueur est exacte sur les toits, plus claire dans les rues, un cran plus foncée sur les murs ;
3. baliser : « mon » territoire porte deux traits à l'intérieur de sa limite, celui des autres un seul.
La couleur se lit au sol, sur le rayon de la caméra : une limite reste droite quand elle passe sur un toit.
"""
import argparse
import sys
from functools import lru_cache
from pathlib import Path

import cv2
import numpy as np
from PIL import Image

ICI = Path(__file__).resolve().parent
sys.path.insert(0, str(next(p for p in (ICI.parents[2] / "outils", Path("E:/Projets/Arpendo/documents/audit-visuel/outils")) if p.is_dir())))
import carte  # noqa: E402

M = 0.25                                             # mètres par case du sol
EST, NORD = (-256.0, 256.0), (-320.0, 624.0)
S, C, D, F = np.sin(carte.INCLINAISON), np.cos(carte.INCLINAISON), carte.DISTANCE, carte.FOCALE
# Un trait clair ne se voit pas sur une couleur claire (2,0 pour 1 sur le pomme) : ces quatre-là reçoivent un trait vert sombre.
CLAIRES, TRAIT_SOMBRE = (1, 4, 6, 8), carte.rvb("#052D11")


def meler(a, b, part):
    a, b = (carte.rvb(x) if isinstance(x, str) else np.asarray(x, float) for x in (a, b))
    return a * (1 - part) + b * part


FONDS = {
    # rue : là où l'on marche, le plus clair le jour. ilot : le plus grand aplat, un cran plus foncé.
    False: {"rue": "#FDFBF6", "sol": meler("#F1EDE2", "#C7C3B5", 0.18), "ilot": meler("#F1EDE2", "#C7C3B5", 0.64),
            "mur": meler("#C7C3B5", "#5C6157", 0.26), "eau": meler(meler("#E8EFE9", "#3B6DF4", 0.14), "#5C6157", 0.20),
            "parc": meler("#C7C3B5", "#123D1E", 0.42), "parc_sol": meler("#F1EDE2", "#C7C3B5", 0.35),
            "coin": meler("#1A1D18", "#123D1E", 0.5), "lisere": "#FDFBF6", "rue_a": 0.27, "sol_a": 0.20, "mur_a": 0.80},
    True: {"rue": meler("#3A403A", "#9CA096", 0.04), "sol": meler("#1A1E1A", "#3A403A", 0.52), "ilot": meler("#1A1E1A", "#3A403A", 0.03),
           "mur": "#101310", "eau": meler("#101310", "#56C4CA", 0.24), "parc": meler("#1A1E1A", "#C9F7BE", 0.18),
           "parc_sol": meler("#1A1E1A", "#3A403A", 0.35), "coin": "#C9F7BE", "lisere": "#EDEAE0",
           "rue_a": 0.22, "sol_a": 0.16, "mur_a": 0.72},
}


@lru_cache(maxsize=1)
def au_sol():
    est, nord = np.meshgrid(np.arange(EST[0], EST[1], M) + M / 2, np.arange(NORD[1], NORD[0], -M) - M / 2)
    return est, nord


def vers_image(est, nord, hauteur=0.0):
    k = (nord + D * C) / (D * S - hauteur)
    y = (C - k * S) / (k * C + S)
    t = (D * S - hauteur) / (y * C + S)
    return ((est / t) * F + 539.5).astype("float32"), (y * F + 1199.5).astype("float32")


def ouvrir(masque, metres, quoi):
    n = int(round(metres / M)) | 1
    return cv2.morphologyEx(masque, quoi, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (n, n)))


def sans_petits(masque, aire):
    n, noms, stats, _ = cv2.connectedComponentsWithStats(masque)
    garder = stats[:, cv2.CC_STAT_AREA] * M * M >= aire
    garder[0] = False
    return garder[noms].astype("uint8")


@lru_cache(maxsize=1)
def voies():
    """Au sol : les voies après réglage du SDK, et le seul parc sûr. 1 = dessiné."""
    est, nord = au_sol()
    lu = cv2.remap(carte.scene()["surface"].astype("float32"), *vers_image(est, nord), cv2.INTER_NEAREST, borderValue=0)
    route = (lu == 4).astype("uint8")
    # Une voie de moins de 1,5 m à l'image, ou isolée, est une voie de service : filtre par classe.
    gardee = sans_petits(ouvrir(route, 1.5, cv2.MORPH_OPEN), 120)
    # Les files d'un même boulevard se touchent : largeur par classe.
    rue = ouvrir(gardee, 7, cv2.MORPH_CLOSE)
    parc = np.zeros_like(rue)
    # Le SDK distingue les parcs ; la capture, non. Un seul est sûr ici : le jardin carré, en haut à droite.
    parc[(np.abs((est - 197) * 0.78 + (nord - 551) * 0.62) < 46) & (np.abs((nord - 551) * 0.78 - (est - 197) * 0.62) < 46)] = 1
    return {"rue": rue.astype("float32"), "parc": parc.astype("float32")}


@lru_cache(maxsize=1)
def ville():
    """La surface de chaque pixel de la capture, contours adoucis : 0 sol, 1 eau, 2 toit, 3 mur, 4 route."""
    surface = carte.scene()["surface"]
    grand = [cv2.GaussianBlur(cv2.resize((surface == k).astype("float32"), None, fx=2, fy=2, interpolation=cv2.INTER_LINEAR), (0, 0), 1.5)
             for k in range(5)]
    return np.stack(grand).argmax(axis=0).astype("uint8")


def prendre(champ, u, v, mode=cv2.INTER_LINEAR):
    return cv2.remap(champ, u.astype("float32"), v.astype("float32"), mode, borderMode=cv2.BORDER_REFLECT)


def sommets(q, r):
    x, y = np.sqrt(3) * q + np.sqrt(3) / 2 * r, 1.5 * r
    a = np.radians(30 + 60 * np.arange(6))
    sx, sy = (x + np.cos(a)) * carte.ARETE, (y + np.sin(a)) * carte.ARETE
    c, s = np.cos(carte.ROTATION), np.sin(carte.ROTATION)
    return np.stack([sx * c - sy * s, sx * s + sy * c], axis=1)


def champs_du_jeu(territoires, moi, en_reprise):
    """Au sol : le propriétaire, la distance à sa limite, la distance au trait entre tuiles, les coins des tuiles libres."""
    est, nord = au_sol()
    q, r, vq, vr, bord = carte._hexagones(est, nord)
    qui, voisin = carte._proprietaires(q, r, territoires), carte._proprietaires(vq, vr, territoires)
    limite = np.zeros_like(bord, "float32")
    for couleur in set(territoires.values()):
        limite += np.where(qui == couleur, cv2.distanceTransform((qui == couleur).astype("uint8"), cv2.DIST_L2, 5) * M, 0)
    maille = np.where(qui == voisin, bord, 99).astype("float32")
    coins = np.zeros(bord.shape, "uint8")
    miennes = [tuple(map(int, k.split(","))) for k, v in territoires.items() if v == moi]
    loin = lambda a, b: max(abs(a[0] - b[0]), abs(a[1] - b[1]), abs(a[0] + a[1] - b[0] - b[1]))
    libres = [(a, b) for a in range(-6, 7) for b in range(-6, 7) if f"{a},{b}" not in territoires]
    cle = lambda point: tuple(np.round(point))
    a_prendre = {cle(s) for t in libres if min(loin(t, m) for m in miennes) == 1 for s in sommets(*t)}
    # Trois petites branches à chaque coin d'une tuile à prendre, jamais le long d'une tuile déjà prise.
    branches = set()
    for a, b in libres:
        s = sommets(a, b)
        for i, (da, db) in enumerate(((0, 1), (-1, 1), (-1, 0), (0, -1), (1, -1), (1, 0))):
            if f"{a + da},{b + db}" in territoires:
                continue
            for debut, fin in ((s[i], s[(i + 1) % 6]), (s[(i + 1) % 6], s[i])):
                if cle(debut) in a_prendre:
                    branches.add(tuple(np.round(np.r_[debut, (fin - debut) / np.linalg.norm(fin - debut)], 1)))
    for ex, ny, dx, dy in branches:
        p = [(int((ex + dx * t - EST[0]) / M * 16), int((NORD[1] - ny - dy * t) / M * 16)) for t in (0, 24)]
        cv2.line(coins, p[0], p[1], 255, int(2.0 / M), cv2.LINE_AA, 4)
    reprise = np.zeros(bord.shape, "uint8")
    for cle in en_reprise:
        a, b = map(int, cle.split(","))
        reprise[(q == a) & (r == b)] = 1
    return {"qui": qui.astype("float32"), "limite": limite.astype("float32"), "maille": maille,
            "coins": np.where(qui == 0, coins, 0).astype("float32") / 255, "reprise": reprise.astype("float32")}


def composer(sombre=False, territoires=None, moi=7, en_reprise=(), cadre=(0, 0, 1080, 2400)):
    territoires = carte.TERRITOIRES if territoires is None else territoires
    fond = {k: (carte.rvb(v) if isinstance(v, str) else v) for k, v in FONDS[sombre].items()}
    jeu, sol = champs_du_jeu(territoires, moi, en_reprise), voies()
    x0, y0, x1, y1 = cadre
    u, v = np.meshgrid((np.arange((x1 - x0) * 2) + 0.5) / 2 + x0, (np.arange((y1 - y0) * 2) + 0.5) / 2 + y0)
    x, y = (u - 540) / F, (v - 1200) / F
    t = D * S / (y * C + S)
    est, nord = t * x, -D * C + t * (C - y * S)
    gu, gv = (est - EST[0]) / M - 0.5, (NORD[1] - nord) / M - 0.5
    lire = lambda champ, mode=cv2.INTER_LINEAR: prendre(champ, gu, gv, mode)
    # --- la ville, telle que le SDK la donne
    surface = ville()[y0 * 2:y1 * 2, x0 * 2:x1 * 2]
    toit, mur, eau = surface == 2, surface == 3, surface == 1
    au_ras = ~toit & ~mur & ~eau
    rue = au_ras & (lire(sol["rue"]) > 0.5)
    parc = au_ras & ~rue & (lire(sol["parc"]) > 0.5)
    image = np.broadcast_to(fond["sol"], (*u.shape, 3)).copy()
    hachure = np.mod(est * 0.82 + nord * 0.57, 7.0) < 2.4
    for masque, couleur in ((parc, fond["parc_sol"]), (parc & hachure, fond["parc"]), (eau, fond["eau"]), (rue, fond["rue"]), (mur, fond["mur"]), (toit, fond["ilot"])):
        image[masque] = couleur
    # --- la peinture
    qui = lire(jeu["qui"], cv2.INTER_NEAREST).astype(int)
    pris = qui > 0
    teinte = np.stack([carte.rvb(carte.JOUEURS.get(i, "#000000")) for i in range(11)])[qui]
    traits = np.stack([TRAIT_SOMBRE if i in CLAIRES else fond["lisere"] for i in range(11)])[qui]
    peint = teinte.copy()
    for masque, part in ((rue, fond["rue_a"]), (au_ras & ~rue, fond["sol_a"])):
        peint[masque] = teinte[masque] * (1 - part) + fond["lisere"] * part
    peint[mur] = teinte[mur] * fond["mur_a"]
    reprise = (lire(jeu["reprise"], cv2.INTER_NEAREST) > 0) & (np.mod(est * 0.64 - nord * 0.77, 13.0) < 4.6)
    peint[reprise] = peint[reprise] * 0.56 + traits[reprise] * 0.44
    maille = pris & (lire(jeu["maille"]) < 0.85)
    peint[maille] = peint[maille] * 0.62
    # Le double trait de « mon » territoire, le trait simple des autres : francs, de largeur égale.
    d = lire(jeu["limite"])
    mien = (qui == moi) & (((d > 1.8) & (d < 4.8)) | ((d > 7.6) & (d < 10.6)))
    autre = pris & (qui != moi) & (d > 1.8) & (d < 4.4)
    peint[mien] = traits[mien]
    peint[autre] = peint[autre] * 0.35 + traits[autre] * 0.65
    image[pris] = peint[pris]
    coins = (lire(jeu["coins"]) * (0.72 if not sombre else 0.62))[..., None]
    image = image * (1 - coins) + fond["coin"] * coins
    return cv2.resize(image, (x1 - x0, y1 - y0), interpolation=cv2.INTER_AREA)


def ecrire(image, sortie, qualite=86):
    Image.fromarray(np.clip(image, 0, 255).astype("uint8")).save(sortie, **({"quality": qualite, "method": 6} if str(sortie).endswith(".webp") else {}))


if __name__ == "__main__":
    analyseur = argparse.ArgumentParser()
    analyseur.add_argument("--essai", help="dossier où écrire en PNG, sans toucher aux images de la direction")
    analyseur.add_argument("--seulement", default="", help="carte, apercu, prise, reprise, dix")
    options = analyseur.parse_args()
    dossier, ext = (Path(options.essai), "png") if options.essai else (ICI, "webp")
    voulu = lambda nom: not options.seulement or nom in options.seulement.split(",")
    trois = {"0,1": 7, "0,2": 7, "-1,2": 7}      # entières dans le cadre de l'aperçu
    for sombre in (False, True):
        mode = "sombre" if sombre else "clair"
        if voulu("carte"):
            ecrire(composer(sombre), dossier / f"carte-{mode}.{ext}")
        if voulu("apercu"):
            ecrire(composer(sombre, trois, cadre=(0, 437, 1080, 1077)), dossier / f"apercu-{mode}.{ext}")
    # La prise d'une tuile, pour la planche : la même vue, sans puis avec la tuile du joueur.
    if voulu("prise"):
        sans = {k: v for k, v in carte.TERRITOIRES.items() if k != "0,0"}
        for nom, territoires in (("avant", sans), ("apres", carte.TERRITOIRES)):
            ecrire(composer(False, territoires, cadre=(0, 880, 1080, 1560)), dossier / f"prise-{nom}.{ext}")
    # Une tuile en délai de reprise : sur la planche seulement, ce n'est pas l'état du scénario commun.
    if voulu("reprise"):
        ecrire(composer(False, en_reprise=("1,-1",), cadre=(0, 1240, 1080, 1920)), dossier / f"reprise.{ext}")
    # La même tuile dans les dix couleurs : le double trait doit se voir sur chacune.
    if voulu("dix"):
        dix = [composer(False, {"0,1": i}, moi=i, cadre=(385, 650, 925, 1090))[::2, ::2] for i in range(1, 11)]
        ecrire(np.vstack([np.hstack(dix[:5]), np.hstack(dix[5:])]), dossier / f"dix-couleurs.{ext}")
