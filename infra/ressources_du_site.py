# /// script
# requires-python = ">=3.13"
# dependencies = ["fonttools[woff]==4.69.1", "brotli==1.2.1"]
# ///
"""Refait les polices, le signe et les icônes d'`arpendo.fr` (#249, décisions 8 et 9).

    uv run infra/ressources_du_site.py

Il écrit dans `infra/site/polices/` et `infra/site/images/`, dont les fichiers sont commités : le
site n'a pas d'étape de construction. Deux lancements rendent les mêmes octets. À relancer après un
changement d'une source, d'une couleur du signe dans la spec UX §1.5, ou d'une plage
(`unicode-range`) de `infra/site/site.css` : les deux se lisent là-bas, et ne se recopient pas ici.
"""

import re
from pathlib import Path

from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen
from fontTools.subset import Options, Subsetter, load_font, save_font
from fontTools.ttLib import TTFont

RACINE = Path(__file__).resolve().parent.parent
LATO = RACINE / "documents" / "audit-visuel" / "directions" / "d" / "polices"
POLICES_DU_CLIENT = RACINE / "client" / "Assets" / "Arpendo" / "Client" / "Interface" / "Polices"
SIGNE = RACINE / "documents" / "assets" / "signe-arpendo.svg"
TRAMES = RACINE / "documents" / "audit-visuel" / "directions" / "g" / "ressources" / "trames.svg"
SPEC_UX = RACINE / "documents" / "reference" / "02-specification-ux.md"

SITE = RACINE / "infra" / "site"
POLICES = SITE / "polices"
IMAGES = SITE / "images"

NOM_RESERVE = "Lato"
"""Le nom que la licence de Lato réserve : un fichier réduit est une version modifiée, et ne peut
pas le porter (OFL, clause 3). La licence de Roboto n'en réserve aucun."""

NOM_DU_FICHIER_REDUIT = "Arpendo Texte"

IDENTIFIANT, VERSION, POSTSCRIPT = 3, 5, 6
NOMS_DE_LA_POLICE = [1, 2, IDENTIFIANT, 4, POSTSCRIPT, 16, 17]
"""Famille, graisse, identifiant unique, nom complet, nom PostScript, famille et graisse
typographiques : les entrées de la table `name` qui nomment la police (OpenType, « Name IDs »)."""

MENTIONS_LEGALES = [0, 7, 13, 14]
"""Copyright, marque, licence et son adresse : gardées mot pour mot."""

ICONES = {"warning": 0xE4E0, "x-circle": 0xE4F8}
"""Les glyphes Phosphor du site (spec UX §1.8), par leur caractère dans la police d'icônes."""

COTE_D_UNE_ICONE = 24


def ecrire(fichier: Path, texte: str) -> None:
    """En LF sur tout poste : `.gitattributes` garde ces octets à l'extraction."""
    fichier.parent.mkdir(exist_ok=True)
    fichier.write_text(texte, encoding="utf-8", newline="\n")


def capture(motif: str, texte: str) -> str:
    trouve = re.search(motif, texte, re.DOTALL)
    if trouve is None:
        raise SystemExit(f"introuvable dans sa source : {motif}")
    return trouve[1]


def plage(fichier: str) -> list[int]:
    """Les caractères que `site.css` déclare pour ce fichier de police."""
    css = (SITE / "site.css").read_text(encoding="utf-8")
    declaree = capture(rf"{re.escape(fichier)}\)[^}}]*unicode-range:([^;]+);", css)
    bornes = re.findall(r"U\+([0-9A-F]+)(?:-([0-9A-F]+))?", declaree)
    return [c for debut, fin in bornes for c in range(int(debut, 16), int(fin or debut, 16) + 1)]


def renommer(police: TTFont) -> None:
    """Retire le nom réservé de tout ce qui nomme la police ; les mentions légales restent."""
    for entree in police["name"].names:
        if entree.nameID in NOMS_DE_LA_POLICE:
            nom = NOM_DU_FICHIER_REDUIT
            if entree.nameID in (IDENTIFIANT, POSTSCRIPT):  # Sans espace, dans ces deux-là.
                nom = nom.replace(" ", "")
            entree.string = str(entree).replace(NOM_RESERVE, nom)


