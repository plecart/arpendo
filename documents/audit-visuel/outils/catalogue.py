"""Écrit catalogue.html : chaque élément de l'interface en images, à garder ou à jeter d'un clic (un seul fichier).

Usage
    python catalogue.py
"""

import base64
import html
import io
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from PIL import Image

AUDIT = Path(__file__).resolve().parents[1]
CAPTURES = AUDIT / "captures"
STYLES = {"actuel": "Aujourd'hui", "a": "Carte de randonnée", "b": "Tuiles géantes", "c": "Jeu de plateau",
          "d": "Carton découpé", "e": "Peinture de sentier", "f": "Affiche imprimée"}
JEU, SPEC = "@jeu", "@spec"
TOUT = None
# Élément : titre, question, largeur des images, conseil, puis par choix : style, ce qu'on voit, images (écran, découpe en dp).
ELEMENTS = [
    ("Avant la partie", [
        ("ambiance", "L'ambiance générale", "Commence ici. Quelle famille d'écrans te plaît ?", 760, "a", [
            (s, t, [("connexion", TOUT), (JEU, TOUT), ("partie", TOUT)]) for s, t in (
                ("actuel", "Du beige, un petit logo, une carte pâle."),
                ("a", "Du vert sombre et des courbes de niveau, comme une carte de montagne."),
                ("b", "D'énormes hexagones entrent par un bord. Franc, un peu dur."),
                ("c", "Tout est tuile, pion et coin coupé."),
                ("d", "Des couches de papier découpé. Le plus doux."),
                ("e", "Les marques de peinture des chemins. Le plus voyant."),
                ("f", "Un seul grand dessin par écran. Le plus graphique."))]),
        ("accueil", "L'accueil", "L'écran où l'on crée ou rejoint une partie.", 400, "a", [
            (s, t, [("accueil", TOUT)]) for s, t in (
                ("actuel", "Un logo, puis tout le formulaire tassé."), ("a", "Un paysage vert en haut, le formulaire dessous."),
                ("b", "Le logo en petit, « Créer » dans une grande masse verte."), ("c", "Un groupe de tuiles vertes en haut."),
                ("d", "Une colline de papier en haut."), ("e", "Le nom écrit dans un coup de peinture."),
                ("f", "Le logo géant, coupé par le bord."))]),
        ("code", "La case pour taper le code", "", 560, "a", [
            ("actuel", "Une boîte vide, puis un gros bouton gris.", [("accueil", (0, 298, 360, 492))]),
            ("a", "Six tirets, le bouton à côté.", [("accueil", (0, 306, 360, 440))]),
            ("b", "Une boîte noire, le bouton à côté.", [("accueil", (0, 118, 360, 246))]),
            ("c", "Six hexagones collés.", [("accueil", (0, 244, 360, 446))]),
            ("d", "Six cases séparées.", [("accueil", (0, 256, 360, 442))]),
            ("e", "Un panneau qui pointe vers le bouton.", [("accueil", (0, 280, 360, 410))]),
            ("f", "La boîte et le bouton soudés.", [("accueil", (0, 308, 360, 432))])]),
        ("duree", "Le réglage de la durée", "", 560, "a", [
            ("actuel", "Des points et un rond.", [("accueil", (0, 560, 360, 660))]),
            ("a", "Une règle, avec les durées écrites dessous.", [("accueil", (0, 516, 360, 618))]),
            ("b", "Un hexagone blanc sur fond vert.", [("accueil", (0, 514, 360, 612))]),
            ("c", "Une barre épaisse, une tuile comme poignée.", [("accueil", (0, 524, 360, 632))]),
            ("d", "Une barre et une poignée carrée.", [("accueil", (0, 516, 360, 614))]),
            ("e", "Un trait de peinture, la durée dans un panneau.", [("accueil", (0, 484, 360, 606))]),
            ("f", "Des points de plus en plus gros.", [("accueil", (0, 508, 360, 604))])]),
        ("couleur", "Choisir sa couleur : l'aperçu", "Ce que tu vois au moment de choisir.", 400, "a", [
            (s, t, [("couleur", TOUT)]) for s, t in (
                ("actuel", "Trois petits hexagones."), ("a", "Un vrai morceau de carte."), ("b", "Trois tuiles géantes."),
                ("c", "Un morceau de carte, et le haut de l'écran prend ta couleur."), ("d", "Une mini-ville en relief."),
                ("e", "Un morceau de carte à double trait."), ("f", "Un hexagone géant."))]),
        ("pastilles", "Les dix couleurs", "Regarde aussi comment une couleur déjà prise est marquée.", 560, "a", [
            ("actuel", "Des ronds. Prise : pâle et barrée.", [("couleur", (0, 552, 360, 704))]),
            ("a", "Des hexagones. Prise : rayée.", [("couleur", (0, 556, 360, 700))]),
            ("c", "Des hexagones. Prise : pâle et barrée.", [("couleur", (0, 558, 360, 700))]),
            ("d", "Des jetons de carton. Prise : presque vide.", [("couleur", (0, 540, 360, 698))]),
            ("e", "Des coups de pinceau. Prise : une croix.", [("couleur", (0, 540, 360, 702))])]),
    ]),
    ("Sur la carte", [
        ("territoires", "Les territoires", "Comment on voit à qui est quoi.", 400, "a", [
            ("actuel", "Ce qui est prévu aujourd'hui : les rues coupent tout.", [(SPEC, (0, 128, 360, 588))]),
            ("a", "Un bord foncé avec des filets, comme un rivage.", [("jeu", (0, 128, 360, 588))]),
            ("b", "Un bord foncé et un trait clair.", [("jeu", (0, 128, 360, 588))]),
            ("c", "Un trait noir entre les joueurs, blanc la nuit.", [("jeu", (0, 128, 360, 588))]),
            ("d", "Un bord un peu plus foncé que la couleur.", [("jeu", (0, 128, 360, 588))]),
            ("e", "Un double trait blanc autour du mien.", [("jeu", (0, 128, 360, 588))]),
            ("f", "Un trait d'encre partout.", [("jeu", (0, 128, 360, 588))])]),
        ("aprendre", "La prochaine tuile à prendre", "Le signe qui dit « avance par là ».", 400, "a", [
            ("actuel", "Rien ne la montre.", [(SPEC, (200, 66, 360, 216))]),
            ("a", "Un pointillé à ma couleur.", [("jeu", (200, 66, 360, 216))]),
            ("b", "Un trait plein à ma couleur.", [("jeu", (200, 66, 360, 216))]),
            ("e", "De petites marques aux coins.", [("jeu", (200, 66, 360, 216))]),
            ("f", "Un petit hexagone au centre.", [("jeu", (200, 66, 360, 216))])]),
        ("pion", "Mon pion", "", 300, "a", [
            (s, t, [(JEU, d)]) for s, t, d in (
                ("actuel", "Moitié crème, moitié bleu : une gélule.", (120, 340, 240, 460)),
                ("a", "Rayé, comme un piquet d'arpenteur.", (120, 306, 240, 426)), ("b", "Blanc, avec mon hexagone.", (120, 306, 240, 426)),
                ("c", "Une pièce blanche sur un socle.", (120, 306, 240, 426)), ("d", "Un cylindre blanc sur un socle.", (120, 326, 240, 446)),
                ("e", "Deux bandes bleues.", (120, 316, 240, 436)), ("f", "Tout bleu, avec un reflet.", (120, 306, 240, 426)))]),
        ("score", "Le score et le temps", "Le haut de l'écran.", 560, "a", [
            (s, t, [(JEU, (0, 0, 360, 130))]) for s, t in (
                ("actuel", "Deux bulles. Le gain cache le score."), ("a", "Deux onglets de papier, sur deux lignes."),
                ("b", "Un bandeau noir à dents."), ("c", "Un bandeau vert."), ("d", "Des étiquettes de papier."),
                ("e", "Un panneau fléché."), ("f", "Des bandes de papier, sans contour."))]),
        ("bas", "Le bas de l'écran", "La dernière nouvelle, le bouton « Partie » et le bouton pour revenir sur moi.", 560, "a", [
            (s, t, [(JEU, (0, 536, 360, 800))]) for s, t in (
                ("actuel", "Quatre messages empilés, un rond sans nom."), ("a", "Un onglet de papier, un bouton vert nommé."),
                ("b", "Des boîtes à contour noir."), ("c", "Un bandeau vert, une grande tuile qui dépasse."),
                ("d", "Une bande de carton."), ("e", "Un bouton fléché."), ("f", "Un gros hexagone noir."))]),
    ]),
    ("Pendant la partie", [
        ("joueurs", "La liste des joueurs", "", 480, "f", [
            ("actuel", "De petits hexagones, tous pareils.", [("partie", (0, 140, 360, 494))]),
            ("a", "Des hexagones égaux, ma ligne encadrée de bleu.", [("partie", (0, 366, 360, 716))]),
            ("b", "Ma ligne en noir.", [("partie", (0, 388, 360, 738))]),
            ("c", "De grosses tuiles en zigzag.", [("partie", (0, 390, 360, 732))]),
            ("d", "De petits jetons de carton.", [("partie", (0, 396, 360, 706))]),
            ("e", "Un trait de peinture, plus long quand on a plus de tuiles.", [("partie", (0, 362, 360, 712))]),
            ("f", "Un hexagone plus gros quand on a plus de tuiles.", [("partie", (0, 340, 360, 700))])]),
        ("inviter", "Le code à partager", "", 560, "a", [
            ("actuel", "Un petit code dans une boîte.", [("inviter", (0, 146, 360, 300))]),
            ("a", "Au sommet d'une colline.", [("inviter", (0, 410, 360, 626))]),
            ("b", "Simple, sur une bande.", [("inviter", (0, 460, 360, 622))]),
            ("c", "Une lettre par tuile.", [("inviter", (0, 450, 360, 632))]),
            ("d", "Une lettre par carton.", [("inviter", (0, 516, 360, 632))]),
            ("e", "Dans un coup de peinture.", [("inviter", (0, 414, 360, 618))]),
            ("f", "Géant, sur deux lignes.", [("inviter", (0, 338, 360, 648))])]),
        ("parametres", "Les paramètres", "", 400, "a", [
            (s, t, [("parametres", TOUT)]) for s, t in (
                ("actuel", "Une liste avec des icônes."), ("a", "Mon hexagone en grand, puis une liste simple."),
                ("b", "Un titre dans ma couleur, « Quitter » en bouton."), ("c", "Mon pion sur sa tuile, « Quitter » en bouton."),
                ("d", "Des feuilles de carton superposées."), ("e", "Mon pseudo dans un coup de peinture."),
                ("f", "Une grande tuile à ma couleur dans le coin."))]),
    ]),
    ("Le site", [
        ("telephone", "Les pages web, sur téléphone", "L'exemple des conditions d'utilisation.", 400, "a", [
            (s, t, [("cgu", TOUT)]) for s, t in (
                ("actuel", "Du texte, sans logo."), ("a", "Une couverture verte avec les courbes."), ("b", "Un bord en dents."),
                ("c", "Un groupe de tuiles."), ("d", "Une colline de papier."), ("e", "Le titre dans un coup de peinture."),
                ("f", "Le logo coupé par le coin."))]),
        ("ordinateur", "Les pages web, sur ordinateur", "", 720, "a", [
            (s, t, [("cgu-bureau", TOUT)]) for s, t in (
                ("actuel", "Une colonne au milieu du vide."), ("a", "Une couverture verte à gauche."), ("b", "Un bord en dents à gauche."),
                ("c", "Des tuiles autour du texte."), ("d", "Une bande de carton à gauche."), ("e", "Le titre peint en grand."),
                ("f", "Le logo géant à droite."))]),
    ]),
]
ACTUEL = {"connexion": ("unity/connexion-normal-{}.png",) * 2, "accueil": ("unity/accueil-repos-{}.png",) * 2,
          "couleur": ("unity/feuille-couleur-choisie-{}.png",) * 2,
          JEU: ("maquettes/jeu-etat-nominal-clair.png", "maquettes/jeu-mode-sombre-sombre.png"),
          "partie": ("maquettes/partie-joueurs-ouvert-par-le-bouton-d-action-clair.png",) * 2,
          "inviter": ("maquettes/partie-inviter-clair.png",) * 2,
          "parametres": ("maquettes/parametres-modale-depuis-la-partie-clair.png",) * 2,
          "cgu": ("site/cgu-mobile-{}.png",) * 2, "cgu-bureau": ("site/cgu-bureau-{}.png",) * 2}


