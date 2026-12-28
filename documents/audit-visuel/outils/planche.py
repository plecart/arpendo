"""Monte une planche de contrôle : les écrans d'une direction côte à côte, à hauteur égale.

Usage
    python planche.py a clair sortie.png [connexion,pseudo,accueil,couleur,jeu,partie,inviter,parametres,cgu,suppression]
"""

import sys
from pathlib import Path

from PIL import Image

CAPTURES = Path(__file__).resolve().parents[1] / "captures" / "directions"
ECRANS = "connexion,pseudo,accueil,couleur,jeu,partie,inviter,parametres,cgu,suppression"
HAUTEUR = 1000

direction, mode, sortie = sys.argv[1:4]
noms = (sys.argv[4] if len(sys.argv) > 4 else ECRANS).split(",")
images = [Image.open(CAPTURES / direction / f"{nom}-{mode}.png").convert("RGB") for nom in noms]
images = [i.resize((round(i.width * HAUTEUR / i.height), HAUTEUR), Image.LANCZOS) for i in images]
planche = Image.new("RGB", (sum(i.width + 14 for i in images), HAUTEUR), (120, 120, 120))
x = 0
for image in images:
    planche.paste(image, (x, 0))
    x += image.width + 14
planche.save(sortie)
