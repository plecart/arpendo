"""Compose l'écran Jeu à partir de la VRAIE carte du téléphone (audit visuel d'Arpendo).

La carte de l'app est faite de cinq couleurs plates (sol, eau, toit, mur, route). Cet outil lit la capture
`captures/telephone/jeu-decentre-clair.webp`, retrouve la surface de chaque pixel, puis la repeint, avec
des territoires posés au sol dans la vraie perspective (caméra du code : zoom 16, 60 degrés sous
l'horizon, champ de 60 degrés ; hexagones d'environ 130 m).

Usage
    python carte.py --style style.json --sortie carte.png [--largeur 1080]
    python carte.py --sombre --sortie carte.png         # le rendu que la spec demande, en sombre

style.json (tout est facultatif, une clé absente garde la valeur de la spec) :
    {
      "fond": {"sol": "#E9E7E1", "eau": "#DCE2E8", "toit": "#E3E0D7", "mur": "#D9D5CA", "route": "#FFFFFF"},
      "joueurs": {"7": "#3B6DF4"},              // par color_id ; défaut : les 10 couleurs de la spec
      "territoires": {"0,0": 7, "1,0": 7},      // "q,r" -> color_id ; défaut : TERRITOIRES ci-dessous
      "opacite_sol": 1.0,  "opacite_toit": 1.0, // part de la couleur du joueur sur le sol, sur les toits
      "facteur_mur": 0.74,                      // clarté d'un mur possédé, par rapport au toit
      "opacite_route": 1.0,                     // sous 1, la couleur du territoire traverse la route
      "contour": {"couleur": "#1A1D18", "opacite": 0.25, "dp": 1},   // limite entre deux propriétaires
      "maille": {"couleur": "#1A1D18", "opacite": 0.0, "dp": 0.5},   // trait entre tuiles d'un même joueur
      "maille_libre": {"couleur": "#1A1D18", "opacite": 0.0, "dp": 0.5}, // trait entre tuiles libres
      "liseré": {"dp": 0, "opacite": 0.0}       // bande intérieure plus soutenue le long d'une frontière
    }

En Python, pour aller plus loin (trame, dégradé au sol, courbes de niveau…) :
    from carte import scene, composer
    s = scene()   # s["surface"] (0 sol, 1 eau, 2 toit, 3 mur, 4 route), s["q"], s["r"], s["est"], s["nord"]
                  # (mètres depuis le centre), s["bord_px"] (distance au bord de la tuile, en pixels)
    image = composer(style, sombre=False)       # tableau numpy (2400, 1080, 3), en flottants 0-255

Le marqueur du joueur se pose au point (540, 1200) de l'image, le centre : (180, 400) en dp. Les zones que
l'interface couvrait sur la capture (attribution, bouton, poignée système) sont rebouchées au plus proche :
approximatives sous l'attribution, en bas à gauche.
"""

import argparse
import json
from functools import lru_cache
from pathlib import Path

import numpy as np
from PIL import Image

ICI = Path(__file__).resolve().parent
CAPTURE = ICI.parent / "captures" / "telephone" / "jeu-decentre-clair.webp"
SURFACES = ("sol", "eau", "toit", "mur", "route")
CLAIR = {"sol": "#E9E7E1", "eau": "#DCE2E8", "toit": "#E3E0D7", "mur": "#D9D5CA", "route": "#FFFFFF"}
SOMBRE = {"sol": "#191D1A", "eau": "#10161C", "toit": "#232722", "mur": "#2E332D", "route": "#3C403C"}
JOUEURS = {1: "#E9878A", 2: "#BD3216", 3: "#A6841D", 4: "#97C425", 5: "#007559",
           6: "#56C4CA", 7: "#3B6DF4", 8: "#BE85F9", 9: "#773B95", 10: "#EB31A5"}

# Le même scénario pour toutes les directions : le joueur est bleu (7), au centre ; trois autres l'entourent.
TERRITOIRES = {
    "0,0": 7, "1,0": 7, "0,1": 7, "-1,1": 7, "-1,0": 7, "0,-1": 7, "1,1": 7, "0,2": 7,
    "1,-1": 10, "2,-1": 10, "2,-2": 10, "1,-2": 10, "3,-2": 10, "2,-3": 10,
    "-2,1": 5, "-2,0": 5, "-1,-1": 5, "-2,-1": 5, "-1,-2": 5, "0,-3": 5,
    "-1,2": 3, "-1,3": 3, "-2,3": 3, "2,0": 3, "2,1": 3,
}

