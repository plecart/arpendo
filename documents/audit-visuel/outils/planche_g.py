"""Planche de contrôle de la direction g : python outils/planche_g.py clair sortie.png ecran1,ecran2,… [360x800]"""
import sys
from pathlib import Path

from PIL import Image

mode, sortie, noms, taille = sys.argv[1], sys.argv[2], sys.argv[3].split(","), (sys.argv[4:] or ["461x1024"])[0]
source = Path(__file__).resolve().parents[1] / "captures" / "directions" / "g"
images = [Image.open(source / f"{n}-{mode}-{taille}.webp").convert("RGB").resize((390, 866), Image.LANCZOS) for n in noms]
colonnes = min(6, len(images))
planche = Image.new("RGB", (colonnes * 398, -(-len(images) // colonnes) * 874), (90, 90, 90))
for k, image in enumerate(images):
    planche.paste(image, (k % colonnes * 398, k // colonnes * 874))
planche.save(sortie)
