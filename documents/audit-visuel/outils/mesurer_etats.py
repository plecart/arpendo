"""Mesure les états de la direction « g » dans la page : ce que l'œil laisse passer sur une capture.

Usage
    python outils/mesurer_etats.py                    # tous les cas dessinés ; code 1 s'il reste un souci
    python outils/mesurer_etats.py --famille pages    # ou --issue 250, ou --ecrans accueil-200,compte-banni
    python outils/mesurer_etats.py --temoins          # sème un défaut de chaque sorte, et vérifie que chacun rougit

De jour (la nuit ne change que les couleurs), à 461 × 1024, et à 360 × 800 pour les cas denses. Une zone qui défile se mesure à ses
deux bouts : ce qu'elle cache d'un côté n'est pas un souci, ce qu'elle ne montre d'aucun côté en est un. Pour chaque écran :
    - texte tronqué, rogné, ou qui sort de son bouton — sauf le pseudo d'une nouvelle (UX §1.2) ;
    - débordement de l'écran ;
    - recouvrement de deux textes, de deux cibles, d'un texte et d'une cible, ou de l'un d'eux par un bandeau ou le clavier ;
    - texte ou cible à moins de 8 dp de l'arc d'un coin, compté à 48 dp ; texte à moins de 30 dp du bas (UX §2.3) ;
    - cible de moins de 48 dp de haut (UX §1.4) ;
    - icône qui n'est pas centrée sur la première ligne du texte de plusieurs lignes qu'elle accompagne (UX §1.9) ;
    - bouton éteint qui a l'air allumé (UX §1.9) ;
    - feuille plus haute que 55 % de l'écran, mention Mapbox comprise (UX §2.5) ; mention couverte ou absente devant la carte (UX §7.0) ;
    - boîte sous la barre d'état, le clavier ou la mention (UX §2.3) ;
    - sur le Jeu : nouvelle qui touche un bouton, un bandeau ou la plaque ; quoi que ce soit sur la mention (UX §7.0) ; bandeau d'une
      carte masquée ailleurs qu'en son milieu (UX §12.2) ;
    - moins de 48 dp entre une action destructive et sa voisine (UX §2.6, §8).
Puis, pour la famille Connexion : relief, signe et nom au même pixel dans tous les états, aux deux tailles, à 100 et 200 %,
et, à 100 %, une place assez haute sous le nom pour que le bouton ne bouge pas non plus.
Ce que l'outil ne voit pas : un contraste trop faible, un texte posé sur un dessin.
"""

import json
import sys
from itertools import product

from etats import DENSE, TELEPHONE, choisir, ecrans, lecteur, lire_les_cas, maquette, poser, tailles

MARQUE = ("connexion", "mise-a-jour", "compte-banni")

