"""Mesures de l'expérience sur l'Accueil : python mesures.py (les PNG du dossier, plus les deux captures de l'app).

vide      part de l'image couverte par sa couleur la plus fréquente
carré     côté du plus grand carré sans aucun détail, en part de la largeur
vibrance  chroma OKLab moyenne x 1000 (0 = gris)
force     écart-type de la clarté OKLab x 100, image floutée (ce qui reste l'oeil plissé)
bas       la même force, sur la seule moitié basse
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

ICI = Path(__file__).parent
CAPTURES = ICI.parent.parent / "captures"


def oklab(image):
    c = np.asarray(image, dtype=float) / 255
    c = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
    lms = c @ np.array([[0.4122214708, 0.2119034982, 0.0883024619], [0.5363325363, 0.6806995451, 0.2817188376], [0.0514459929, 0.1073969566, 0.6299787005]])
    return np.cbrt(lms) @ np.array([[0.2104542553, 1.9779984951, 0.0259040371], [0.7936177850, -2.4285922050, 0.7827717662], [-0.0040720468, 0.4505937099, -0.8086757660]])


def plus_grand_carre(plein):
    haut = np.zeros(plein.shape, dtype=int)
    for y in range(plein.shape[0]):
        for x in range(plein.shape[1]):
            if not plein[y, x]:
                haut[y, x] = 1 + (min(haut[y - 1, x], haut[y, x - 1], haut[y - 1, x - 1]) if x and y else 0)
    return haut.max()


def mesurer(chemin):
    image = Image.open(chemin).convert("RGB").resize((720, 1600), Image.LANCZOS)
    pixels = np.asarray(image)
    _, compte = np.unique(pixels.reshape(-1, 3), axis=0, return_counts=True)
    gris = np.asarray(image.convert("L"), dtype=int)
    bord = np.zeros(gris.shape, dtype=bool)
    bord[:, 1:] |= abs(np.diff(gris, axis=1)) > 3
    bord[1:] |= abs(np.diff(gris, axis=0)) > 3
    detail = bord.reshape(200, 8, 90, 8).any(axis=(1, 3))
    lab = oklab(pixels)
    flou = oklab(image.filter(ImageFilter.GaussianBlur(20)))[..., 0]
    return (
        compte.max() / compte.sum() * 100,
        plus_grand_carre(detail) / 90 * 100,
        np.hypot(lab[..., 1], lab[..., 2]).mean() * 1000,
        flou.std() * 100,
        flou[860:].std() * 100,
    )


images = [CAPTURES / "telephone/accueil-repos-clair.webp", CAPTURES / "unity/accueil-repos-clair.webp"]
images += [ICI / f"{v}.webp" for v in "temoin aplat aplat-beige aplat-encre aplat-bleu blocs typo vide fonds trait cumul-aplat-trait territoire".split()]
print(f"{'image':<32}{'vide %':>8}{'carré %':>9}{'vibrance':>10}{'force':>8}{'bas':>7}")
for chemin in images:
    print(f"{chemin.parent.name + '/' + chemin.stem:<32}" + "{:>8.1f}{:>9.0f}{:>10.1f}{:>8.1f}{:>7.1f}".format(*mesurer(chemin)))
