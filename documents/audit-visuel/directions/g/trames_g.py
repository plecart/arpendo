"""Les anneaux du signe en trame (points hexagonaux), pour la direction « g ». Reprend le tirage de la direction « f ».

    python trames_g.py         # écrit ressources/trames.svg

Seuls les points visibles à l'écran sont tirés : la fenêtre est donnée en unités du signe, depuis son centre.
"""

import sys
from pathlib import Path

import numpy as np

ICI = Path(__file__).resolve().parent
sys.path.insert(0, str(ICI.parent / "f"))
from tirer_les_trames import CENTRE, RAYON, penchant, points  # noqa: E402


def anneau(nom, taille, angle, bas, haut, fenetre, pas_dp=6.5):
    x0, y0, x1, y1 = fenetre
    couvre = penchant(0.52, angle, bas, haut)

    def part(p):
        x, y = p - CENTRE
        return couvre(p) if x0 <= x <= x1 and y0 <= y <= y1 else 0
    trace = points(pas_dp * 62 / taille, lambda p: abs(np.hypot(*(p - CENTRE)) - RAYON), part)
    return (f'<mask id="m-{nom}" maskUnits="userSpaceOnUse" x="20" y="18" width="70" height="70"><circle cx="54" cy="51" r="19" fill="none" '
            f'stroke="#fff" stroke-width="3"/></mask><path id="{nom}" mask="url(#m-{nom})" d="{trace}"/>')


if __name__ == "__main__":
    corps = (anneau("t-pres", 1091, 330, 0.55, 1.7, (-14, -2, 16, 24))
             + anneau("t-large", 1587, 330, 0.55, 1.7, (-11, -2, 11, 24))
             + anneau("t-oeil", 254, 330, 1.0, 1.6, (-24, -24, 24, 24), 5)
             + anneau("t-tete", 713, 200, 0.4, 1.8, (-24, -4, 10, 24), 5.4)
             + anneau("t-bureau", 1736, 190, 0.4, 1.8, (-24, -24, 10, 24), 8))
    (ICI / "ressources" / "trames.svg").write_text(
        f'<svg width="0" height="0" style="position:absolute" aria-hidden="true"><defs>{corps}</defs></svg>', encoding="utf-8")
    print((ICI / "ressources" / "trames.svg").stat().st_size // 1000, "Ko")