def ouvrir(style, ecran, mode):
    if ecran == SPEC:
        return Image.open(AUDIT / "outils" / "kit" / f"carte-spec-{mode}.png").convert("RGB")
    if style == "actuel":
        return Image.open(CAPTURES / ACTUEL[ecran][mode == "sombre"].format(mode)).convert("RGB")
    return Image.open(CAPTURES / "directions" / style / f"{ecran.lstrip('@')}-{mode}.png").convert("RGB")


def image(style, vues, mode, largeur):
    """Une vue, ou plusieurs côte à côte."""
    morceaux = []
    for ecran, decoupe in vues:
        vue = ouvrir(style, ecran, mode)
        if decoupe:
            echelle = vue.width / 360
            vue = vue.crop(tuple(round(n * echelle) for n in decoupe))
        morceaux.append(vue)
    marge, haut = (12, round((largeur - 24) / 3 * 800 / 360)) if len(morceaux) > 1 else (0, None)
    if haut:
        morceaux = [m.resize((round(m.width * haut / m.height), haut), Image.LANCZOS) for m in morceaux]
        toile = Image.new("RGB", (sum(m.width for m in morceaux) + marge * (len(morceaux) - 1), haut), "#e4e6e1")
        x = 0
        for m in morceaux:
            toile.paste(m, (x, 0))
            x += m.width + marge
    else:
        toile = morceaux[0].resize((largeur, round(morceaux[0].height * largeur / morceaux[0].width)), Image.LANCZOS)
    tampon = io.BytesIO()
    toile.save(tampon, "WEBP", quality=80, method=4)
    return toile.size, "data:image/webp;base64," + base64.b64encode(tampon.getvalue()).decode()


