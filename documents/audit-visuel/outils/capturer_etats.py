"""Capture les états de la direction « g », de jour et de nuit, et compte par issue ce qui est demandé, dessiné et manquant.

Usage
    python outils/capturer_etats.py                     # tout : 461 × 1024, et 360 × 800 pour les cas denses
    python outils/capturer_etats.py --issue 250         # ou --famille pages, ou --ecrans accueil-parti,compte-banni
    python outils/capturer_etats.py --compte            # le compte seul, sans rien capturer

La maquette doit être assemblée (directions/g/assembler_g.py). Les images vont dans captures/directions/g/, en WebP qualité 80,
à l'échelle 2 : <ecran>-<mode>-<taille>.webp ; celles de 360 × 800 ne se versionnent pas.
Un cas est « dessiné » si son écran est dans la maquette et si ses deux images de 461 × 1024 existent, à l'échelle 2 — celles à
l'échelle 3 datent de la validation du 28 décembre 2026, avant les ajouts de #248. Sortie non nulle s'il en manque un. Une « annexe »
de cas.json se capture comme les autres, et ne se compte pas.
"""

import base64
import sys
from concurrent.futures import ThreadPoolExecutor
from itertools import product

from etats import AUDIT, DENSE, MODES, TELEPHONE, choisir, ecrans, lecteur, lire_les_cas, maquette, poser, tailles
from PIL import Image

IMAGES = AUDIT / "captures" / "directions" / "g"
ECHELLE, QUALITE, CHROMES = 2, 80, 6


def fichier(nom, mode, taille):
    return IMAGES / f"{nom}-{mode}-{taille[0]}x{taille[1]}.webp"


def capturer(travaux):
    """Une part des images, dans un seul Chrome ; rend les échecs."""
    echecs = []
    with maquette() as page:
        for nom, mode, taille in travaux:
            try:
                page.cadrer(*taille, ECHELLE)
                poser(page, nom, mode)
                image = page.appeler("Page.captureScreenshot", format="webp", quality=QUALITE)
                fichier(nom, mode, taille).write_bytes(base64.b64decode(image["data"]))
            except OSError as erreur:
                echecs.append(f"{nom}-{mode} : {erreur}")
    return echecs


def tout_capturer(noms, cas):
    travaux = [(nom, mode, taille) for nom in noms for mode, taille in product(MODES, tailles(cas["ecrans"][nom]))]
    with ThreadPoolExecutor(CHROMES) as equipe:
        echecs = [e for part in equipe.map(capturer, filter(None, (travaux[i::CHROMES] for i in range(CHROMES)))) for e in part]
    print(f"{len(travaux) - len(echecs)}/{len(travaux)} images")
    return echecs


def a_ses_images(nom):
    def bonne(chemin):
        if not chemin.is_file():
            return False
        with Image.open(chemin) as image:
            return image.size == tuple(cote * ECHELLE for cote in TELEPHONE)
    return all(bonne(fichier(nom, mode, TELEPHONE)) for mode in MODES)


def compter(noms, dans_la_maquette, cas):
    """Le compte par issue, limité aux écrans choisis et sans les annexes ; rend les manquants."""
    noms = [nom for nom in noms if not cas["ecrans"][nom].get("annexe")]
    dessines = {nom for nom in noms if nom in dans_la_maquette and a_ses_images(nom)}
    total = 0
    for issue in cas["issues"]:
        demandes = [nom for puce in issue["puces"] for nom in puce if nom in noms]
        total += len(demandes)
        if demandes:
            manquants = [nom for nom in demandes if nom not in dessines]
            print(f"#{issue['numero']} : {len(demandes)} demandés, {len(demandes) - len(manquants)} dessinés, {len(manquants)} manquants"
                  + (f" : {', '.join(manquants)}" if manquants else ""))
    denses = [nom for nom in noms if DENSE in tailles(cas["ecrans"][nom])]
    print(f"Total : {total} cas, {len(noms)} écrans dont {len(denses)} denses ; {len(dessines)} dessinés, {len(noms) - len(dessines)} manquants")
    return set(noms) - dessines


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    analyseur = lecteur(__doc__)
    analyseur.add_argument("--compte", action="store_true", help="ne rien capturer")
    options, cas = analyseur.parse_args(), lire_les_cas()
    noms = choisir(cas, options)
    with maquette() as page:
        dans_la_maquette = ecrans(page)
    echecs = [] if options.compte else tout_capturer([nom for nom in noms if nom in dans_la_maquette], cas)
    print(*echecs, sep="\n", end="\n" if echecs else "")
    sys.exit(1 if compter(noms, dans_la_maquette, cas) or echecs else 0)


if __name__ == "__main__":
    main()
