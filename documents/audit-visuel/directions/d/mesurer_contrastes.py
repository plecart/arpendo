"""Les contrastes de la direction « Maquette » (rapport WCAG), paire par paire.

Usage
    python mesurer_contrastes.py        # écrit le tableau sur la sortie ; code 1 si un seuil n'est pas tenu

Seuils : 4,5 pour un texte courant, 3 pour un élément utile (bord de champ, icône, tranche d'une pièce posée sur la
carte). Les tons sont LUS dans style.css (blocs .clair et .sombre) : le tableau ne peut pas s'en écarter. Les couleurs
de la carte viennent de faire_carte.py, celles des joueurs du contrat.
"""
import re
import sys
from pathlib import Path

ICI = Path(__file__).resolve().parent


def tons(mode):
    """Les variables d'un mode, les renvois var(--x) résolus."""
    bloc = re.search(r"\.%s \{(.*?)\n\}" % mode, (ICI / "style.css").read_text(encoding="utf-8"), re.S)[1]
    brut = dict(re.findall(r"--([\w-]+):\s*([^;]+);", bloc))
    def valeur(nom):
        v = brut[nom].strip()
        renvoi = re.fullmatch(r"var\(--([\w-]+)\)", v)
        return valeur(renvoi[1]) if renvoi else v
    return {nom: valeur(nom) for nom in brut}


