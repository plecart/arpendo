"""Écrit index.html : l'état actuel et les directions côte à côte, écran par écran (un seul fichier, images comprises).

Usage
    python page_finale.py      # lit directions/directions.json et captures/

directions.json : [{"id": "a", "nom": "…", "phrase": "…", "note": "…"}, …], dans l'ordre d'affichage ; « note »,
facultative, s'affiche sous le nom (recommandation, moyenne du jury).
"""

import base64
import html
import io
import json
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from PIL import Image

AUDIT = Path(__file__).resolve().parents[1]
CAPTURES = AUDIT / "captures"
JEU = "maquettes/jeu-{}.png"
# Écran : titre, sorte de fenêtre, images de l'état actuel en clair puis en sombre (chemin, légende).
ECRANS = [
    ("connexion", "Connexion", "app", [("unity/connexion-normal-clair.png", "app")], [("unity/connexion-normal-sombre.png", "app")]),
    ("pseudo", "Choix du pseudo", "app", [("unity/pseudo-disponible-clair.png", "app")], [("unity/pseudo-disponible-sombre.png", "app")]),
    ("accueil", "Accueil", "app", [("unity/accueil-repos-clair.png", "app"), ("telephone/accueil-repos-clair.png", "app, sur le téléphone")],
     [("unity/accueil-repos-sombre.png", "app"), ("telephone/accueil-repos-sombre.png", "app, sur le téléphone")]),
    ("couleur", "Choix de la couleur", "app", [("unity/feuille-couleur-choisie-clair.png", "app"), ("telephone/feuille-couleur-8-clair.png", "app, sur le téléphone")],
     [("unity/feuille-couleur-choisie-sombre.png", "app"), ("telephone/feuille-couleur-8-sombre.png", "app, sur le téléphone")]),
    ("jeu", "Écran Jeu", "app", [("telephone/jeu-decentre-clair.png", "app, sur le téléphone"), (JEU.format("etat-nominal-clair"), "maquette")],
     [("telephone/jeu-decentre-sombre.png", "app, sur le téléphone"), (JEU.format("mode-sombre-sombre"), "maquette")]),
    ("partie", "Feuille Partie, joueurs", "app", [("maquettes/partie-joueurs-ouvert-par-le-bouton-d-action-clair.png", "maquette")], []),
    ("inviter", "Feuille Partie, inviter", "app", [("maquettes/partie-inviter-clair.png", "maquette")], []),
    ("parametres", "Paramètres", "app", [("maquettes/parametres-modale-depuis-la-partie-clair.png", "maquette")], []),
    ("cgu", "Conditions d'utilisation, mobile", "mobile", [("site/cgu-mobile-clair.png", "site")], [("site/cgu-mobile-sombre.png", "site")]),
    ("suppression", "Suppression du compte, mobile", "mobile", [("site/suppression-du-compte-mobile-clair.png", "site")], [("site/suppression-du-compte-mobile-sombre.png", "site")]),
    ("cgu-bureau", "Conditions d'utilisation, ordinateur", "bureau", [("site/cgu-bureau-clair.png", "site")], [("site/cgu-bureau-sombre.png", "site")]),
    ("suppression-bureau", "Suppression du compte, ordinateur", "bureau", [("site/suppression-du-compte-bureau-clair.png", "site")], [("site/suppression-du-compte-bureau-sombre.png", "site")]),
]
LARGEURS = {"app": 540, "mobile": 540, "bureau": 1080}


def integrer(chemin, sorte):
    image = Image.open(CAPTURES / chemin).convert("RGB")
    largeur = LARGEURS[sorte]
    image = image.resize((largeur, round(image.height * largeur / image.width)), Image.LANCZOS)
    tampon = io.BytesIO()
    image.save(tampon, "WEBP", quality=80, method=4)
    return image.size, "data:image/webp;base64," + base64.b64encode(tampon.getvalue()).decode()


def vues(directions):
    """Chaque vue : colonne, écran, mode, chemin, légende. Un mode sans image reprend le clair, et le dit."""
    for ecran, titre, sorte, clair, sombre in ECRANS:
        for mode, liste in (("clair", clair), ("sombre", sombre)):
            manque = " (n'existe qu'en clair)" if mode == "sombre" and not sombre else ""
            for chemin, legende in liste or clair:
                yield "actuel", ecran, mode, chemin, legende + manque, sorte
            for d in directions:
                yield d["id"], ecran, mode, f"directions/{d['id']}/{ecran}-{mode}.png", "", sorte