def page():
    espace = lambda t: html.escape(t).replace("« ", "«&nbsp;").replace(" »", "&nbsp;»").replace(" :", "&nbsp;:")
    demandes = [(style, vues, mode, largeur) for _, elements in ELEMENTS for _, _, _, largeur, _, choix in elements
                for style, _, vues in choix for mode in ("clair", "sombre")]
    with ThreadPoolExecutor(8) as equipe:
        images = iter(list(equipe.map(lambda d: image(*d), demandes)))
    corps, sommaire, numero = [], [], 0
    total = sum(len(elements) for _, elements in ELEMENTS)
    for partie, elements in ELEMENTS:
        corps.append(f"<h2>{html.escape(partie)}</h2>")
        for cle, titre, question, largeur, conseil, choix in elements:
            numero += 1
            sommaire.append(f'<a href="#{cle}" data-vers="{cle}">{html.escape(titre)}</a>')
            cartes = []
            for style, texte, _ in choix:
                (l, h), jour = next(images)
                _, nuit = next(images)
                nom = f"{STYLES[style]} : {texte}"
                cartes.append(
                    f'<li class="carte" data-style="{style}" data-nom="{html.escape(STYLES[style])}">'
                    f'<button class="loupe" aria-label="Agrandir. {html.escape(nom)}"><img class="jour" src="{jour}" width="{l}" height="{h}" alt="" loading="lazy">'
                    f'<img class="nuit" src="{nuit}" width="{l}" height="{h}" alt="" loading="lazy"></button>'
                    f'<p><strong>{html.escape(STYLES[style])}</strong>{"<em>conseillé</em>" if style == conseil else ""}<span>{espace(texte)}</span></p>'
                    f'<div class="avis"><button data-avis="garder" aria-pressed="false">Garder</button><button data-avis="jeter" aria-pressed="false">Jeter</button></div></li>')
            corps.append(
                f'<section id="{cle}" data-titre="{html.escape(titre)}" data-conseil="{conseil}" style="--l:{largeur}px"><h3><b>{numero}</b> sur {total}</h3><h4>{espace(titre)}</h4>'
                + (f'<p class="question">{espace(question)}</p>' if question else "") + f'<ul>{"".join(cartes)}</ul></section>')
    return MODELE.replace("%CORPS%", "".join(corps)).replace("%SOMMAIRE%", "".join(sommaire)).replace("%TOTAL%", str(total))