DP = 3  # pixels de la capture par dp de l'écran de référence, 360 × 800
FOCALE = 1200 / np.tan(np.radians(30))
DISTANCE = 40075016.686 / 2**16  # mètres, la loi de ProductionDeLaCarte.DistanceDeLaCamera()
INCLINAISON = np.radians(60)
ARETE = 75.0
ROTATION = np.radians(11)
HAUTEUR_DES_TOITS = 12.0
INTERFACE = [(0, 290, 26, 556), (900, 2036, 1052, 2184), (34, 2318, 804, 2400), (950, 2364, 1080, 2400)]


def rvb(hexa):
    return np.array([int(hexa.lstrip("#")[i:i + 2], 16) for i in (0, 2, 4)], dtype=float)


def _surfaces():
    image = np.asarray(Image.open(CAPTURE).convert("RGB")).astype(int)
    ecarts = np.stack([np.abs(image - rvb(CLAIR[nom])).max(axis=2) for nom in SURFACES])
    surface = np.where(ecarts.min(axis=0) <= 2, ecarts.argmin(axis=0), -1)
    for x0, y0, x1, y1 in INTERFACE:
        surface[y0:y1, x0:x1] = -1
    # Un pixel mêlé (lissage des bords) prend la surface d'un voisin sûr.
    while (surface < 0).any():
        avant = surface.copy()
        for axe, pas in ((0, 1), (1, 1), (0, -1), (1, -1)):
            voisin = np.roll(avant, pas, axis=axe)
            surface = np.where((surface < 0) & (voisin >= 0), voisin, surface)
    return surface


def _au_sol(hauteur):
    v, u = np.mgrid[0:2400, 0:1080]
    x, y = (u + 0.5 - 540) / FOCALE, (v + 0.5 - 1200) / FOCALE
    t = (DISTANCE * np.sin(INCLINAISON) - hauteur) / (y * np.cos(INCLINAISON) + np.sin(INCLINAISON))
    return t * x, -DISTANCE * np.cos(INCLINAISON) + t * (np.cos(INCLINAISON) - y * np.sin(INCLINAISON))


def _hexagones(est, nord):
    c, s = np.cos(ROTATION), np.sin(ROTATION)
    x, y = (est * c + nord * s) / ARETE, (nord * c - est * s) / ARETE
    q, r = np.sqrt(3) / 3 * x - y / 3, 2 / 3 * y
    cube = np.stack([q, r, -q - r])
    rond = np.round(cube)
    pire = np.abs(rond - cube).argmax(axis=0)
    for i in range(3):
        autres = rond[(i + 1) % 3] + rond[(i + 2) % 3]
        rond[i] = np.where(pire == i, -autres, rond[i])
    dx = x - (np.sqrt(3) * rond[0] + np.sqrt(3) / 2 * rond[1])
    dy = y - 1.5 * rond[1]
    # La distance aux six côtés ; la plus petite nomme le voisin.
    normales = [(1, 0, (1, 0)), (0.5, np.sqrt(3) / 2, (0, 1)), (-0.5, np.sqrt(3) / 2, (-1, 1)),
                (-1, 0, (-1, 0)), (-0.5, -np.sqrt(3) / 2, (0, -1)), (0.5, -np.sqrt(3) / 2, (1, -1))]
    distances = np.stack([np.sqrt(3) / 2 - (dx * a + dy * b) for a, b, _ in normales])
    cote = distances.argmin(axis=0)
    vq, vr = np.array([n[2][0] for n in normales])[cote], np.array([n[2][1] for n in normales])[cote]
    q, r = rond[0].astype(int), rond[1].astype(int)
    return q, r, q + vq, r + vr, distances.min(axis=0) * ARETE


