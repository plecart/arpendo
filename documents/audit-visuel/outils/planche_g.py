"""Planche de contrôle de la direction g à 461 × 1024 : python planche_g.py clair sortie.png ecran1,ecran2,…"""
import sys
from pathlib import Path

from PIL import Image

mode, sortie, noms = sys.argv[1], sys.argv[2], sys.argv[3].split(",")
source = Path(__file__).resolve().parents[1] / "captures" / "directions" / "g"
images = [Image.open(source / f"{n}-{mode}-461x1024.png").convert("RGB").resize((390, 866), Image.LANCZOS) for n in noms]
colonnes = min(6, len(images))
planche = Image.new("RGB", (colonnes * 398, -(-len(images) // colonnes) * 874), (90, 90, 90))
for k, image in enumerate(images):
    planche.paste(image, (k % colonnes * 398, k // colonnes * 874))
planche.save(sortie)