MESURE = r"""((police) => {
const ecran = document.querySelector("#scene > .ecran"), W = innerWidth, H = innerHeight, soucis = new Set();
const COIN = 48, MARGE = 8, BAS = 30, CIBLE = 48, FEUILLE = .55, ECART = 48, BARRE = 24;
const PSEUDO_TRONQUE = ".nouvelle .pseudo";
const nomme = e => (e.getAttribute?.("aria-label") || e.textContent.trim().replace(/\s+/g, " ")).slice(0, 32) || e.className.baseVal || e.className || e.tagName;
const boite = r => ({ g: r.left, h: r.top, d: r.right, b: r.bottom });
const coupe = (r, c) => ({ g: Math.max(r.g, c.g), h: Math.max(r.h, c.h), d: Math.min(r.d, c.d), b: Math.min(r.b, c.b) });
const vide = r => r.d - r.g < 1 || r.b - r.h < 1;
const defile = e => /auto|scroll/.test(getComputedStyle(e).overflowY);
/* Sous un voile, seule compte la surface posée dessus. */
const voile = [...ecran.querySelectorAll(".voile")].pop(), portee = voile ? voile.nextElementSibling : ecran;
const horsJeu = e => e.closest(".etat, .clavier, .vignettes, .pion, [aria-hidden=true]:not(.ic)") || !portee.contains(e);

/* Ce qu'un élément montre : son rectangle, coupé par les zones qui défilent ; un autre parent qui le coupe le rogne. */
function visible(e, r, nom) {
  for (let p = e.matches(PSEUDO_TRONQUE) ? e : e.parentElement; p && p !== ecran.parentElement; p = p.parentElement) {
    const s = getComputedStyle(p); if (s.overflow === "visible") continue;
    const reste = coupe(r, boite(p.getBoundingClientRect()));
    if (p.matches(PSEUDO_TRONQUE)) { r = reste; continue; }
    if (!defile(p) && (r.g < reste.g - 1 || r.d > reste.d + 1 || r.h < reste.h - 1 || r.b > reste.b + 1)) soucis.add(p === ecran ? `déborde de l'écran : ${nom}` : `rogné par .${p.className} : ${nom}`);
    if (defile(p) && !vide(reste) && (r.g < reste.g - 1 || r.d > reste.d + 1)) soucis.add(`coupé sur le côté : ${nom}`);
    r = reste; if (vide(r)) return null;
  }
  return r;
}
const finDuDefilement = e => { for (let p = e; p && p !== ecran; p = p.parentElement) if (defile(p) && p.scrollTop + p.clientHeight < p.scrollHeight - 1) return false; return true; };

/* Les textes, ligne par ligne. La hauteur d'une ligne de police dépasse ses lettres : on en retire le blanc. */
function textes() {
  const sortie = [], marche = document.createTreeWalker(portee, NodeFilter.SHOW_TEXT);
  for (let n = marche.nextNode(); n; n = marche.nextNode()) {
    const e = n.parentElement; if (!n.data.replace(/[\s\u200b]/g, "") || horsJeu(e) || getComputedStyle(e).visibility === "hidden") continue;
    const plage = document.createRange(); plage.selectNodeContents(n);
    for (const q of plage.getClientRects()) {
      const haut = q.height, r = boite(q); r.h += haut * .2; r.b -= haut * .06;
      const nom = `« ${nomme(e)} »`, vu = visible(e, r, nom); if (vu) sortie.push({ e, n, nom, r: vu });
    }
  }
  return sortie;
}
/* Les cibles, en polygones : un hexagone se touche dans l'hexagone, pas dans son rectangle (UX §1.4). */
const polygone = (r, hexagone) => { const l = r.d - r.g, q = (r.b - r.h) / 4, m = r.g + l / 2;
  return hexagone ? [[m, r.h], [r.d, r.h + q], [r.d, r.b - q], [m, r.b], [r.g, r.b - q], [r.g, r.h + q]] : [[r.g, r.h], [r.d, r.h], [r.d, r.b], [r.g, r.b]]; };
function cibles() {
  const sortie = [];
  for (const e of portee.querySelectorAll("button, a, [role=tab], .onglet, .jeton, .crans")) {
    if (horsJeu(e)) continue;
    const q = boite(e.getBoundingClientRect()), nom = `cible « ${nomme(e)} »`, vu = visible(e, q, nom);
    if (q.b - q.h < CIBLE - .5) soucis.add(`${nom} : ${Math.round(q.b - q.h)} dp de haut`);
    if (vu) sortie.push({ e, nom, r: vu, p: polygone(vu, e.matches(".jeton, .piece")) });
  }
  return sortie;
}
/* Deux polygones convexes se recouvrent si aucun axe ne les sépare ; un demi-point de jeu pour les arrondis. */
function recouvre(p, q) {
  for (const forme of [p, q]) for (let i = 0; i < forme.length; i++) {
    const [x1, y1] = forme[i], [x2, y2] = forme[(i + 1) % forme.length], l = Math.hypot(x2 - x1, y2 - y1) || 1, n = [(y2 - y1) / l, (x1 - x2) / l];
    const [a, b] = [p, q].map(f => f.map(([x, y]) => x * n[0] + y * n[1]));
    if (Math.min(Math.max(...a), Math.max(...b)) - Math.max(Math.min(...a), Math.min(...b)) < .5) return false;
  }
  return true;
}
/* Une icône et son texte partagent une rangée : quand il se replie, elle reste au milieu de sa première ligne. */
function iconesMalCentrees() {
  for (const icone of portee.querySelectorAll(".ic")) {
    const texte = icone.nextElementSibling || icone.nextSibling; if (!texte || horsJeu(icone) || !texte.textContent.trim()) continue;
    const plage = document.createRange(); plage.selectNodeContents(texte);
    const lignes = [...plage.getClientRects()], premiere = lignes[0], milieu = r => (r.top + r.bottom) / 2;
    if (!lignes.some(l => l.top > milieu(premiere))) continue;
    const ecart = Math.round(milieu(icone.getBoundingClientRect()) - milieu(premiere));
    if (Math.abs(ecart) > 2) soucis.add(`icône à ${ecart} dp de la première ligne : « ${nomme(texte)} »`);
  }
}
const dansUnCoin = p => p.some(([x, y]) => { const dx = x < COIN ? COIN - x : x > W - COIN ? x - W + COIN : 0, dy = y < COIN ? COIN - y : y > H - COIN ? y - H + COIN : 0; return dx && dy && Math.hypot(dx, dy) > COIN - MARGE + .5; });

function mesurer() {
  for (const e of portee.querySelectorAll("*")) {
    if (horsJeu(e) || e.closest("svg") || e.matches(PSEUDO_TRONQUE) || defile(e)) continue;
    const s = getComputedStyle(e);
    if (s.overflow !== "visible" && (e.scrollWidth > e.clientWidth + 1 || e.scrollHeight > e.clientHeight + 1) && e.textContent.trim()) soucis.add(`tronqué : ${nomme(e)}`);
  }
  const t = textes(), c = cibles();
  t.forEach((a, i) => {
    const p = polygone(a.r), dedans = a.e.closest("button, a, [role=tab], .onglet");
    if (dedans) { const q = boite(dedans.getBoundingClientRect()); if (a.r.g < q.g - 1 || a.r.d > q.d + 1 || a.r.h < q.h - 1 || a.r.b > q.b + 1) soucis.add(`sort de son bouton : ${a.nom}`); }
    const surface = a.e.closest(".cadre, .bandeau, .feuille, .boite"), s = surface && boite(surface.getBoundingClientRect());
    if (s && (a.r.g < s.g - 1 || a.r.d > s.d + 1 || a.r.h < s.h - 1 || a.r.b > s.b + 1)) soucis.add(`sort de .${surface.classList[0]} : ${a.nom}`);
    if (a.r.h < BARRE) soucis.add(`sous la barre d'état : ${a.nom}`);
    if (dansUnCoin(p) && finDuDefilement(a.e)) soucis.add(`dans un coin : ${a.nom}`);
    if (a.r.b > H - BAS + .5 && finDuDefilement(a.e)) soucis.add(`à moins de ${BAS} dp du bas : ${a.nom}`);
    for (const b of t.slice(i + 1)) if (a.n !== b.n && recouvre(p, polygone(b.r))) soucis.add(`se recouvrent : ${a.nom} et ${b.nom}`);
    for (const b of c) if (!b.e.contains(a.e) && !a.e.contains(b.e) && recouvre(p, b.p)) soucis.add(`se recouvrent : ${a.nom} et ${b.nom}`);
  });
  c.forEach((a, i) => {
    if (dansUnCoin(a.p) && finDuDefilement(a.e)) soucis.add(`dans un coin : ${a.nom}`);
    for (const b of c.slice(i + 1)) if (!a.e.contains(b.e) && !b.e.contains(a.e) && recouvre(a.p, b.p)) soucis.add(`se recouvrent : ${a.nom} et ${b.nom}`);
  });
  for (const pose of portee.querySelectorAll(".bandeau, .clavier")) {
    const p = polygone(boite(pose.getBoundingClientRect()));
    for (const a of [...t, ...c]) if (!pose.contains(a.e) && recouvre(p, a.p || polygone(a.r))) soucis.add(`couvert par .${pose.className} : ${a.nom}`);
  }
}
/* La feuille, la boîte et la mention, où que le contenu ait défilé. */
function surfaces() {
  const cadre = s => { const e = ecran.querySelector(s); return e && boite(e.getBoundingClientRect()); };
  const feuille = cadre(".feuille"), pose = cadre(".boite"), dessous = cadre(".devant > .clavier, .devant > .pied");
  if (feuille && feuille.b - feuille.h > H * FEUILLE + .5) soucis.add(`feuille haute de ${Math.round((feuille.b - feuille.h) / H * 100)} % de l'écran`);
  if (pose && pose.h < BARRE) soucis.add("boîte sous la barre d'état");
  if (pose && pose.b > (dessous ? dessous.h : H) + .5) soucis.add("boîte sous le clavier ou la mention");
  for (const [action, voisine] of [[".boite .action", ".annuler"], [".deconnexion", ".rangs .supprimer"]].map(paire => paire.map(cadre)))
    if (action && voisine && voisine.h - action.b < ECART - .5) soucis.add(`${Math.round(voisine.h - action.b)} dp avant la voisine d'une action destructive`);
  const accent = getComputedStyle(ecran).getPropertyValue("--action"), allume = `rgb(${[1, 3, 5].map(i => parseInt(accent.slice(i, i + 2), 16)).join(", ")})`;
  for (const e of portee.querySelectorAll(".action:disabled")) if (getComputedStyle(e).backgroundColor === allume) soucis.add(`éteint, mais l'air allumé : ${nomme(e)}`);
  if (ecran.querySelector(".carte") && !ecran.querySelector(".clavier"))
    for (const e of [...ecran.querySelectorAll(".mapbox")].pop()?.children || [ecran]) {
      const r = e.getBoundingClientRect(); if (document.elementFromPoint((r.left + r.right) / 2, (r.top + r.bottom) / 2) !== e || e === ecran) soucis.add("mention Mapbox couverte ou absente");
    }
}
/* L'écran Jeu : ce qui est posé sur la carte. */
function surLaCarte() {
  const tous = s => [...ecran.querySelectorAll(s)], forme = e => polygone(boite(e.getBoundingClientRect()), e.matches(".piece"));
  const poses = tous(".piece, .bandeau, .gain"), nouvelles = tous(".nouvelle");
  for (const e of [...poses, ...nouvelles]) for (const lien of tous(".mapbox > *")) if (recouvre(forme(e), forme(lien))) soucis.add(`posé sur la mention Mapbox : ${nomme(e)}`);
  for (const n of nouvelles) for (const e of poses) if (recouvre(forme(n), forme(e))) soucis.add(`une nouvelle touche « ${nomme(e)} » : ${nomme(n)}`);
  if (!ecran.querySelector(".motif")) return;
  const [haut, bandeau, bas] = [".cadre.score", ".bandeau", ".pied"].map(s => boite(ecran.querySelector(s).getBoundingClientRect()));
  const ecart = Math.round((bandeau.h + bandeau.b - haut.b - bas.h) / 2);
  if (Math.abs(ecart) > 1) soucis.add(`bandeau à ${ecart} dp du milieu de la carte masquée`);
}
surfaces();
surLaCarte();
iconesMalCentrees();
const zones = [...portee.querySelectorAll("*"), portee].filter(e => defile(e) && e.scrollHeight > e.clientHeight + 1);
mesurer(); if (zones.length) { zones.forEach(z => z.scrollTop = z.scrollHeight); mesurer(); }
return [...soucis];
})()"""

