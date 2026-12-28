"""Les petites images de la direction « Maquette » : le grain du carton et le logo Mapbox détouré.

Usage
    python faire_ressources.py      # écrit grain.png, mapbox-clair.png et mapbox-sombre.png à côté de ce fichier

- grain.png : 256 × 256, se répète sans raccord, affiché à 128 dp. Des mouchetures sombres et claires, et quelques
  fibres : il se pose par-dessus toutes les surfaces, en clair comme en sombre.
- mapbox-*.png : le logo « mapbox » recadré dans la capture sombre du téléphone (CONTRAT.md), rendu transparent pour
  se poser sur le papier de la lèvre : encre sombre en clair, crème en sombre. Le tracé n'est pas retouché.
"""

from pathlib import Path

import numpy as np
from PIL import Image

ICI = Path(__file__).resolve().parent
CAPTURES = ICI.parents[1] / "captures" / "telephone"


def _flou(champ, tours=1):
    for _ in range(tours):
        champ = (champ + np.roll(champ, 1, 0) + np.roll(champ, -1, 0) + np.roll(champ, 1, 1) + np.roll(champ, -1, 1)) / 5
    return champ


def grain(cote=256, graine=7):
    hasard = np.random.default_rng(graine)
    fin = _flou(hasard.normal(size=(cote, cote)), 1)
    gros = _flou(hasard.normal(size=(cote, cote)), 6)
    champ = fin / fin.std() * 0.55 + gros / gros.std() * 0.45
    # Les fibres : de courts traits presque horizontaux.
    for _ in range(360):
        x, y, long = hasard.integers(0, cote), hasard.integers(0, cote), hasard.integers(3, 9)
        pente, signe = hasard.normal(0, 0.25), hasard.choice([-1.0, 1.0])
        for pas in range(long):
            champ[int(y + pas * pente) % cote, (x + pas) % cote] += signe * 1.6
    # Les mouchetures : des points isolés, plus marqués.
    for _ in range(180):
        x, y, signe = hasard.integers(0, cote), hasard.integers(0, cote), hasard.choice([-1.0, 1.0])
        champ[y, x] += signe * 3.2
        champ[y, (x + 1) % cote] += signe * 1.6
    force = np.clip(np.abs(champ) - 0.35, 0, None) / 3.2
    image = np.zeros((cote, cote, 4), dtype=np.uint8)
    image[..., :3] = np.where(champ[..., None] > 0, 255, 0)
    # Les points clairs pèsent moitié moins : sur un carton foncé, ils feraient de la poussière.
    image[..., 3] = (np.clip(force * 255 * 0.55, 0, 110) * np.where(champ > 0, 0.5, 1.0)).astype(np.uint8)
    Image.fromarray(image, "RGBA").save(ICI / "grain.png", optimize=True)


def logo_mapbox(mode):
    """Le logo en encre unie et transparence : encre sombre sur le papier clair, crème sur le carton sombre.
    Le tracé vient toujours de la capture SOMBRE : là, le logo est plein. Sur la capture claire il est blanc cerné
    de gris, et n'en garder que le gris donnait des lettres creuses, pâles sur du papier."""
    capture = np.asarray(Image.open(CAPTURES / "jeu-repos-sombre.webp").convert("RGB")).astype(float)
    clarte = capture[2341:2383, 44:164] @ np.array([0.299, 0.587, 0.114])
    plaque = np.median(clarte[:3])
    alpha = np.clip((clarte - plaque) / (clarte.max() - plaque), 0, 1)
    image = np.zeros(clarte.shape + (4,), dtype=np.uint8)
    image[..., :3] = (26, 29, 24) if mode == "clair" else (237, 234, 224)
    image[..., 3] = (alpha * 255).astype(np.uint8)
    Image.fromarray(image, "RGBA").save(ICI / f"mapbox-{mode}.png", optimize=True)


if __name__ == "__main__":
    grain()
    logo_mapbox("clair")
    logo_mapbox("sombre")
