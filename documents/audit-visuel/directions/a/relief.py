"""Le relief de la direction « a » : un terrain dont le signe d'Arpendo, ou le code d'une partie, est le sommet.

    python relief.py            # écrit ressources/relief-{lumiere,ombre}.svg et ressources/relief-code-{lumiere,ombre}.svg

L'œuf du signe est la première courbe ; les suivantes s'en éloignent et rencontrent d'autres buttes. Chaque
courbe est épaisse là où sa pente regarde la lumière (en haut à gauche, convention des cartes) ou lui tourne
le dos, fine entre les deux : c'est le procédé des courbes éclairées de Tanaka. Deux masques, un par sens, à
teinter : la même image sert dans les deux modes, sur le vert comme sur le papier.

Là où un mot se pose, le terrain est plat : aucune courbe à interrompre, donc aucun contour à tricher autour
des lettres. Trois plaines, en côtés du signe : à sa droite (le nom, Accueil et pages), en dessous (le nom à la
Connexion, le titre du pseudo) et tout en bas (le titre des pages, sur bureau).
"""

import re
from pathlib import Path

import numpy as np
from shapely.geometry import LineString
from shapely.ops import linemerge

ICI = Path(__file__).resolve().parent
SIGNE = ICI.parents[2] / "assets" / "signe-arpendo.svg"
DEMI, DEMI_CODE = 780, 360   # demi-côtés des deux dessins, le sommet au centre
COTE_SIGNE = 120    # côté du signe auquel ces cotes répondent
UNITE = COTE_SIGNE / 62
CODE = 122, 27      # demi-largeur et demi-hauteur du code, en corps 56
PAS = 4             # maille du calcul
EQUIDISTANCE = 0.19
MAITRESSE = 5       # une courbe sur cinq est renforcée, comme sur une carte
LUMIERE = np.array([-0.6, -0.8])
FINE, FORTE = 0.6, 2.3
BUTTES = [  # x, y, rayon, hauteur
    (-250, 250, 135, 1.75), (205, -330, 120, 1.5), (-330, -250, 150, 1.7), (285, 330, 130, 1.6),
    (-60, 560, 150, 1.8), (450, 20, 130, 1.5), (-560, 30, 160, 1.8), (60, -600, 150, 1.6), (-430, 560, 140, 1.5),
    (520, 560, 160, 1.7), (560, -400, 150, 1.6), (-600, -560, 160, 1.6), (120, 215, 75, -0.75), (-150, -120, 70, -0.55),
]
PLAINES = [  # centre x, y, demi-axes, la largeur du pied de la pente, le rang d'altitude (entre deux courbes)
    (215, 0, 190, 62, 105, 3.5), (-60, 290, 330, 125, 105, 9.5), (270, 225, 230, 62, 100, 9.5), (95, 592, 235, 92, 110, 11.5),
]


def rayon_de_l_oeuf(angle):
    trace = re.search(r'<path d="(M75[^"]+)Z"', SIGNE.read_text(encoding="utf-8"))[1]
    points = np.array(re.findall(r"([\d.]+) ([\d.]+)", trace), dtype=float) - (54, 51)
    angles = np.arctan2(points[:, 1], points[:, 0])
    ordre = np.argsort(angles)
    return np.interp(angle, angles[ordre], np.hypot(*points.T)[ordre], period=2 * np.pi) * UNITE


def ondulation(x, y, graine, longueur):
    hasard = np.random.default_rng(graine)
    somme = np.zeros_like(x)
    for _ in range(14):
        direction, phase = hasard.uniform(0, 2 * np.pi, 2)
        k = 2 * np.pi / (longueur * hasard.uniform(0.7, 1.6))
        somme += np.sin(k * (x * np.cos(direction) + y * np.sin(direction)) + phase)
    return somme / np.sqrt(14)


def altitude(x, y):
    """Compte les équidistances depuis l'œuf : 1 sur sa courbe, plus à mesure qu'on descend."""
    rho = np.hypot(x, y) / rayon_de_l_oeuf(np.arctan2(y, x))
    loin = np.clip((rho - 1.1) / 3.2, 0, 1)
    loin = loin * loin * (3 - 2 * loin)
    champ = np.where(rho < 2.2, rho, 2.2 + 2.1 * np.log1p(np.maximum(rho - 2.2, 0) / 2.1))
    champ += loin * (0.62 * ondulation(x, y, 7, 420) + 0.13 * ondulation(x, y, 21, 210))
    for bx, by, rayon, hauteur in BUTTES:
        champ -= hauteur * np.exp(-((x - bx) ** 2 + (y - by) ** 2) / (2 * rayon ** 2)) * np.clip((rho - 1) / 1.2, 0, 1)
    vague = 16 * ondulation(x, y, 33, 260)
    for px, py, demi_x, demi_y, pied, rang in PLAINES:
        # Un ovale presque carré, au bord ondulé : le pied d'une colline, pas un cadre.
        forme = (np.abs((x - px) / demi_x) ** 3.2 + np.abs((y - py) / demi_y) ** 3.2) ** (1 / 3.2)
        ecart = np.maximum(np.hypot(x - px, y - py) * (1 - 1 / np.maximum(forme, 1)) + vague * np.clip(3 * forme - 3, 0, 1), 0)
        plat = np.clip(1 - ecart / pied, 0, 1)
        plat = plat * plat * (3 - 2 * plat) * np.clip((rho - 1.1) / 0.55, 0, 1)   # les anneaux du signe restent
        champ = champ * (1 - plat) + (1 + rang * EQUIDISTANCE) * plat
    return champ