MODELE = """<!doctype html>
<html lang="fr"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Arpendo : ce qu'on garde, ce qu'on jette</title>
<style>
:root { color-scheme: light; --vert: #123d1e; --rouge: #b3261e; }
* { box-sizing: border-box; } html { scroll-padding-top: 76px; scroll-behavior: smooth; }
body { margin: 0; background: #e4e6e1; color: #1a1d18; font: 17px/1.5 system-ui, sans-serif; padding-bottom: 60px; }
button { font: inherit; color: inherit; cursor: pointer; } :focus-visible { outline: 3px solid #3b6df4; outline-offset: 2px; }
header, main, #bilan { max-width: 1560px; margin: 0 auto; padding: 0 24px; }
header { padding-top: 32px; padding-bottom: 20px; } h1 { font-size: 34px; line-height: 1.15; margin: 0 0 10px; } header p { max-width: 62ch; margin: 0 0 14px; }
.barre { position: sticky; top: 0; z-index: 5; background: #1a1d18; color: #f1ede2; }
.barre > div { max-width: 1560px; margin: 0 auto; padding: 8px 24px; min-height: 60px; display: flex; flex-wrap: wrap; gap: 8px 20px; align-items: center; }
.barre strong { font-variant-numeric: tabular-nums; } .barre a, .barre button { min-height: 44px; display: inline-flex; align-items: center; padding: 0 16px; border: 1px solid #9ca096; background: none; color: inherit; text-decoration: none; }
.barre .fort { background: #c9f7be; color: #101310; border-color: #c9f7be; font-weight: 600; margin-left: auto; }
.aide button { min-height: 44px; padding: 0 16px; border: 1px solid #1a1d18; background: none; }
nav { display: flex; flex-wrap: wrap; gap: 6px 18px; font-size: 15px; } nav a { color: var(--vert); min-height: 28px; } nav a.fait { color: #5c6157; text-decoration: line-through; }
h2 { font-size: 26px; margin: 48px 0 0; padding-top: 20px; border-top: 3px solid #1a1d18; }
section { padding-top: 30px; } h3 { margin: 0; font-size: 14px; font-weight: 500; color: #5c6157; } h4 { margin: 0; font-size: 24px; line-height: 1.25; } .question { margin: 2px 0 0; }
ul { list-style: none; margin: 14px 0 0; padding: 0; display: grid; gap: 20px; grid-template-columns: repeat(auto-fill, minmax(min(100%, calc(var(--l) * .62)), 1fr)); }
.carte { background: #fdfbf6; display: flex; flex-direction: column; border: 4px solid transparent; }
.loupe { border: 0; padding: 0; background: none; cursor: zoom-in; display: block; } .loupe img { width: 100%; height: auto; display: block; } .nuit, body.sombre .jour { display: none !important; } body.sombre .loupe .nuit { display: block !important; }
.carte p { margin: 0; padding: 12px 12px 10px; flex: 1; } .carte strong, .carte span { display: block; } .carte span { font-size: 16px; line-height: 1.35; } .carte em { font-style: normal; font-size: 14px; color: var(--vert); font-weight: 600; }
.avis { display: grid; grid-template-columns: 1fr 1fr; } .avis button { min-height: 48px; border: 0; border-top: 1px solid #c7c3b5; background: none; font-weight: 600; } .avis button + button { border-left: 1px solid #c7c3b5; }
.avis button:hover { background: #f1ede2; }
.carte.garder { border-color: var(--vert); } .garder [data-avis=garder] { background: var(--vert) !important; color: #fff; }
.carte.jeter .loupe, .carte.jeter p { opacity: .28; } .jeter [data-avis=jeter] { background: var(--rouge) !important; color: #fff; }
#bilan { padding-top: 40px; } #bilan h2 { margin-top: 0; } #liste { padding: 0; margin: 12px 0; display: block; } #liste li { padding: 6px 0; border-bottom: 1px solid #c7c3b5; }
textarea { width: 100%; min-height: 220px; font: 15px/1.5 system-ui, sans-serif; padding: 12px; border: 1px solid #5c6157; background: #fdfbf6; color: inherit; }
#copier { min-height: 52px; padding: 0 24px; border: 0; background: var(--vert); color: #fff; font-weight: 600; margin-bottom: 12px; }
dialog { width: 100vw; height: 100vh; max-width: none; max-height: none; border: 0; background: rgba(16,19,16,.96); padding: 24px; cursor: zoom-out; } dialog img { width: 100%; height: 100%; object-fit: contain; }
@media (max-width: 640px) { header, main, #bilan { padding-left: 14px; padding-right: 14px; } h1 { font-size: 28px; } .barre > div { padding: 8px 14px; gap: 8px; } .barre a, .barre button { padding: 0 10px; font-size: 15px; } ul { gap: 12px; grid-template-columns: repeat(auto-fill, minmax(min(100%, calc(var(--l) * .4)), 1fr)); }  }
</style></head><body>
<header><h1>Ce qu'on garde, ce qu'on jette</h1>
<p>Regarde les images. Sous chacune, clique sur «&nbsp;Garder&nbsp;» ou «&nbsp;Jeter&nbsp;». Tu peux garder plusieurs choses pour un même élément, et sauter ce qui ne t'inspire pas. À la fin, un bouton copie tes choix : colle-les-moi dans la conversation. Pressé&nbsp;? Le premier bouton garde ce que je conseille, et tu changes ce qui ne te va pas.</p>
<p class="aide"><button id="conseils">Remplir avec les conseils</button> <button id="effacer">Tout effacer</button></p>
<nav aria-label="Éléments">%SOMMAIRE%</nav></header>
<div class="barre"><div><span><strong id="fait">0</strong> sur %TOTAL% choisis</span><button id="jour" aria-pressed="false">Voir de nuit</button><a class="fort" href="#bilan">Mes choix</a></div></div>
<main>%CORPS%</main>
<div id="bilan"><h2>Mes choix</h2><ul id="liste"></ul><button id="copier">Copier mes choix</button><textarea id="texte" readonly aria-label="Mes choix, en texte"></textarea></div>
<dialog><img alt=""></dialog>
<script>
const cle = "arpendo-catalogue", $ = s => document.querySelector(s), $$ = s => [...document.querySelectorAll(s)];
let avis = {}; try { avis = JSON.parse(localStorage.getItem(cle)) || {}; } catch {}
const id = x => x.closest("section").id + "/" + x.closest(".carte").dataset.style;
function peindre() {
  const lignes = []; let faits = 0;
  $$(".carte").forEach(c => { const a = avis[id(c)]; c.classList.toggle("garder", a === "garder"); c.classList.toggle("jeter", a === "jeter");
    c.querySelectorAll("[data-avis]").forEach(b => b.setAttribute("aria-pressed", b.dataset.avis === a)); });
  $("#liste").textContent = "";
  $$("section").forEach(s => { const par = a => [...s.querySelectorAll(".carte." + a)].map(c => c.dataset.nom + " (" + c.dataset.style + ")");
    const g = par("garder"), j = par("jeter"); if (g.length) faits++; $("[data-vers=" + s.id + "]").classList.toggle("fait", g.length > 0);
    const dit = g.length ? "garder " + g.join(" + ") : j.length ? "rien de gardé" : "pas d'avis";
    const li = document.createElement("li"), b = document.createElement("strong"); b.textContent = s.dataset.titre + " : "; li.append(b, dit); $("#liste").append(li);
    lignes.push("- " + s.dataset.titre + " : " + dit + (j.length ? " ; jeter " + j.join(", ") : "")); });
  $("#fait").textContent = faits; $("#texte").value = "Mes choix dans le catalogue Arpendo\\n" + lignes.join("\\n");
  try { localStorage.setItem(cle, JSON.stringify(avis)); } catch {}
}
document.addEventListener("click", e => { const b = e.target.closest("[data-avis]"); if (b) { const k = id(b); avis[k] === b.dataset.avis ? delete avis[k] : avis[k] = b.dataset.avis; peindre(); }
  const l = e.target.closest(".loupe"); if (l) { $("dialog img").src = l.querySelector(document.body.classList.contains("sombre") ? ".nuit" : ".jour").src; $("dialog").showModal(); } });
$("dialog").onclick = () => $("dialog").close();
$("#jour").onclick = e => { const n = document.body.classList.toggle("sombre"); e.target.textContent = n ? "Voir de jour" : "Voir de nuit"; e.target.setAttribute("aria-pressed", n); };
$("#conseils").onclick = () => { $$("section").forEach(s => { if (![...s.querySelectorAll(".carte")].some(c => avis[id(c)] === "garder")) avis[s.id + "/" + s.dataset.conseil] = "garder"; }); peindre(); };
let sur = false; $("#effacer").onclick = e => { if (!sur) { sur = true; e.target.textContent = "Vraiment tout effacer ?"; setTimeout(() => { sur = false; e.target.textContent = "Tout effacer"; }, 4000); return; } avis = {}; sur = false; e.target.textContent = "Tout effacer"; peindre(); };
$("#copier").onclick = async e => { const t = $("#texte"); t.select(); let ok = false; try { await navigator.clipboard.writeText(t.value); ok = true; } catch { ok = document.execCommand("copy"); }
  e.target.textContent = ok ? "Copié. Colle-les dans la conversation" : "Le texte est sélectionné : copie-le"; setTimeout(() => e.target.textContent = "Copier mes choix", 4000); };
peindre();
</script></body></html>"""

if __name__ == "__main__":
    sortie = AUDIT / "catalogue.html"
    sortie.write_text(page(), encoding="utf-8", newline="\n")
    print(f"{sortie} : {sortie.stat().st_size / 1e6:.1f} Mo")
