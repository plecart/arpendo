"""Les états de la direction « g » : la liste des cas (directions/g/cas.json), les options qui en choisissent, leurs images, et la page
à piloter. Partagé par capturer_etats.py, mesurer_etats.py et planche_etats.py.
"""

import argparse
import contextlib
import json
from pathlib import Path
from types import SimpleNamespace

from capture import onglet

AUDIT = Path(__file__).resolve().parent.parent
DIRECTION = AUDIT / "directions" / "g"
PAGE, CAS = DIRECTION / "direction.html", DIRECTION / "cas.json"
IMAGES = AUDIT / "captures" / "directions" / "g"
TELEPHONE, MOYEN, DENSE = (461, 1024), (411, 914), (360, 800)  # les tailles de rendu de UX §0
MODES = ("clair", "sombre")

# Pose un écran et attend ce qui se charge à part : les polices, puis chaque image des feuilles de style. L'adresse de la page ne
# change pas : au-delà de 200 changements en quelques secondes, Chrome les ignore sans rien dire, et l'écran reste le précédent.
POSER = """(async (nom, mode, police) => {
  montrer(`#ecran=${nom}&mode=${mode}` + (police ? `&police=${police}` : ""));
  await document.fonts.ready;
  const images = new Set();
  for (const e of document.querySelectorAll("#scene *")) { const s = getComputedStyle(e);
    for (const u of (s.backgroundImage + s.maskImage).match(/url\\("[^"]+"\\)/g) || []) images.add(u.slice(5, -2)); }
  await Promise.all([...images].map(src => { const i = new Image(); i.src = src; return i.decode(); }));
  await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
})"""


def demandes(issue):
    """Les écrans qu'une issue demande, puce par puce ; le même peut revenir dans une autre."""
    return [nom for puce in issue["puces"] for nom in puce]


def lire_les_cas():
    cas = json.loads(CAS.read_text(encoding="utf-8"))
    if ecart := {nom for issue in cas["issues"] for nom in demandes(issue)} ^ {nom for nom, ecran in cas["ecrans"].items() if not ecran.get("annexe")}:
        raise SystemExit(f"cas.json : écran sans cas, ou cas sans écran : {', '.join(sorted(ecart))}")
    return cas


def lecteur(doc):
    analyseur = argparse.ArgumentParser(description=doc, formatter_class=argparse.RawDescriptionHelpFormatter)
    analyseur.add_argument("--issue", type=int, help="les seuls cas de cette issue")
    analyseur.add_argument("--famille", help="pages, feuilles ou jeu")
    analyseur.add_argument("--ecrans", help="des noms, séparés par des virgules")
    return analyseur


def choisir(cas, options):
    """Les écrans que les options retiennent, dans l'ordre de cas.json."""
    voulus = set((options.ecrans or "").split(",")) - {""}
    if inconnus := voulus - cas["ecrans"].keys():
        raise SystemExit(f"absents de cas.json : {', '.join(sorted(inconnus))}")
    de_l_issue = {nom for issue in cas["issues"] if issue["numero"] == options.issue for nom in demandes(issue)}
    noms = [nom for nom, ecran in cas["ecrans"].items()
            if (not voulus or nom in voulus) and (not options.issue or nom in de_l_issue)
            and (not options.famille or ecran["famille"] == options.famille)]
    if not noms:
        raise SystemExit("cas.json : aucun écran ne répond à ces options")
    return noms


def tailles(ecran):
    return (TELEPHONE, DENSE) if ecran.get("dense") else (TELEPHONE,)


def fichier(nom, mode, taille):
    """L'image d'un écran."""
    return IMAGES / f"{nom}-{mode}-{taille[0]}x{taille[1]}.webp"


def poser(page, nom, mode="clair", police=""):
    page.evaluer(f"{POSER}({json.dumps(nom)}, {json.dumps(mode)}, {json.dumps(police)})")


def ecrans(page):
    """Les noms que la maquette sait dessiner, écrans validés et états."""
    return set(page.evaluer("[...Object.keys(ECRANS), ...Object.keys(ETATS)]"))


@contextlib.contextmanager
def maquette():
    """La maquette assemblée, dans un Chrome sans fenêtre."""
    if not PAGE.is_file():
        raise SystemExit("maquette absente : python directions/g/assembler_g.py")
    with onglet(SimpleNamespace(echelle=1, sombre=False, delai_max=90)) as page:
        page.charger(PAGE.as_uri() + "#ecran=connexion&mode=clair")
        yield page