def clarte(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    r, g, b = [v / 12.92 if v <= 0.03928 else ((v + 0.055) / 1.055) ** 2.4 for v in c]
    return 0.2126 * r + 0.7152 * g + 0.0722 * b


def contraste(a, b):
    la, lb = sorted((clarte(a), clarte(b)), reverse=True)
    return (la + 0.05) / (lb + 0.05)


def meler(a, b, part):
    """a mêlé de `part` de b."""
    return "#" + "".join(f"{round(int(a[i:i + 2], 16) * (1 - part) + int(b[i:i + 2], 16) * part):02X}" for i in (1, 3, 5))


def foncer(a, f):
    return "#" + "".join(f"{round(int(a[i:i + 2], 16) * f):02X}" for i in (1, 3, 5))


C, S = tons("clair"), tons("sombre")
JOUEURS = {"rouge clair": "#E9878A", "brique": "#BD3216", "ocre": "#A6841D", "vert pomme": "#97C425", "émeraude": "#007559",
           "cyan": "#56C4CA", "bleu": "#3B6DF4", "lilas": "#BE85F9", "prune": "#773B95", "magenta": "#EB31A5"}
CARTE = {"clair": {"toit": "#F5F1E7", "sol": "#D6D0BE"}, "sombre": {"toit": "#2B312B", "sol": "#1A1F1B"}}
PAIRES = [
    # (mode, ce qu'on lit, couleur, fond, seuil)
    ("clair", "texte sur papier", C["encre"], C["papier"], 4.5),
    ("clair", "texte sur crème", C["encre"], C["creme"], 4.5),
    ("clair", "texte secondaire sur papier", C["encre2"], C["papier"], 4.5),
    ("clair", "texte secondaire sur crème", C["encre2"], C["creme"], 4.5),
    ("clair", "nom, accroche et titres sur le vert", C["sur-sommet"], C["vert"], 4.5),
    ("clair", "sous-titre du pseudo sur le vert", C["sur-sommet2"], C["vert"], 4.5),
    ("clair", "libellé du bouton plein", C["sur-accent"], C["accent"], 4.5),
    ("clair", "liens et « disponible » (vert) sur crème", C["accent"], C["creme"], 4.5),
    ("clair", "« Quitter la partie » (rouge) sur crème", C["danger"], C["creme"], 4.5),
    ("clair", "phrase grave du site (rouge) sur crème", C["danger"], C["creme"], 4.5),
    ("clair", "bord du champ sur crème", C["encre2"], C["creme"], 3),
    ("clair", "bord du champ contre son fond", C["encre2"], C["trou"], 3),
    ("clair", "score et temps sur leur étiquette", C["encre"], C["etiquette"], 4.5),
    ("clair", "tranche d'une étiquette contre un toit libre", C["tr-etiquette"], CARTE["clair"]["toit"], 3),
    ("clair", "tranche d'une étiquette contre l'étiquette", C["tr-etiquette"], C["etiquette"], 3),
    ("clair", "étiquette contre le bleu du joueur", C["etiquette"], JOUEURS["bleu"], 3),
    ("clair", "étiquette contre le magenta", C["etiquette"], JOUEURS["magenta"], 3),
    ("clair", "barre d'état (encre) sur l'étiquette du score", C["encre"], C["etiquette"], 4.5),
    ("clair", "attribution : encre sur le papier de la lèvre", C["encre"], C["feuille"], 4.5),
    ("clair", "contour de « Recentrer » contre un toit libre", C["encre2"], CARTE["clair"]["toit"], 3),
    ("clair", "onglet fermé (texte secondaire) sur la couche de derrière", C["encre2"], C["feuille-dos"], 4.5),
    ("clair", "bouton Google", C["google-texte"], C["google"], 4.5),
    ("clair", "icône Paramètres sur le vert", C["sur-sommet"], C["vert"], 3),
    ("clair", "barre d'une couleur prise sur son logement", "#5C6157", "#E9E4D6", 3),
    ("clair", "bouton éteint : libellé sur crème", C["encre2"], C["creme"], 4.5),
    ("clair", "couche vert-gris contre la table (décor)", C["ton2"], C["creme"], 1),
    ("sombre", "texte sur le fond le plus sombre", S["encre"], S["papier"], 4.5),
    ("sombre", "texte sur le carton", S["encre"], S["creme"], 4.5),
    ("sombre", "texte sur une feuille (vert profond)", S["encre"], S["feuille"], 4.5),
    ("sombre", "nom, accroche et titres sur la colline", S["sur-sommet"], S["vert"], 4.5),
    ("sombre", "sous-titre du pseudo sur la colline", S["sur-sommet2"], S["vert"], 4.5),
    ("sombre", "texte secondaire sur le fond le plus sombre", S["encre2"], S["papier"], 4.5),
    ("sombre", "texte secondaire sur le carton", S["encre2"], S["creme"], 4.5),
    ("sombre", "texte secondaire sur une feuille", S["encre2"], S["feuille"], 4.5),
    ("sombre", "libellé du bouton plein", S["sur-accent"], S["accent"], 4.5),
    ("sombre", "liens (vert clair) sur une feuille", S["accent"], S["feuille"], 4.5),
    ("sombre", "« Quitter la partie » sur le carton", S["danger"], S["creme"], 4.5),
    ("sombre", "bord du champ sur le carton", S["encre2"], S["creme"], 3),
    ("sombre", "score et temps sur leur étiquette", S["encre"], S["etiquette"], 4.5),
    ("sombre", "tranche d'une étiquette contre le sol de la carte", S["tr-etiquette"], CARTE["sombre"]["sol"], 3),
    ("sombre", "tranche d'une étiquette contre l'étiquette", S["tr-etiquette"], S["etiquette"], 3),
    ("sombre", "attribution : texte sur le carton de la lèvre", S["encre"], S["feuille"], 4.5),
    ("sombre", "contour de « Recentrer » contre le sol de la carte", S["encre2"], CARTE["sombre"]["sol"], 3),
    ("sombre", "onglet fermé (texte secondaire) sur la couche de derrière", S["encre2"], S["feuille-dos"], 4.5),
    ("sombre", "barre d'une couleur prise sur son logement", "#9CA096", "#101310", 3),
    ("sombre", "bouton Google", S["google-texte"], S["google"], 4.5),
    # Repère seulement : face contre territoire. Le bord utile est la tranche claire, mesurée au-dessus.
    ("sombre", "étiquette contre le bleu du joueur (repère)", S["etiquette"], JOUEURS["bleu"], 1),
]
# Les dix jetons : en clair, la tranche foncée fait le bord sur le papier ; en sombre, la tranche claire sur la feuille.
for nom, couleur in JOUEURS.items():
    PAIRES.append(("clair", f"jeton {nom} : sa tranche contre le papier", foncer(couleur, 0.62), C["feuille"], 3))
    PAIRES.append(("sombre", f"jeton {nom} : sa tranche contre la feuille", meler(couleur, "#EDEAE0", 0.45), S["feuille"], 3))

if __name__ == "__main__":
    rate = 0
    for mode, quoi, couleur, fond, seuil in PAIRES:
        c = contraste(couleur, fond)
        rate += c < seuil
        print(f"{mode:6} | {quoi:58} | {couleur} sur {fond} | {c:5.2f} | seuil {seuil} | {'ok' if c >= seuil else 'INSUFFISANT'}")
    print(f"{len(PAIRES)} paires, {rate} sous leur seuil")
    sys.exit(1 if rate else 0)
