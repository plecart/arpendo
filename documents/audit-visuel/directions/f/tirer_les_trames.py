"""Tire les trames de la direction « f — Tirage » : trames.svg (les anneaux du signe) et le logo Mapbox détouré.

    python tirer_les_trames.py

Le point de trame est un hexagone, sur un réseau d'hexagones : à couverture pleine, les points se touchent et
font l'aplat. Les anneaux du signe gardent leur tracé exact ; leur transparence (0,52 et 0,26) devient une
couverture, qui varie le long de l'anneau. En UI Toolkit, chaque symbole serait une image teintée.
"""

import math
import re
from pathlib import Path

import numpy as np
from PIL import Image

ICI = Path(__file__).resolve().parent
AUDIT = ICI.parents[1]
SIGNE = (AUDIT.parent / "assets" / "signe-arpendo.svg").read_text(encoding="utf-8")
OEUF = re.search(r'<path d="([^"]+)" opacity', SIGNE)[1]
CONTOUR = np.array([[float(n) for n in p.split()] for p in re.findall(r"[ML]([\d. ]+)", OEUF)])
CENTRE, RAYON, TRAIT = np.array([54.0, 51.0]), 19.0, 3.0


def ecart_a_loeuf(p):
    a, b = CONTOUR, np.roll(CONTOUR, -1, axis=0)
    ab = b - a
    t = np.clip(((p - a) * ab).sum(1) / (ab * ab).sum(1), 0, 1)
    return np.hypot(*(p - a - ab * t[:, None]).T).min()


def points(pas, ecart, couverture):
    """Les points de trame d'un anneau, en un seul tracé."""
    h, trace = pas * math.sqrt(3) / 2, []
    for ligne in range(int(66 / h) + 2):
        for colonne in range(int(66 / pas) + 2):
            p = np.array([22 + (colonne + (ligne % 2) / 2) * pas, 20 + ligne * h])
            if ecart(p) > TRAIT / 2 + pas * 0.6:
                continue
            part = couverture(p)
            if part < 0.03:
                continue
            r = pas / math.sqrt(3) * math.sqrt(min(part, 1.0))
            w, d = r * math.sqrt(3) / 2, r / 2
            trace.append(f"M{p[0]:.2f} {p[1] - r:.2f}l{w:.2f} {d:.2f}v{r:.2f}l-{w:.2f} {d:.2f}l-{w:.2f}-{d:.2f}v-{r:.2f}z")
    return "".join(trace)


def penchant(base, angle, bas, haut):
    """La couverture va de « bas » à « haut » (en part de base) dans la direction de l'angle, en degrés."""
    sens = np.array([math.cos(math.radians(angle)), -math.sin(math.radians(angle))])

    def part(p):
        t = ((p - CENTRE) @ sens / 29 + 1) / 2
        return base * (bas + (haut - bas) * min(max(t, 0), 1))
    return part


def symbole(nom, taille, angle, bas, haut, pas_dp=6.5, oeuf=True):
    """Les anneaux du signe, tramés pour une taille de tirage. De tout près, l'anneau extérieur sort du cadre : « oeuf » l'omet."""
    pas = pas_dp * 62 / taille
    anneaux = [("c", '<circle cx="54" cy="51" r="19" fill="none" stroke="#fff" stroke-width="3"/>',
                points(pas, lambda p: abs(np.hypot(*(p - CENTRE)) - RAYON), penchant(0.52, angle, bas, haut)))]
    if oeuf:
        anneaux.append(("o", f'<path d="{OEUF}" fill="none" stroke="#fff" stroke-width="3" stroke-linejoin="round"/>',
                        points(pas, ecart_a_loeuf, penchant(0.34, angle, bas, haut))))
    masques = "".join(f'<mask id="{nom}-{cle}" maskUnits="userSpaceOnUse" x="20" y="18" width="70" height="70">{trait}</mask>'
                      for cle, trait, _ in anneaux)
    traces = "".join(f'<path mask="url(#{nom}-{cle})" d="{trace}"/>' for cle, _, trace in anneaux)
    return f'{masques}<g id="{nom}">{traces}</g>'


def logo_mapbox():
    vue = Image.open(AUDIT / "captures" / "telephone" / "jeu-repos-sombre.webp").convert("L").crop((46, 2346, 162, 2380))
    clair = np.clip((np.asarray(vue).astype(float) - 60) / (225 - 60), 0, 1)
    grand = Image.fromarray((clair * 255).astype("uint8")).resize((116 * 4, 34 * 4), Image.LANCZOS)
    grand = grand.point(lambda n: max(0, min(255, round((n - 78) * 2.4))))
    autour = Image.new("L", (116 * 4 + 40, 34 * 4 + 40))
    autour.paste(grand, (20, 20))
    image = Image.new("RGBA", autour.size, (0, 0, 0, 0))
    image.putalpha(autour)
    image.save(ICI / "logo-mapbox.png", optimize=True)


if __name__ == "__main__":
    (ICI / "trames.svg").write_text(
        '<svg width="0" height="0" style="position:absolute" aria-hidden="true"><defs>'
        + symbole("anneaux-connexion", 612, 150, 0.55, 1.75)
        + symbole("anneaux-pseudo", 668, 165, 0.5, 1.8)
        + symbole("anneaux-accueil", 1054, 330, 0.5, 1.75, oeuf=False)
        + symbole("anneaux-tete", 320, 190, 0.35, 1.8, pas_dp=4.6)
        + symbole("anneaux-site", 700, 190, 0.35, 1.8)
        + "</defs></svg>", encoding="utf-8")
    logo_mapbox()
    print((ICI / "trames.svg").stat().st_size // 1000, "Ko")
