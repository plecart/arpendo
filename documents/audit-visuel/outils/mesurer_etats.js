/* La mesure d'un écran posé, évaluée dans la page par mesurer_etats.py, qui dit ce qu'elle cherche : elle rend la liste des soucis. */
(() => {
const ecran = document.querySelector("#scene > .ecran"), W = innerWidth, H = innerHeight, soucis = new Set();
const COIN = 48, MARGE = 8, BAS = 30, CIBLE = 48, FEUILLE = .55, ECART = 48, BARRE = 24;
const PSEUDO_TRONQUE = ".nouvelle .pseudo";
const nomme = e => (e.getAttribute?.("aria-label") || e.textContent.trim().replace(/\s+/g, " ")).slice(0, 32) || e.className.baseVal || e.className || e.tagName;
const boite = r => ({ g: r.left, h: r.top, d: r.right, b: r.bottom }), cadre = e => boite(e.getBoundingClientRect());
const coupe = (r, c) => ({ g: Math.max(r.g, c.g), h: Math.max(r.h, c.h), d: Math.min(r.d, c.d), b: Math.min(r.b, c.b) });
const vide = r => r.d - r.g < 1 || r.b - r.h < 1;
const deborde = (r, c) => r.g < c.g - 1 || r.d > c.d + 1 || r.h < c.h - 1 || r.b > c.b + 1;
const defile = e => /auto|scroll/.test(getComputedStyle(e).overflowY);
/* Sous un voile, seule compte la surface posée dessus. */
const voile = [...ecran.querySelectorAll(".voile")].pop(), portee = voile ? voile.nextElementSibling : ecran;
const horsJeu = e => e.closest(".etat, .clavier, .vignettes, .pion, [aria-hidden=true]:not(.ic)") || !portee.contains(e);

/* Ce qu'un élément montre : son rectangle, coupé par les zones qui défilent ; un autre parent qui le coupe le rogne. */
function visible(e, r, nom) {
  for (let p = e.matches(PSEUDO_TRONQUE) ? e : e.parentElement; p && p !== ecran.parentElement; p = p.parentElement) {
    const s = getComputedStyle(p); if (s.overflow === "visible") continue;
    const reste = coupe(r, cadre(p));
    if (p.matches(PSEUDO_TRONQUE)) { r = reste; continue; }
    if (!defile(p) && deborde(r, reste)) soucis.add(p === ecran ? `déborde de l'écran : ${nom}` : `rogné par .${p.className} : ${nom}`);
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
  for (const e of portee.querySelectorAll("button, a, [role=tab], .onglet, .jeton, .crans, .mot, .grand-nom, .code > div")) {
    if (horsJeu(e)) continue;
    const q = cadre(e), nom = `cible « ${nomme(e)} »`, vu = visible(e, q, nom);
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
/* La flèche « Rejoindre » épouse la pointe du champ du code : leurs rectangles se recouvrent, pas eux. */
const emboites = (a, b) => a.parentElement === b.parentElement && a.parentElement.matches(".code");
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
    if (dedans && deborde(a.r, cadre(dedans))) soucis.add(`sort de son bouton : ${a.nom}`);
    const surface = a.e.closest(".cadre, .bandeau, .feuille, .boite");
    if (surface && deborde(a.r, cadre(surface))) soucis.add(`sort de .${surface.classList[0]} : ${a.nom}`);
    if (a.r.h < BARRE) soucis.add(`sous la barre d'état : ${a.nom}`);
    if (dansUnCoin(p) && finDuDefilement(a.e)) soucis.add(`dans un coin : ${a.nom}`);
    if (a.r.b > H - BAS + .5 && finDuDefilement(a.e)) soucis.add(`à moins de ${BAS} dp du bas : ${a.nom}`);
    for (const b of t.slice(i + 1)) if (a.n !== b.n && recouvre(p, polygone(b.r))) soucis.add(`se recouvrent : ${a.nom} et ${b.nom}`);
    for (const b of c) if (!b.e.contains(a.e) && !a.e.contains(b.e) && recouvre(p, b.p)) soucis.add(`se recouvrent : ${a.nom} et ${b.nom}`);
  });
  c.forEach((a, i) => {
    if (dansUnCoin(a.p) && finDuDefilement(a.e)) soucis.add(`dans un coin : ${a.nom}`);
    for (const b of c.slice(i + 1)) if (!a.e.contains(b.e) && !b.e.contains(a.e) && !emboites(a.e, b.e) && recouvre(a.p, b.p)) soucis.add(`se recouvrent : ${a.nom} et ${b.nom}`);
  });
  for (const pose of portee.querySelectorAll(".bandeau, .clavier")) {
    const p = polygone(cadre(pose));
    for (const a of [...t, ...c]) if (!pose.contains(a.e) && recouvre(p, a.p || polygone(a.r))) soucis.add(`couvert par .${pose.className} : ${a.nom}`);
  }
}
/* La feuille, la boîte et ses actions, où que le contenu ait défilé. */
function surfaces() {
  const place = s => { const e = ecran.querySelector(s); return e && cadre(e); };
  const feuille = place(".feuille"), pose = place(".boite"), dessous = place(".devant > .clavier, .devant > .pied");
  if (feuille && feuille.b - feuille.h > H * FEUILLE + .5) soucis.add(`feuille haute de ${Math.round((feuille.b - feuille.h) / H * 100)} % de l'écran`);
  if (pose && pose.h < BARRE) soucis.add("boîte sous la barre d'état");
  if (pose && pose.b > (dessous ? dessous.h : H) + .5) soucis.add("boîte sous le clavier ou la mention");
  for (const [action, voisine] of [[".boite .action", ".annuler"], [".deconnexion", ".rangs .supprimer"]].map(paire => paire.map(place)))
    if (action && voisine && voisine.h - action.b < ECART - .5) soucis.add(`${Math.round(voisine.h - action.b)} dp avant la voisine d'une action destructive`);
}
const seVoit = e => !!e?.checkVisibility({ opacityProperty: true, visibilityProperty: true });
/* Ce qui se pose par-dessus est devant le reste ; une boîte, ou une feuille à titre, sur un voile entier. */
function calques() {
  for (const e of voile ? [portee] : ecran.querySelectorAll(".bandeau, .feuille")) {
    const r = cadre(e);
    if (!e.contains(document.elementFromPoint((r.g + r.d) / 2, (r.h + r.b) / 2))) soucis.add(`.${e.classList[0]} sous un autre calque`);
  }
  for (const e of ecran.querySelectorAll(".boite, .feuille:has(.titre)")) {
    const dessous = e.previousElementSibling, r = dessous?.matches(".voile") && seVoit(dessous) && cadre(dessous);
    if (!r || r.g > 0 || r.h > 0 || r.d < W) soucis.add(`.${e.classList[0]} sans son voile`);
  }
}
/* Les messages, leur icône, le bouton qui les suit, et ce qui tourne en attendant. */
function messages() {
  for (const e of ecran.querySelectorAll("[role=status], [role=status] :is(p, span, b), .nouvelle, .rien, .seul-ici p, .partis, .mis-a-jour")) if (!seVoit(e)) soucis.add(`message invisible : ${nomme(e)}`);
  for (const e of ecran.querySelectorAll(".bandeau, .avis, .grand-nom:is(.refus, .alerte)")) if (!seVoit(e.querySelector(".ic"))) soucis.add(`sans icône de sévérité : ${nomme(e)}`);
  for (const e of ecran.querySelectorAll(".secondaire")) { const ecart = Math.round(cadre(e).h - cadre(e.previousElementSibling).b); if (ecart < MARGE) soucis.add(`${ecart} dp entre un message et « ${nomme(e)} »`); }
  for (const e of ecran.querySelectorAll(".indicateur")) visible(e, cadre(e), "indicateur");
}
function boutonsEteints() {
  const accent = getComputedStyle(ecran).getPropertyValue("--action"), allume = `rgb(${[1, 3, 5].map(i => parseInt(accent.slice(i, i + 2), 16)).join(", ")})`;
  for (const e of portee.querySelectorAll("button:disabled")) if (getComputedStyle(e).backgroundColor === allume) soucis.add(`éteint, mais l'air allumé : ${nomme(e)}`);
}
/* La mention se lit sous la carte, au-dessus de tout voile ; le clavier, lui, la recouvre. */
function mentionMapbox() {
  if (!ecran.querySelector(".carte") || ecran.querySelector(".clavier")) return;
  const liens = [...([...ecran.querySelectorAll(".mapbox")].pop()?.children ?? [])], vu = r => document.elementFromPoint((r.g + r.d) / 2, (r.h + r.b) / 2);
  if (!liens.length || liens.some(e => vu(cadre(e)) !== e)) soucis.add("mention Mapbox couverte ou absente");
}
/* Derrière une feuille, le personnage et sa tuile, au centre de la carte 12 dp plus bas. Les écrans validés gardent leur écart. */
function personnageAuMilieu() {
  const place = s => cadre(ecran.querySelector(s)), milieu = r => (r.h + r.b) / 2;
  if (!ecran.matches(".nouveau:has(.pion-haut)")) return;
  const visible = (place(ecran.querySelector(".bandeau") ? ".bandeau" : ".cadre.score").b + place(".feuille").h) / 2;
  for (const [qui, ecart] of [["personnage", milieu(place(".pion-haut .pion")) - visible], ["carte", milieu(place(".carte")) - visible - 12]])
    if (Math.abs(ecart) > 2) soucis.add(`${qui} à ${Math.round(ecart)} dp du milieu de ce qui reste visible`);
}
/* L'écran Jeu : ce qui est posé sur la carte. */
function surLaCarte() {
  const tous = s => [...ecran.querySelectorAll(s)], forme = e => polygone(cadre(e), e.matches(".piece"));
  const poses = tous(".piece, .bandeau, .gain"), nouvelles = tous(".nouvelle");
  for (const e of [...poses, ...nouvelles]) for (const lien of tous(".mapbox > *")) if (recouvre(forme(e), forme(lien))) soucis.add(`posé sur la mention Mapbox : ${nomme(e)}`);
  for (const n of nouvelles) for (const e of poses) if (recouvre(forme(n), forme(e))) soucis.add(`une nouvelle touche « ${nomme(e)} » : ${nomme(n)}`);
  /* La part couverte se compte sur la hauteur du dessin, contour et ombre compris. */
  const personnage = ecran.querySelector(":scope > .pion, .pion-haut .pion");
  if (personnage) for (const e of [...poses, ...nouvelles]) {
    const corps = cadre(personnage), couvert = coupe(corps, cadre(e));
    if (!vide(couvert)) soucis.add(`personnage couvert à ${Math.round((couvert.b - couvert.h) / (corps.b - corps.h) * 100)} % par .${e.classList[0]}`);
  }
  if (!ecran.querySelector(".motif")) return;
  const [haut, bandeau, bas] = [".cadre.score", ".bandeau", ".pied"].map(s => cadre(ecran.querySelector(s)));
  const ecart = Math.round((bandeau.h + bandeau.b - haut.b - bas.h) / 2);
  if (Math.abs(ecart) > 1) soucis.add(`bandeau à ${ecart} dp du milieu de la carte masquée`);
}
surfaces();
calques();
messages();
boutonsEteints();
mentionMapbox();
personnageAuMilieu();
surLaCarte();
iconesMalCentrees();
const zones = [...portee.querySelectorAll("*"), portee].filter(e => defile(e) && e.scrollHeight > e.clientHeight + 1);
mesurer(); if (zones.length) { zones.forEach(z => z.scrollTop = z.scrollHeight); mesurer(); }
return [...soucis];
})()