@lru_cache(maxsize=1)
def scene():
    """La surface, la tuile et la distance au bord de chaque pixel de la capture (1080 × 2400)."""
    surface = _surfaces()
    sol, toit = _au_sol(0.0), _au_sol(HAUTEUR_DES_TOITS)
    en_haut = surface == 2
    est, nord = (np.where(en_haut, haut, bas) for haut, bas in zip(toit, sol))
    q, r, vq, vr, bord = _hexagones(est, nord)
    _, _, _, _, au_sol = _hexagones(*sol)
    pente = np.hypot(*np.gradient(au_sol))
    mediane = np.median(pente, axis=1, keepdims=True)
    return {"surface": surface, "est": est, "nord": nord, "q": q, "r": r, "voisin_q": vq, "voisin_r": vr,
            "bord_px": bord / np.maximum(mediane, 1e-6)}


def _proprietaires(q, r, territoires):
    sortie = np.zeros(q.shape, dtype=int)
    for cle, couleur in territoires.items():
        a, b = (int(n) for n in cle.split(","))
        sortie[(q == a) & (r == b)] = couleur
    return sortie


def _meler(image, masque, couleur, opacite):
    image[masque] = image[masque] * (1 - opacite) + couleur * opacite


def composer(style=None, sombre=False):
    """L'image composée, en flottants 0-255 (2400, 1080, 3)."""
    style = style or {}
    s = scene()
    fond = {**(SOMBRE if sombre else CLAIR), **style.get("fond", {})}
    joueurs = {**JOUEURS, **{int(k): v for k, v in style.get("joueurs", {}).items()}}
    territoires = style.get("territoires", TERRITOIRES)
    a_qui = _proprietaires(s["q"], s["r"], territoires)
    voisin = _proprietaires(s["voisin_q"], s["voisin_r"], territoires)
    image = np.stack([rvb(fond[nom]) for nom in SURFACES])[s["surface"]]
    parts = {0: style.get("opacite_sol", 1.0), 1: style.get("opacite_sol", 1.0), 2: style.get("opacite_toit", 1.0),
             3: 1.0, 4: 1.0 - style.get("opacite_route", 1.0)}
    for couleur in set(territoires.values()):
        for surface, part in parts.items():
            teinte = rvb(joueurs[couleur]) * (style.get("facteur_mur", 0.74) if surface == 3 else 1.0)
            _meler(image, (a_qui == couleur) & (s["surface"] == surface), teinte, part)
    # Les traits passent sous les routes et sous les murs, comme la couche de l'app.
    dessous = s["surface"] < 3
    encre = "#EDEAE0" if sombre else "#1A1D18"
    traits = [("maille_libre", (a_qui == 0) & (voisin == 0), 0.0, 0.5),
              ("maille", (a_qui > 0) & (a_qui == voisin), 0.0, 0.5),
              ("contour", a_qui != voisin, 0.30 if sombre else 0.25, 1.0)]
    lisere = style.get("liseré", style.get("lisere", {}))
    if lisere.get("dp"):
        for couleur in set(territoires.values()):
            bande = (a_qui == couleur) & (a_qui != voisin) & dessous & (s["bord_px"] < lisere["dp"] * DP)
            _meler(image, bande, rvb(joueurs[couleur]), lisere.get("opacite", 1.0))
    for nom, ou, opacite, dp in traits:
        trait = style.get(nom, {})
        largeur = trait.get("dp", dp) * DP / 2
        masque = ou & dessous & (s["bord_px"] < largeur)
        _meler(image, masque, rvb(trait.get("couleur", encre)), trait.get("opacite", opacite))
    return image


def enregistrer(image, sortie, largeur=1080):
    rendu = Image.fromarray(np.clip(image, 0, 255).astype("uint8"))
    if largeur != rendu.width:
        rendu = rendu.resize((largeur, round(rendu.height * largeur / rendu.width)), Image.LANCZOS)
    rendu.save(sortie, **({"quality": 88} if str(sortie).lower().endswith((".webp", ".jpg")) else {}))


if __name__ == "__main__":
    analyseur = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    analyseur.add_argument("--style", help="fichier JSON ; sans lui, le rendu que demande la spec")
    analyseur.add_argument("--sombre", action="store_true", help="part des couleurs sombres du fond")
    analyseur.add_argument("--largeur", type=int, default=1080)
    analyseur.add_argument("--sortie", required=True, help=".png, .webp ou .jpg")
    options = analyseur.parse_args()
    lu = json.loads(Path(options.style).read_text(encoding="utf-8")) if options.style else {}
    enregistrer(composer(lu, options.sombre), options.sortie, options.largeur)