def reduire(source: Path, fichier: str) -> None:
    """Une police réduite à sa plage déclarée, crénage gardé, lettres liées coupées (UX §1.2).

    Un caractère déclaré que la source n'a pas arrête le script.
    """
    options = Options()
    options.flavor = "woff2"
    options.ignore_missing_unicodes = False
    options.layout_features = ["kern"]
    options.name_IDs = [*NOMS_DE_LA_POLICE, *MENTIONS_LEGALES, VERSION]
    # Les axes d'une famille entière, que ces fichiers d'une seule graisse n'ont plus.
    options.drop_tables = [*options.drop_tables, "STAT"]
    police = load_font(source, options)
    reduction = Subsetter(options)
    reduction.populate(unicodes=plage(fichier))
    reduction.subset(police)
    renommer(police)
    POLICES.mkdir(exist_ok=True)
    save_font(police, POLICES / fichier, options)


def jeton(nom: str, mode: str) -> str:
    """La couleur d'un jeton de la spec UX §1.5, dans la table du mode « clair » ou « sombre »."""
    spec = SPEC_UX.read_text(encoding="utf-8")
    table = capture(rf"\*\*Mode {mode}\*\* — [^\n]*\n\n(.*?)\n\n", spec)
    return capture(rf"\| `{nom}` \| \**`(#\w{{6}})`", table)


def signe(trame: str, mode: str) -> str:
    """Le signe vu de près (identité §1.10) : l'œuf et sa bande, l'anneau en trame, l'hexagone."""
    trace = SIGNE.read_text(encoding="utf-8")
    oeuf = capture(r'<path d="([^"]+)" opacity', trace)
    hexagone = capture(r'<path d="([^"]+)"\s+fill=', trace)
    points = capture(rf'<path id="{trame}"[^>]* d="([^"]+)"', TRAMES.read_text(encoding="utf-8"))
    return (
        '<svg xmlns="http://www.w3.org/2000/svg" viewBox="24.3 22.3 62 62">'
        '<mask id="m" maskUnits="userSpaceOnUse" x="20" y="18" width="70" height="70">'
        '<circle cx="54" cy="51" r="19" fill="none" stroke="#fff" stroke-width="3"/></mask>'
        f'<path fill="{jeton("surface-dim", mode)}" stroke="{jeton("band", mode)}"'
        f' stroke-width="3" d="{oeuf}"/>'
        f'<path fill="{jeton("trame", mode)}" mask="url(#m)" d="{points}"/>'
        f'<path fill="{jeton("image", mode)}" d="{hexagone}"/></svg>\n'
    )


def icone(police: TTFont, caractere: int) -> str:
    """Un glyphe de la police d'icônes, en masque : `site.css` lui donne sa couleur."""
    glyphes = police.getGlyphSet()
    echelle = COTE_D_UNE_ICONE / police["head"].unitsPerEm
    trace = SVGPathPen(glyphes, ntos=lambda valeur: f"{valeur:.2f}".rstrip("0").rstrip("."))
    a_l_endroit = (echelle, 0, 0, -echelle, 0, police["hhea"].ascent * echelle)
    glyphes[police.getBestCmap()[caractere]].draw(TransformPen(trace, a_l_endroit))
    cote = COTE_D_UNE_ICONE
    return (
        f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {cote} {cote}">'
        f'<path d="{trace.getCommands()}"/></svg>\n'
    )


def main() -> None:
    reduire(LATO / "Lato-Regular.ttf", "arpendo-texte-400.woff2")
    reduire(LATO / "Lato-Bold.ttf", "arpendo-texte-700.woff2")
    reduire(POLICES_DU_CLIENT / "Roboto-Medium.ttf", "roboto-nom.woff2")

    for taille, trame in (("petit", "t-tete"), ("grand", "t-bureau")):
        for moment, mode in (("jour", "clair"), ("nuit", "sombre")):
            ecrire(IMAGES / f"signe-{taille}-{moment}.svg", signe(trame, mode))

    phosphor = TTFont(POLICES_DU_CLIENT / "Phosphor.ttf")
    for nom, caractere in ICONES.items():
        ecrire(IMAGES / f"{nom}.svg", icone(phosphor, caractere))

    for licence, dossier in (
        (LATO / "Lato-OFL.txt", POLICES),
        (POLICES_DU_CLIENT / "Roboto-OFL.txt", POLICES),
        (POLICES_DU_CLIENT / "Phosphor-LICENSE.txt", IMAGES),
    ):
        ecrire(dossier / licence.name, licence.read_text(encoding="utf-8"))


if __name__ == "__main__":
    main()