def altitude_du_code(x, y):
    """La même chose autour d'un mot : un plateau à la taille du code, puis des pentes irrégulières."""
    pente = np.hypot(np.maximum(np.abs(x) - CODE[0], 0), np.maximum(np.abs(y) - CODE[1], 0)) / 62
    loin = np.clip((pente - 0.02) / 1.2, 0, 1)
    return 1 + pente + loin * (0.42 * ondulation(x, y, 5, 230) + 0.12 * ondulation(x, y, 12, 120))


def courbes(champ, axe, niveau):
    """Les lignes de niveau, par carrés marchants."""
    haut = champ < niveau
    segments = []
    code = haut[:-1, :-1] * 1 + haut[:-1, 1:] * 2 + haut[1:, 1:] * 4 + haut[1:, :-1] * 8
    for j, i in zip(*np.nonzero((code > 0) & (code < 15))):
        a, b, c, d = champ[j, i], champ[j, i + 1], champ[j + 1, i + 1], champ[j + 1, i]
        x, y = axe[i], axe[j]
        t = lambda u, v: (niveau - u) / (v - u) * PAS
        bords = []
        if (a < niveau) != (b < niveau): bords.append((x + t(a, b), y))
        if (b < niveau) != (c < niveau): bords.append((x + PAS, y + t(b, c)))
        if (d < niveau) != (c < niveau): bords.append((x + t(d, c), y + PAS))
        if (a < niveau) != (d < niveau): bords.append((x, y + t(a, d)))
        for depart, arrivee in zip(bords[::2], bords[1::2]):
            p, q = (tuple(np.round(n, 3)) for n in (depart, arrivee))
            if p != q:
                segments.append(LineString([p, q]))
    unies = linemerge(segments) if segments else []
    return list(getattr(unies, "geoms", [unies] if segments else []))


def ruban(ligne, sens, facteur, terrain, demi):
    """Le contour d'un trait d'épaisseur variable : sens +1 pour la lumière, -1 pour l'ombre."""
    fermee = ligne.is_ring
    n = max(int(ligne.length / 7), 8)
    points = np.array([ligne.interpolate(t, normalized=True).coords[0] for t in np.linspace(0, 1, n + 1)])
    if fermee:
        noyau = np.array([1, 2, 3, 2, 1]) / 9
        boucle = np.vstack([points[-3:-1], points, points[1:3]])
        points = np.stack([np.convolve(boucle[:, k], noyau, "valid") for k in (0, 1)], axis=1)
        points[-1] = points[0]
        tangente = np.roll(points[:-1], -1, axis=0) - np.roll(points[:-1], 1, axis=0)
        tangente = np.vstack([tangente, tangente[:1]])
    else:
        tangente = np.gradient(points, axis=0)
    tangente /= np.maximum(np.hypot(*tangente.T), 1e-6)[:, None]
    normale = np.stack([-tangente[:, 1], tangente[:, 0]], axis=1)
    ecart = 3.0
    descend = np.sign(terrain(*(points + normale * ecart).T) - terrain(*(points - normale * ecart).T))
    face = (normale * descend[:, None]) @ LUMIERE * sens
    large = np.where(face > 0, FINE + (FORTE - FINE) * np.clip(face, 0, 1) ** 1.2, 0) * facteur
    traces, debut = [], None
    for k in range(len(points) + 1):
        dedans = k < len(points) and large[k] > 0
        if dedans and debut is None:
            debut = k
        if not dedans and debut is not None:
            a, b = max(debut - 1, 0), min(k + 1, len(points))
            if b - a > 2:
                p, m, l = points[a:b], normale[a:b], np.maximum(large[a:b], 0.35 * facteur)[:, None] / 2
                bord = np.vstack([p + m * l, (p - m * l)[::-1]])
                traces.append("M" + "L".join(f"{x:.1f} {y:.1f}" for x, y in bord + demi) + "Z")
            debut = None
    return traces


def dessiner(terrain, demi, nom):
    axe = np.arange(-demi, demi + PAS, PAS, dtype=float)
    champ = terrain(*np.meshgrid(axe, axe))
    traces = {1: [], -1: []}
    for rang in range(1, int((champ.max() - 1) / EQUIDISTANCE) + 1):
        for ligne in courbes(champ, axe, 1 + rang * EQUIDISTANCE):
            if ligne.length > 60:
                for sens in traces:
                    traces[sens] += ruban(ligne, sens, 1.5 if rang % MAITRESSE == 0 else 1.0, terrain, demi)
    for sens, face in ((1, "lumiere"), (-1, "ombre")):
        sortie = ICI / "ressources" / f"{nom}-{face}.svg"
        sortie.write_text(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {2 * demi} {2 * demi}"><path d="'
                          + "".join(traces[sens]) + '"/></svg>', encoding="utf-8")
        print(sortie.name, sortie.stat().st_size // 1000, "ko")


if __name__ == "__main__":
    dessiner(altitude, DEMI, "relief")
    dessiner(altitude_du_code, DEMI_CODE, "relief-code")
