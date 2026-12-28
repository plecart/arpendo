"""Capture tous les écrans d'une ou plusieurs directions, clair et sombre (directions/CONTRAT.md).

Usage
    python capturer_directions.py a b c        # vers captures/directions/<id>/<ecran>-<mode>.png
    python capturer_directions.py a --police 200 --ecrans accueil,partie
    python capturer_directions.py a --taille 461x1024     # écrans d'app seuls, au format du téléphone réel
    python capturer_directions.py a --force    # refait même ce qui est à jour

Une image plus récente que direction.html n'est pas refaite. Chaque image s'écrit d'un coup : plusieurs
agents peuvent le lancer ensemble.
"""

import argparse
import os
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

ICI = Path(__file__).resolve().parent
AUDIT = ICI.parent
APP, MOBILE, BUREAU = (360, 800, 3), (390, 844, 2), (1440, 900, 1)
PROPRES_A_G = ("prudence", "prudence-b", "prudence-c", "pseudo-clavier", "accueil-b", "accueil-b2", "jeu-nouvelles", "jeu-repos", "inviter-copie", "activite")
ECRANS = {"connexion": APP, "pseudo": APP, "accueil": APP, "couleur": APP, "jeu": APP, "partie": APP, "inviter": APP,
          "parametres": APP, "cgu": MOBILE, "cgu-bureau": BUREAU, "suppression": MOBILE, "suppression-bureau": BUREAU, 
          **dict.fromkeys(PROPRES_A_G, APP)}


def capturer(direction, ecran, mode, police, force, taille):
    page = AUDIT / "directions" / direction / "direction.html"
    largeur, hauteur, echelle = ECRANS[ecran]
    suffixe = f"-{police}" if police else ""
    if taille:
        largeur, hauteur = (int(n) for n in taille.split("x"))
        suffixe += f"-{taille}"
    sortie = AUDIT / "captures" / "directions" / direction / f"{ecran}-{mode}{suffixe}.png"
    if not force and sortie.exists() and sortie.stat().st_mtime > page.stat().st_mtime:
        return None
    sortie.parent.mkdir(parents=True, exist_ok=True)
    provisoire = sortie.with_name(f"{sortie.stem}.{os.getpid()}.png")
    ancre = f"#ecran={ecran}&mode={mode}" + (f"&police={police}" if police else "")
    ordre = [sys.executable, str(ICI / "capture.py"), "--url", f"{page.as_posix()}{ancre}", "--largeur", str(largeur),
             "--hauteur", str(hauteur), "--echelle", str(echelle), "--attente", "3000", "--sortie", str(provisoire)]
    fait = subprocess.run(ordre + (["--sombre"] if mode == "sombre" else []), capture_output=True, text=True)
    if fait.returncode or not provisoire.exists():
        return f"{direction}/{ecran}-{mode} : {(fait.stderr or fait.stdout).strip()[-300:]}"
    os.replace(provisoire, sortie)
    return None


if __name__ == "__main__":
    analyseur = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    analyseur.add_argument("directions", nargs="+")
    analyseur.add_argument("--ecrans", default=",".join(e for e in ECRANS if e not in PROPRES_A_G))
    analyseur.add_argument("--police", type=int)
    analyseur.add_argument("--taille", help="LARGEURxHAUTEUR en dp, pour les écrans d'app")
    analyseur.add_argument("--force", action="store_true")
    options = analyseur.parse_args()
    travaux = [(d, e, m, options.police, options.force, options.taille)
               for d in options.directions for e in options.ecrans.split(",") for m in ("clair", "sombre")
               if not options.taille or ECRANS[e] == APP]
    with ThreadPoolExecutor(4) as equipe:
        erreurs = [e for e in equipe.map(lambda t: capturer(*t), travaux) if e]
    print(f"{len(travaux) - len(erreurs)}/{len(travaux)} captures")
    sys.exit("\n".join(erreurs) if erreurs else 0)