PLACE_DE_LA_MARQUE = """[".relief > i", ".relief > svg", ".ecran > .nom"].map(s => { const r = document.querySelector(s).getBoundingClientRect(); return [r.left, r.top, r.width, r.height].map(n => Math.round(n * 100) / 100); })"""

TROP_COURT = "(z => z.scrollHeight > z.clientHeight + 1)(document.querySelector('.sous'))"

# Un défaut de chaque sorte : l'écran où on le sème, ce qu'on y abîme, et le début du souci attendu.
TEMOINS = [
    ("connexion-echec", ".avis span", "display:block;width:120px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis", "tronqué"),
    ("connexion-echec", ".avis", "height:12px;overflow:hidden", "rogné"),
    ("pseudo-serveur", ".secondaire", "margin-left:200px", "déborde de l'écran"),
    ("pseudo-serveur", ".secondaire", "height:20px;min-height:0;font-size:60px", "sort de son bouton"),
    ("pseudo-serveur", ".sous-champ", "margin-top:-40px", "se recouvrent"),
    ("pseudo-serveur", ".secondaire", "margin-top:370px", "se recouvrent : cible"),
    ("pseudo-serveur", ".secondaire", "margin-top:-10px", "se recouvrent : « Le serveur"),
    ("accueil-localisation-refusee", ".bandeau", "top:60px", "couvert par .bandeau"),
    ("accueil-clavier", ".au-clavier", "bottom:20cqh", "couvert par .clavier"),
    ("accueil-30-min", ".creer", "bottom:-14px", "dans un coin : « fin"),
    ("accueil-30-min", ".rond", "margin:-20px -8px 0 0", "dans un coin : cible"),
    ("accueil-30-min", ".creer", "bottom:0", "à moins de 30 dp du bas"),
    ("connexion", ".google", "min-height:30px;height:30px", "cible « Se connecter avec Google » : 30 dp"),
    ("pseudo-vide", ".tete", "top:8px", "sous la barre d'état"),
    ("prudence-200", ".deux-regles li + li", "align-items:center", "icône à"),
    ("quitter", ".boite h2", "white-space:nowrap;font-size:60px", "coupé sur le côté"),
    ("joueurs-200", ".cadre .temps", "margin-top:60px", "sort de .cadre"),
    ("supprimer", ".boite .action", "background:var(--action)", "éteint, mais l'air allumé"),
    ("joueurs-dix", ".feuille", "max-height:70cqh", "feuille haute de 70 %"),
    ("parametres", ".feuille > .pied", "display:none", "mention Mapbox"),
    ("quitter", ".devant > .pied", "display:none", "mention Mapbox"),
    ("supprimer-clavier", ".boite", "max-height:none", "boîte sous la barre d'état"),
    ("supprimer-clavier", ".boite", "top:60%", "boîte sous le clavier"),
    ("quitter", ".ecart", "min-height:20px", "20 dp avant la voisine"),
    ("parametres-menu", ".rangs .supprimer", "margin-top:8px", "8 dp avant la voisine"),
    ("nouvelles-200", ".nouvelle:nth-child(2)", "max-width:200px", "rogné"),
    ("nouvelles-200", ".journal", "bottom:160px", "une nouvelle touche"),
    ("jeu-200", ".piece.partie", "bottom:40px", "posé sur la mention Mapbox"),
    ("jeu-masquee", ".bandeau", "top:200px", "bandeau à"),
]


