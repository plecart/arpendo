"""Prépare le grain de toile et le logo Mapbox de la direction « Plateau » (python -X utf8 images.py)."""

from pathlib import Path

import numpy as np
from PIL import Image

ICI = Path(__file__).resolve().parent
CAPTURE = ICI.parents[2] / "captures" / "telephone" / "jeu-repos-sombre.webp"


def toile(cote=48, pas=4):
    """Une armure de toile : un fil sur, un fil sous, chaque fil un peu différent. 3 px d'image pour 1 dp."""
    hasard = np.random.default_rng(7)
    y, x = np.mgrid[0:cote, 0:cote]
    chaine, trame = hasard.uniform(.65, 1, cote // pas)[x // pas], hasard.uniform(.65, 1, cote // pas)[y // pas]
    dessus = (x // pas + y // pas) % 2 == 0
    arrondi = np.where(dessus, np.abs(x % pas - 1.5), np.abs(y % pas - 1.5)) / 1.5  # 0 au milieu du fil, 1 au bord
    ton = np.where(dessus, chaine, trame) * (1 - 1.7 * arrondi)                    # clair au milieu, sombre au bord
    image = np.zeros((cote, cote, 4), dtype=np.uint8)
    image[..., :3] = np.where(ton[..., None] > 0, 255, 0)
    image[..., 3] = np.abs(ton) * 255
    Image.fromarray(image, "RGBA").save(ICI / "toile.png", optimize=True)


def mapbox():
    """Le logo blanc de la capture sombre, détouré : la transparence se lit dans la clarté."""
    gris = np.asarray(Image.open(CAPTURE).convert("L").crop((46, 2348, 160, 2378))).astype(float)
    image = np.full((*gris.shape, 4), 255, dtype=np.uint8)
    image[..., 3] = np.clip((gris - 32) / 200 * 255, 0, 255)
    Image.fromarray(image, "RGBA").save(ICI / "mapbox.png", optimize=True)


toile()
mapbox()
