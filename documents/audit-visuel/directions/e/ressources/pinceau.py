"""La peinture de la direction « Balisage » : la marque à deux barres, les touches de couleur, le bord d'une bande.

    python pinceau.py        # écrit corps.svg, bout-*.svg, bord.svg et peinture.js à côté de ce fichier

Tout est un tracé vectoriel plein : ni strie, ni grain, ni transparence. Une barre est en deux morceaux, comme le
seront les neuf tranches d'Unity : le corps s'étire, le bout garde sa forme. Un tracé blanc se teinte en CSS (mask)
comme en USS (-unity-background-image-tint-color).
"""
import json
from pathlib import Path

ICI = Path(__file__).resolve().parent


def lisse(points):
    """Une courbe douce par les points donnés (Catmull-Rom vers Bézier)."""
    p = [points[0], *points, points[-1]]
    morceaux = []
    for a, b, c, d in zip(p, p[1:], p[2:], p[3:]):
        c1, c2 = (b[0] + (c[0] - a[0]) / 6, b[1] + (c[1] - a[1]) / 6), (c[0] - (d[0] - b[0]) / 6, c[1] - (d[1] - b[1]) / 6)
        morceaux.append("C{:.1f} {:.1f} {:.1f} {:.1f} {:.1f} {:.1f}".format(*c1, *c2, *c))
    return "".join(morceaux)


def bout(brins, haut, bas):
    """Le bout d'une barre : des brins de longueur inégale, séparés par des fentes qui remontent en pointe.

    Un brin = (y du haut, y du bas, x en haut, x en bas) ; entre deux brins, la profondeur de la fente."""
    trace = f"M0 {haut}"
    for brin in brins:
        if len(brin) == 2:                                # une fente : sa pointe
            trace += f"L{brin[0]} {brin[1]}"
        else:
            y0, y1, x0, x1 = brin
            trace += f"L{x0} {y0}L{x1} {y1}"
    return trace + f"L0 {bas}Z"


BOUTS = {
    # la barre du nom, celle de la réponse, puis un trait mince (piste, classement)
    "bout-1": (66, bout([(3.4, 21, 53, 50.5), (12, 22.8), (24.2, 52, 65, 62), (45, 53.2), (54, 77.6, 57, 59), (2, 79.4), (81, 96.4, 46, 42)], 4, 96)),
    "bout-2": (62, bout([(4.6, 33, 47, 49), (6, 34.8), (36.6, 63, 61, 57.5), (36, 64.6), (66.2, 95.6, 53, 48)], 4, 96)),
    "bout-3": (90, bout([(5, 50, 86, 72), (24, 55), (60, 94, 66, 56)], 6, 94)),
}

# Les touches de couleur : un coup court, des brins de longueur inégale au bout. Trois dessins pour dix couleurs.
# Les fentes s'arrêtent à 81 sur 100 : elles ne touchent jamais le signe posé au milieu.
TOUCHES = [
    "M3 4.6L89 3.2L90.4 36.6L81 39L97.6 41.4L96 96L4.4 97.2Z",
    "M4.6 3.2L97.2 4.6L95.6 60L82 62.4L90.6 64.8L88.4 97L2.8 95.4Z",
    "M2.8 3.8L91 3.4L92.4 26L82 28.4L97.8 30.6L96.4 69.4L84 71.6L91 73.8L89.6 95.6L4 96.8Z",
]

CORPS = ("M0 4" + lisse([(0, 4), (70, 3.4), (150, 5), (235, 3), (320, 4.6), (400, 4)])
         + "L400 96" + lisse([(400, 96), (310, 95.2), (225, 96.8), (130, 95), (60, 96.6), (0, 96)]) + "Z")
BORD = "M0 0L0 2.4" + lisse([(0, 2.4), (120, 3.4), (260, 1.8), (390, 3.2), (520, 1.6), (640, 2.4)]) + "L640 0Z"


def svg(nom, largeur, hauteur, trace):
    (ICI / nom).write_text(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {largeur} {hauteur}" width="{largeur}" height="{hauteur}" '
                           f'preserveAspectRatio="none"><path d="{trace}"/></svg>', encoding="utf-8", newline="\n")


if __name__ == "__main__":
    svg("corps.svg", 400, 100, CORPS)
    svg("bord.svg", 640, 5, BORD)
    for nom, (largeur, trace) in BOUTS.items():
        svg(f"{nom}.svg", largeur, 100, trace)
    (ICI / "peinture.js").write_text(f"/* Écrit par pinceau.py. */\nconst TOUCHES = {json.dumps(TOUCHES)};\n", encoding="utf-8", newline="\n")
    print({f.name: f.stat().st_size for f in (*ICI.glob("*.svg"), ICI / "peinture.js")})