def page(directions):
    toutes = list(vues(directions))
    with ThreadPoolExecutor(8) as equipe:
        images = list(equipe.map(lambda v: integrer(v[3], v[5]), toutes))
    cases = {}
    for (colonne, ecran, mode, _, legende, _), ((l, h), adresse) in zip(toutes, images):
        nom = "État actuel" if colonne == "actuel" else next(d["nom"] for d in directions if d["id"] == colonne)
        titre = next(e[1] for e in ECRANS if e[0] == ecran)
        cases.setdefault((ecran, colonne), []).append(
            f'<button class="vue {mode}" data-nom="{html.escape(nom)}" data-ecran="{html.escape(titre)}">'
            f'<img src="{adresse}" width="{l}" height="{h}" alt="{html.escape(f"{titre}, {nom}, mode {mode}")}" loading="lazy">'
            + (f"<small>{html.escape(legende)}</small>" if legende else "") + "</button>")
    colonnes = [{"id": "actuel", "nom": "État actuel", "phrase": "Ce que montrent le téléphone, l'app, les maquettes et le site aujourd'hui."}] + directions
    entetes = "".join(
        f'<th scope="col"><strong>{html.escape(c["nom"])}</strong>'
        + (f'<em>{html.escape(c["note"])}</em>' if c.get("note") else "") + f'<span>{html.escape(c["phrase"])}</span></th>' for c in colonnes)
    lignes = "".join(
        f'<tbody class="{sorte}" id="{ecran}"><tr class="titre"><th colspan="{len(colonnes)}" scope="colgroup"><h2>{html.escape(titre)}</h2></th></tr><tr>'
        + "".join(f'<td>{"".join(cases[ecran, c["id"]])}</td>' for c in colonnes) + "</tr></tbody>"
        for ecran, titre, sorte, _, _ in ECRANS)
    sauts = "".join(f'<option value="{e[0]}">{html.escape(e[1])}</option>' for e in ECRANS)
    return MODELE.replace("%SAUTS%", sauts).replace("%ENTETES%", entetes).replace("%LIGNES%", lignes).replace("%N%", str(len(directions)))


