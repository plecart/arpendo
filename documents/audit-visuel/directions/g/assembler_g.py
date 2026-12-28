"""Assemble direction.html : le script reçoit le tracé du signe et les textes des pages, puis l'outil commun fait le reste."""
import re
import subprocess
import sys
from pathlib import Path

ICI = Path(__file__).resolve().parent
signe = (ICI.parents[2] / "assets" / "signe-arpendo.svg").read_text(encoding="utf-8")


def page(nom):
    texte = (ICI.parents[3] / "infra" / "site" / nom).read_text(encoding="utf-8")
    corps = re.search(r"<main>(.*?)</main>", texte, re.S)[1]
    corps = re.sub(r"<noscript>.*?</noscript>|<!--.*?-->|<p class=\"logotype\">.*?</p>|<button id=\"reessayer\".*?</button>|<div id=\"bouton-google\"></div>|<p id=\"message\".*?</p>", "", corps, flags=re.S)
    corps = corps.replace("<p>Version du", '<p class="date">Version du').replace("<p>Ton compte est effacé", '<p class="grave">Ton compte est effacé')
    corps = corps.replace('<section id="confirmation" hidden>', '<section class="confirmer">').replace("'", "’")
    return re.sub(r"\s+", " ", re.sub(r'href="/', 'href="#', corps)).strip()


script = (ICI / "script.js").read_text(encoding="utf-8")
script = script.replace("%OEUF%", re.search(r'<path d="([^"]+)" opacity', signe)[1]).replace("%CGU%", page("cgu.html")).replace("%SUPPRESSION%", page("suppression-du-compte.html"))
(ICI / "script.assemble.js").write_text(script, encoding="utf-8")
sys.exit(subprocess.run([sys.executable, str(ICI.parents[1] / "outils" / "assembler.py"), str(ICI / "source.html"), str(ICI / "direction.html")]).returncode)
