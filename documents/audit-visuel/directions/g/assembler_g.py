"""Assemble direction.html : le script reçoit le tracé du signe, les textes des pages et les états (etats/*.js, etats/*.css, dans
l'ordre des noms), puis l'outil commun fait le reste. Les cartes des états, non versionnées, se peignent si elles manquent ou si
l'un de leurs scripts a changé."""
import re
import subprocess
import sys
from pathlib import Path

import carte_g

ICI = Path(__file__).resolve().parent
OUTILS = ICI.parents[1] / "outils"


def page(nom):
    texte = (ICI.parents[3] / "infra" / "site" / nom).read_text(encoding="utf-8")
    corps = re.search(r"<main>(.*?)</main>", texte, re.S)[1]
    corps = re.sub(r"<noscript>.*?</noscript>|<!--.*?-->|<p class=\"logotype\">.*?</p>|<button id=\"reessayer\".*?</button>|<div id=\"bouton-google\"></div>|<p id=\"message\".*?</p>", "", corps, flags=re.S)
    corps = corps.replace("<p>Version du", '<p class="date">Version du').replace("<p>Ton compte est effacé", '<p class="grave">Ton compte est effacé')
    corps = corps.replace('<section id="confirmation" hidden>', '<section class="confirmer">').replace("'", "’")
    return re.sub(r"\s+", " ", re.sub(r'href="/', 'href="#', corps)).strip()


def etats(suffixe):
    return "\n".join(fichier.read_text(encoding="utf-8") for fichier in sorted((ICI / "etats").glob(f"*{suffixe}")))


def cartes():
    """Les cartes des états, en variables CSS : --carte-clair-1, --carte-sombre-prise, --apercu-sombre-libre…"""
    fichiers, sources = carte_g.fichiers_des_etats(), (ICI / "carte_g.py", ICI.parent / "a" / "carte_a.py", OUTILS / "carte.py")
    if not all(f.is_file() and f.stat().st_mtime > max(s.stat().st_mtime for s in sources) for f in fichiers):
        carte_g.peindre_les_etats()
    return ":root{" + ";".join(f"--{f.stem}:url({{{{data:{f.relative_to(ICI).as_posix()}}}}})" for f in fichiers) + "}\n"


def assembler():
    signe = (ICI.parents[2] / "assets" / "signe-arpendo.svg").read_text(encoding="utf-8")
    script = (ICI / "script.js").read_text(encoding="utf-8").replace("%ETATS%", etats(".js"))
    script = script.replace("%OEUF%", re.search(r'<path d="([^"]+)" opacity', signe)[1])
    script = script.replace("%CGU%", page("cgu.html")).replace("%SUPPRESSION%", page("suppression-du-compte.html"))
    (ICI / "script.assemble.js").write_text(script, encoding="utf-8")
    (ICI / "etats.assemble.css").write_text(cartes() + etats(".css"), encoding="utf-8")
    return subprocess.run([sys.executable, str(OUTILS / "assembler.py"), str(ICI / "source.html"), str(ICI / "direction.html")]).returncode


if __name__ == "__main__":
    sys.exit(assembler())