MODELE = """<!doctype html>
<html lang="fr"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Arpendo — état actuel et directions</title>
<style>
:root { --l: 196px; color-scheme: light; }
* { box-sizing: border-box; }
body { margin: 0; background: #d9dbd6; color: #1a1d18; font: 15px/1.45 system-ui, sans-serif; }
header { padding: 28px 24px 18px; max-width: 70ch; }
h1 { margin: 0 0 8px; font-size: 26px; line-height: 1.2; font-weight: 650; }
header p { margin: 0; }
.barre { position: sticky; top: 0; left: 0; z-index: 3; display: flex; flex-wrap: wrap; gap: 10px 24px; align-items: center;
  width: 100vw; max-width: 100%; padding: 10px 24px; background: #1a1d18; color: #f1ede2; }
.barre label { display: inline-flex; gap: 8px; align-items: center; min-height: 32px; }
.barre select { font: inherit; padding: 4px 8px; }
.cadre { overflow: auto; height: calc(100vh - 52px); }
table { border-collapse: collapse; }
thead th { position: sticky; top: 0; z-index: 2; width: calc(var(--l) + 24px); padding: 12px; background: #c9ccc5; text-align: left; vertical-align: top; font-weight: 400; }
thead strong { display: block; font-size: 16px; } thead em { display: block; font-style: normal; font-weight: 600; font-size: 13px; }
thead span { display: block; font-size: 13px; line-height: 1.35; }
thead th:first-child, tbody td:first-child { position: sticky; left: 0; background: #c0c4bb; }
thead th:first-child { z-index: 3; } tbody td:first-child { z-index: 1; }
.titre th { text-align: left; padding: 26px 12px 4px; } h2 { position: sticky; left: 12px; display: inline-block; margin: 0; font-size: 19px; }
tbody { scroll-margin-top: 140px; }
td { padding: 8px 12px; vertical-align: top; }
.vue { display: none; width: var(--l); padding: 0; margin: 0 0 10px; border: 0; background: none; font: inherit; color: inherit; text-align: left; cursor: zoom-in; }
.vue img { display: block; width: 100%; height: auto; } .vue small { display: block; padding-top: 4px; }
body:has(#clair:checked) .vue.clair, body:has(#sombre:checked) .vue.sombre { display: block; }
:focus-visible { outline: 3px solid #3b6df4; outline-offset: 2px; }
dialog { width: 100vw; height: 100vh; max-width: none; max-height: none; border: 0; padding: 0; background: #1a1d18; color: #f1ede2; }
dialog .duo { display: flex; justify-content: center; gap: 32px; height: calc(100vh - 64px); padding: 0 24px 24px; }
dialog figure { margin: 0; display: flex; flex-direction: column; min-width: 0; } dialog figcaption { padding: 4px 0 8px; font-weight: 600; }
dialog img { min-height: 0; flex: 1; object-fit: contain; object-position: top; max-width: 100%; }
dialog .barre { background: none; }
dialog button { font: inherit; min-height: 40px; padding: 0 14px; border: 1px solid #9ca096; background: none; color: inherit; cursor: pointer; }
</style></head><body>
<header><h1>Arpendo : l'état actuel et %N% directions</h1>
<p>Les mêmes écrans, avec les mêmes textes, dessinés de %N% façons. La première colonne montre ce qui existe. Clique sur une image pour la comparer en grand à l'état actuel, puis passe d'une direction à l'autre avec les flèches du clavier.</p></header>
<div class="barre"><label><input type="radio" name="mode" id="clair" checked> Clair</label><label><input type="radio" name="mode" id="sombre"> Sombre</label>
<label>Aller à <select id="saut">%SAUTS%</select></label><label>Taille <input type="range" id="taille" min="140" max="420" value="196"></label></div>
<div class="cadre"><table><thead><tr>%ENTETES%</tr></thead>%LIGNES%</table></div>
<dialog aria-label="Comparaison en grand"><div class="barre"><button id="avant">Précédente</button><button id="apres">Suivante</button><span id="quoi"></span><button id="fermer">Fermer</button></div>
<div class="duo"><figure><figcaption>État actuel</figcaption><img id="gauche" alt=""></figure><figure><figcaption id="nom"></figcaption><img id="droite" alt=""></figure></div></dialog>
<script>
const $ = s => document.querySelector(s), grand = $("dialog"); let ligne = [], rang = 0;
$("#saut").onchange = e => $("#" + e.target.value).scrollIntoView();
$("#taille").oninput = e => document.documentElement.style.setProperty("--l", e.target.value + "px");
const montrer = () => { const v = ligne[rang], i = v.querySelector("img"); $("#droite").src = i.src; $("#droite").alt = i.alt; $("#nom").textContent = v.dataset.nom;
  const a = ligne[0].querySelector("img"); $("#gauche").src = a.src; $("#gauche").alt = a.alt; $("#quoi").textContent = v.dataset.ecran; };
const aller = pas => { rang = 1 + (rang - 1 + pas + ligne.length - 1) % (ligne.length - 1); montrer(); };
document.querySelectorAll(".vue").forEach(v => v.onclick = () => { ligne = [...v.closest("tr").querySelectorAll(".vue")].filter(x => x.offsetParent);
  rang = Math.max(1, ligne.indexOf(v)); montrer(); grand.showModal(); });
$("#avant").onclick = () => aller(-1); $("#apres").onclick = () => aller(1); $("#fermer").onclick = () => grand.close();
grand.onkeydown = e => { if (e.key === "ArrowRight") aller(1); if (e.key === "ArrowLeft") aller(-1); };
</script></body></html>"""

if __name__ == "__main__":
    choisies = json.loads((AUDIT / "directions" / "directions.json").read_text(encoding="utf-8"))
    sortie = AUDIT / "index.html"
    sortie.write_text(page(choisies), encoding="utf-8", newline="\n")
    print(f"{sortie} : {sortie.stat().st_size / 1e6:.1f} Mo")