def mesurer_un(page, nom, taille):
    page.cadrer(*taille, 1)
    poser(page, nom)
    return page.evaluer(MESURE)


def derriere(page, nom):
    """Ce qui se mesure pour un cas : lui-même, ou, d'une planche de vignettes, chaque état qu'elle réduit."""
    poser(page, nom)
    return page.evaluer("[...document.querySelectorAll('.vignettes .ecran')].map(e => e.dataset.ecran)") or [nom]


def mesurer_la_marque(page, noms):
    """La place de la marque dans chaque état de la famille Connexion, comparée à celle de la page Connexion."""
    soucis = []
    for taille in (TELEPHONE, DENSE):
        page.cadrer(*taille, 1)
        places = {}
        for nom in ("connexion", *noms):
            for police in ("", "200"):
                poser(page, nom, police=police)
                places[nom, police or "100"] = page.evaluer(PLACE_DE_LA_MARQUE)
                if not police and not nom.endswith("-200") and page.evaluer(TROP_COURT):
                    soucis.append(f"{nom} à {taille[0]} × {taille[1]} : la place sous le nom ne suffit pas, le bouton a bougé")
        attendue = places["connexion", "100"]
        soucis += [f"{nom} à {police} %, {taille[0]} × {taille[1]} : la marque a bougé, {place} au lieu de {attendue}"
                   for (nom, police), place in places.items() if place != attendue]
        print(f"Marque à {taille[0]} × {taille[1]} : {len(places)} relevés, relief, signe et nom en {attendue}")
    return soucis


def verifier_les_temoins(page):
    """Chaque défaut semé doit rougir, et l'écran sain être vert ; la marque aussi, une fois déplacée."""
    rates = []
    for nom, cible, style, attendu in TEMOINS:
        sains = mesurer_un(page, nom, TELEPHONE)
        poser(page, nom)
        page.evaluer(f"document.querySelector('#scene {cible}').style.cssText += {json.dumps(';' + style)}")
        trouves = page.evaluer(MESURE)
        rouge = any(souci.startswith(attendu) for souci in trouves) and not any(souci.startswith(attendu) for souci in sains)
        print("rougit" if rouge else "RESTE VERT", "·", attendu, "·", nom, cible)
        if not rouge:
            rates.append(f"{nom} {cible} : {trouves}")
    page.evaluer("globalThis.semee = document.head.appendChild(document.createElement('style')); semee.textContent = '[data-ecran=connexion-echec]>.nom{margin-bottom:1px}'")
    soucis = mesurer_la_marque(page, ["connexion-echec"])
    page.evaluer("semee.textContent = '[data-ecran=connexion-echec] .dit{height:200px}'")
    soucis += mesurer_la_marque(page, ["connexion-echec"])
    for attendu in ("la marque a bougé", "la place sous le nom ne suffit pas"):
        print("rougit" if any(attendu in souci for souci in soucis) else "RESTE VERT", "·", attendu)
        if not any(attendu in souci for souci in soucis):
            rates.append(attendu)
    return rates


def main():
    for flux in (sys.stdout, sys.stderr):
        flux.reconfigure(encoding="utf-8")
    analyseur = lecteur(__doc__)
    analyseur.add_argument("--temoins", action="store_true", help="vérifier l'outil lui-même")
    options, cas = analyseur.parse_args(), lire_les_cas()
    with maquette() as page:
        if options.temoins:
            sys.exit("\n".join(verifier_les_temoins(page)) or 0)
        dessines = ecrans(page)
        noms = [nom for nom in choisir(cas, options) if nom in dessines]
        soucis, mesures = [], 0
        for nom in noms:
            for etat, taille in product(derriere(page, nom), tailles(cas["ecrans"][nom])):
                mesures += 1
                soucis += [f"{etat} à {taille[0]} × {taille[1]} : {souci}" for souci in mesurer_un(page, etat, taille)]
        if famille := [nom for nom in noms if nom.startswith(MARQUE)]:
            soucis += mesurer_la_marque(page, famille)
    print(*soucis, f"{len(noms)} écrans, {mesures} mesures, {len(soucis)} soucis", sep="\n")
    sys.exit(1 if soucis else 0)


if __name__ == "__main__":
    main()
