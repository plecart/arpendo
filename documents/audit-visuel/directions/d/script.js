/* Direction d — « Maquette ». Compose les écrans, découpe les couches, lit #ecran=…&mode=…&police=200. */
"use strict";

// ---------- Le signe : sa courbe extérieure sert de gabarit à toutes les couches ----------
const COURBE = "M75.21 73.21 L73.74 74.59 L72.19 75.87 L70.57 77.04 L68.88 78.10 L67.14 79.04 L65.35 79.85 L63.52 80.53 L61.67 81.07 L59.80 81.48 L57.92 81.74 L56.04 81.86 L54.16 81.84 L52.31 81.67 L50.48 81.35 L48.68 80.89 L46.92 80.30 L45.20 79.57 L43.53 78.70 L41.93 77.71 L40.38 76.60 L38.90 75.37 L37.49 74.04 L36.16 72.61 L34.91 71.09 L33.74 69.49 L32.65 67.81 L31.65 66.08 L30.74 64.28 L29.92 62.45 L29.19 60.58 L28.55 58.68 L28.02 56.77 L27.57 54.85 L27.23 52.94 L26.98 51.04 L26.84 49.16 L26.79 47.31 L26.84 45.50 L26.99 43.73 L27.24 42.02 L27.59 40.36 L28.04 38.76 L28.59 37.24 L29.24 35.78 L29.98 34.41 L30.82 33.11 L31.76 31.91 L32.79 30.79 L33.91 29.76 L35.11 28.82 L36.41 27.98 L37.78 27.24 L39.24 26.59 L40.76 26.04 L42.36 25.59 L44.02 25.24 L45.73 24.99 L47.50 24.84 L49.31 24.79 L51.16 24.84 L53.04 24.98 L54.94 25.23 L56.85 25.57 L58.77 26.02 L60.68 26.55 L62.58 27.19 L64.45 27.92 L66.28 28.74 L68.08 29.65 L69.81 30.65 L71.49 31.74 L73.09 32.91 L74.61 34.16 L76.04 35.49 L77.37 36.90 L78.60 38.38 L79.71 39.93 L80.70 41.53 L81.57 43.20 L82.30 44.92 L82.89 46.68 L83.35 48.48 L83.67 50.31 L83.84 52.16 L83.86 54.04 L83.74 55.92 L83.48 57.80 L83.07 59.67 L82.53 61.52 L81.85 63.35 L81.04 65.14 L80.10 66.88 L79.04 68.57 L77.87 70.19 L76.59 71.74 Z";
const CENTRE = [54, 51];           // le centre de l'hexagone du signe
const DANS_LE_SIGNE = [0.479, 0.463]; // ce centre, en part de la boîte du signe (viewBox 24.3 22.3 62 62)
const PTS = (COURBE.match(/-?\d+\.?\d*/g) || []).map(Number).reduce((liste, n, i, tous) =>
  i % 2 ? liste : liste.concat([[n - CENTRE[0], tous[i + 1] - CENTRE[1]]]), []);
const R0 = PTS.reduce((s, [x, y]) => s + Math.hypot(x, y), 0) / PTS.length;

function hasard(graine) { let a = graine * 2654435761 >>> 0; return () => ((a = Math.imul(a ^ a >>> 15, a | 1), a ^= a + Math.imul(a ^ a >>> 7, a | 61), (a ^ a >>> 14) >>> 0) / 4294967296); }

/** La courbe du signe agrandie : centre (cx, cy), rayon moyen r, tournée de rot degrés. */
function courbe(cx, cy, r, rot = 0) {
  const a = rot * Math.PI / 180, c = Math.cos(a), s = Math.sin(a), k = r / R0;
  return PTS.map(([x, y]) => [cx + (x * c - y * s) * k, cy + (x * s + y * c) * k]);
}
/** Le coup de cutter : un carton épais ne se coupe pas en courbe, mais en coups droits. On ne garde qu'un point de la
 *  courbe sur deux à quatre : des facettes de 7 à 15 degrés, inégales. Même graine, même découpe. */
function lame(points, graine) {
  const tirage = hasard(graine), sortie = [];
  for (let i = Math.floor(tirage() * 3); i < points.length; i += 2 + Math.floor(tirage() * 3)) sortie.push(points[i]);
  return sortie;
}
const chemin = (points) => "M" + points.map(([x, y]) => x.toFixed(1) + " " + y.toFixed(1)).join("L") + "Z";
/** Le rayon qui pose le point le plus bas de la courbe, entre x = 0 et x = W, à la hauteur yBas. */
function rayonPourLeBas(cx, cy, rot, yBas, W) {
  const unite = courbe(0, 0, 1, rot);
  let r = (yBas - cy) / Math.max(...unite.map((p) => p[1]));
  for (let tour = 0; tour < 4; tour++) {
    const dedans = unite.filter((p) => cx + p[0] * r >= 0 && cx + p[0] * r <= W);
    r = (yBas - cy) / Math.max(...(dedans.length ? dedans : unite).map((p) => p[1]));
  }
  return r;
}
/** Le bord haut d'une courbe entre x = 0 et x = W, son sommet posé à xSommet : une suite de points, y ramené à 0 au plus haut. */
function bordHaut(W, xSommet, r, rot, graine) {
  const cime = courbe(0, 0, 1, rot).reduce((a, p) => (p[1] < a[1] ? p : a));
  const points = courbe(xSommet - r * cime[0], 0, r, rot), tirage = hasard(graine), bord = [];
  const hauteur = (x) => {
    let y = Infinity;
    points.forEach((p, i) => {
      const q = points[(i + 1) % points.length];
      if ((p[0] - x) * (q[0] - x) <= 0 && p[0] !== q[0]) y = Math.min(y, p[1] + (q[1] - p[1]) * (x - p[0]) / (q[0] - p[0]));
    });
    return y;
  };
  // Quatre à sept coups droits d'un bord à l'autre, chacun dévié de 2 dp au plus : coupé à la main, pas déchiré.
  for (let x = 0; x < W - 40; x += 46 + tirage() * 64) bord.push([x, hauteur(x) + (x ? (tirage() - 0.5) * 4.4 : 0)]);
  bord.push([W, hauteur(W)]);
  const haut = Math.min(...bord.map((p) => p[1]));
  return bord.map(([x, y]) => [x, y - haut]);
}

// ---------- Couleurs ----------
const JOUEURS = { 1: "#E9878A", 2: "#BD3216", 3: "#A6841D", 4: "#97C425", 5: "#007559", 6: "#56C4CA", 7: "#3B6DF4", 8: "#BE85F9", 9: "#773B95", 10: "#EB31A5" };
const NOMS = { 1: "rouge clair", 2: "brique", 3: "ocre", 4: "vert pomme", 5: "émeraude", 6: "cyan", 7: "bleu", 8: "lilas", 9: "prune", 10: "magenta" };
const rvb = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16));
const hexa = (c) => "#" + c.map((v) => Math.round(Math.max(0, Math.min(255, v))).toString(16).padStart(2, "0")).join("");
const meler = (a, b, t) => hexa(rvb(a).map((v, i) => v + (rvb(b)[i] - v) * t));
const foncer = (h, f) => hexa(rvb(h).map((v) => v * f));
const clarte = (h) => { const [r, g, b] = rvb(h).map((v) => { v /= 255; return v <= 0.03928 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4; }); return 0.2126 * r + 0.7152 * g + 0.0722 * b; };

// ---------- Icônes : trait de 2 dp, angles nets ----------
const roue = (() => { let d = ""; for (let i = 0; i < 32; i++) { const a = (i - 0.5) * Math.PI / 16, r = i % 4 < 2 ? 10 : 7.4; d += (i ? "L" : "M") + (12 + r * Math.cos(a)).toFixed(2) + " " + (12 + r * Math.sin(a)).toFixed(2); } return d + "Z"; })();
const ICONES = {
  reglages: `<path d="${roue}"/><path d="M12 8.6l2.95 1.7v3.4L12 15.4l-2.95-1.7v-3.4z"/>`,
  recentrer: `<circle cx="12" cy="12" r="6.5"/><path d="M12 1.5v4M12 18.5v4M1.5 12h4M18.5 12h4"/><path d="M12 11v2" stroke-width="2.6"/>`,
  partie: `<path d="M3 21h18M6 21v-8M12 21V4M18 21v-5"/>`,
  copier: `<path d="M9 9h11v11H9zM15 5H4v11"/>`,
  partager: `<path d="M18 3.5l2.5 1.5v3L18 9.500l-2.5-1.5V5zM6 9l2.5 1.5v3L6 15l-2.5-1.5v-3zM18 14.5l2.5 1.5v3L18 20.500l-2.5-1.5v-3zM8.5 10.800l7-3.5M8.500 13.200l7 3.5"/>`,
  coche: `<path d="M4.500 12.500l5 5L19.500 7"/>`,
  dehors: `<path d="M9 5h10v10M19 5L5 19"/>`,
  quitter: `<path d="M10 4H4v16h6M14 8l4 4-4 4M18 12H9"/>`,
  hausse: `<path d="M12 21V4M5 11l7-7 7 7"/>`,
  lieu: `<path d="M12 22l-6.500-9V6L12 2l6.500 4v7z"/><path d="M12 8v3" stroke-width="2.6"/>`,
};
const ico = (nom) => `<svg class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="square" stroke-linejoin="miter" aria-hidden="true">${ICONES[nom]}</svg>`;
const ETAT = `<div class="etat"><span>11:42</span><svg width="42" height="12" viewBox="0 0 42 12" fill="currentColor" aria-hidden="true"><path d="M0 12h3V8H0zM5 12h3V5H5zM10 12h3V2h-3z"/><path d="M15 12h3V0h-3z" opacity=".35"/><path d="M24 1.500h14v9H24z" fill="none" stroke="currentColor" stroke-width="1.5"/><path d="M26 3.500h8v5h-8zM39.500 4h2v4h-2z"/></svg></div>`;
const GESTES = `<div class="gestes"><i></i></div>`;
const signe = () => `<span class="signe"><svg viewBox="0 0 62 62" role="img" aria-label="Arpendo"><use href="#signe"/></svg></span>`;
const GOOGLE = `<img alt="" src="{{data:client/Assets/Arpendo/Client/Interface/Images/logo-google.png}}">`;

/** Le jeton d'un joueur : un hexagone de carton peint, sa tranche en bas (plus foncée en clair, plus claire en sombre : la classe « tr »). */
function jeton(id, taille = 28, epaisseur = 3) {
  const c = JOUEURS[id], hex = (dy) => [[12, 1], [21, 6.2], [21, 16.6], [12, 21.8], [3, 16.6], [3, 6.2]].map(([x, y]) => x + " " + (y + dy)).join(" ");
  return `<svg class="jeton" width="${taille}" height="${taille * (23 + epaisseur) / 24}" viewBox="0 0 24 ${23 + epaisseur}" style="width:calc(${taille}px*min(var(--k),1.5));height:auto" aria-hidden="true"><polygon class="tr" points="${hex(epaisseur)}" fill="${foncer(c, 0.62)}" style="--clair:${meler(c, "#EDEAE0", 0.45)}"/><polygon points="${hex(0)}" fill="${c}"/></svg>`;
}

// ---------- L'aperçu de la couleur : sept tuiles en volume, comme sur la carte ----------
function maquette(id, sombre, nue = false) {
  // Nue (Connexion, Pseudo) : le carton des couches, pas encore peint. Sinon : la couleur du joueur.
  const NU = sombre ? { toit: "#CFDACB", mur: "#86A088", sol: "#41704B", rue: "#4F7F59", bande: "#376341", socle: "#5C8A62" }
    : { toit: "#F1EDE2", mur: "#B7BFAF", sol: "#6B836C", rue: "#7C937C", bande: "#5B755D", socle: "#052D11" };
  const c = nue ? NU.toit : JOUEURS[id], carton = sombre ? "#1A1E1A" : "#FDFBF6", R = 46, TOURNE = 11 * Math.PI / 180, APLAT = 0.6, LEVE = 0.8;
  const tuiles = [[0, 0], [1, 0], [0, 1], [-1, 1], [-1, 0], [0, -1], [1, -1]], dans = new Set(tuiles.map(String));
  const sol = nue ? NU.sol : meler(carton, c, sombre ? 0.6 : 0.62), rue = nue ? NU.rue : meler(carton, c, sombre ? 0.46 : 0.4), bande = nue ? NU.bande : sombre ? meler(c, "#EDEAE0", 0.3) : foncer(c, 0.66);
  const versEcran = ([x, y], h = 0) => { const X = x * Math.cos(TOURNE) - y * Math.sin(TOURNE), Y = x * Math.sin(TOURNE) + y * Math.cos(TOURNE); return [170 + X, 108 + Y * APLAT - h * LEVE]; };
  const centre = ([q, r]) => [R * Math.sqrt(3) * (q + r / 2), R * 1.5 * r];
  const coin = (t, i) => { const [x, y] = centre(t), a = Math.PI / 180 * (60 * i - 30); return [x + R * Math.cos(a), y + R * Math.sin(a)]; };
  const tuileDe = (x, y) => { let q = (Math.sqrt(3) / 3 * x - y / 3) / R, r = (2 / 3 * y) / R, s = -q - r, a = Math.round(q), b = Math.round(r), d = Math.round(s); const dq = Math.abs(a - q), dr = Math.abs(b - r), ds = Math.abs(d - s); if (dq > dr && dq > ds) a = -b - d; else if (dr > ds) b = -a - d; return [a, b]; };
  const pts = (liste, h) => liste.map((p) => versEcran(p, h).map((v) => v.toFixed(1)).join(",")).join(" ");
  const VOISINS = [[1, 0], [0, 1], [-1, 1], [-1, 0], [0, -1], [1, -1]];
  let bords = "", joints = "";
  tuiles.forEach((t) => VOISINS.forEach(([dq, dr], i) => {
    const a = versEcran(coin(t, i)), b = versEcran(coin(t, (i + 1) % 6)), trait = `M${a[0].toFixed(1)} ${a[1].toFixed(1)}L${b[0].toFixed(1)} ${b[1].toFixed(1)}`;
    if (!dans.has(String([t[0] + dq, t[1] + dr]))) bords += trait; else if (i < 3) joints += trait;
  }));
  const dalle = tuiles.map((t) => `<polygon points="${pts([0, 1, 2, 3, 4, 5].map((i) => coin(t, i)), 0)}"/>`).join("");
  // Les pâtés de maisons : une trame de rues tournée, des blocs de hauteurs inégales.
  const tirage = hasard(11), blocs = [], PAS_X = 31, PAS_Y = 25, angle = 0.5;
  for (let i = -6; i <= 6; i++) for (let j = -7; j <= 7; j++) {
    const large = PAS_X - 7 - tirage() * 5, haut = PAS_Y - 7 - tirage() * 4, h = 7 + tirage() * 13, ox = i * PAS_X + (j % 2) * 9, oy = j * PAS_Y;
    const base = [[0, 0], [large, 0], [large, haut], [0, haut]].map(([x, y]) => [(ox + x) * Math.cos(angle) - (oy + y) * Math.sin(angle), (ox + x) * Math.sin(angle) + (oy + y) * Math.cos(angle)]);
    if (base.every((p) => dans.has(String(tuileDe(p[0], p[1]))) ) && base.every((p) => dans.has(String(tuileDe(p[0] * 1.09, p[1] * 1.09)))) && tirage() > 0.12) blocs.push({ base, h, prof: Math.max(...base.map((p) => versEcran(p)[1])) });
  }
  blocs.sort((a, b) => a.prof - b.prof);
  const mur = nue ? NU.mur : sombre ? foncer(c, 0.62) : foncer(c, 0.7), socle = nue ? NU.socle : sombre ? meler(c, "#EDEAE0", 0.35) : foncer(c, 0.5), nom = `dalle-${nue ? "nue" : id}-${sombre ? "s" : "c"}`;
  const maisons = blocs.map(({ base, h }) => {
    const murs = [0, 1, 2, 3].map((i) => { const a = base[i], b = base[(i + 1) % 4]; return `<polygon points="${pts([a, b], 0)} ${pts([b, a], h)}" fill="${mur}"/>`; }).join("");
    return murs + `<polygon points="${pts(base, h)}" fill="${c}"/>`;
  }).join("");
  return `<svg class="apercu${nue ? " nue" : ""}" viewBox="0 0 340 208" ${nue ? `aria-hidden="true"` : `role="img" aria-label="Aperçu : sept tuiles en ${NOMS[id]}"`}>
    <defs><clipPath id="${nom}">${dalle}</clipPath></defs>
    <g transform="translate(0 5)" fill="${socle}">${dalle}</g>
    <g fill="${sol}">${dalle}</g>
    <path d="${joints}" stroke="${rue}" stroke-width="1.6" fill="none"/>
    <path d="${bords}" stroke="${bande}" stroke-width="11" stroke-linecap="round" fill="none" clip-path="url(#${nom})"/>
    ${maisons}</svg>`;
}

/** Une pastille : une pièce dans sa boîte. Choisie, elle se lève ; prise, il reste son logement. */
function pastille(id, etat, sombre) {
  const c = JOUEURS[id], hex = (cx, cy, r) => [0, 1, 2, 3, 4, 5].map((i) => { const a = Math.PI / 180 * (60 * i - 30); return (cx + r * Math.cos(a)).toFixed(1) + "," + (cy + r * Math.sin(a)).toFixed(1); }).join(" ");
  const encre = sombre ? "#EDEAE0" : "#1A1D18", coche = clarte(c) > 0.3 ? "#1A1D18" : "#FDFBF6";
  let dessin;
  if (etat === "prise") {
    // Le logement vide : un trou (sa tranche est en haut), un reste de la couleur au fond, et une barre en travers.
    const fond = sombre ? "#101310" : "#E9E4D6", bord = sombre ? "#000000" : "#A8A493", barre = sombre ? "#9CA096" : "#5C6157";
    dessin = `<polygon points="${hex(32, 33, 27)}" fill="${bord}"/><polygon points="${hex(32, 36.5, 24.500)}" fill="${fond}"/><polygon points="${hex(32, 36, 9)}" fill="${c}"/><path d="M47.500 13.500L16.500 56.500" fill="none" stroke="${barre}" stroke-width="3" stroke-linecap="square"/>`;
  } else if (etat === "choisie") {
    dessin = `<polygon points="${hex(32, 38, 26.500)}" fill="${foncer(c, 0.55)}" stroke="${encre}" stroke-width="2.5" stroke-linejoin="miter"/><polygon points="${hex(32, 29, 26.500)}" fill="${c}" stroke="${encre}" stroke-width="2.5" stroke-linejoin="miter"/><path d="M21.500 29.500l7.500 7.500L43 22.500" fill="none" stroke="${coche}" stroke-width="3.5" stroke-linecap="square"/>`;
  } else {
    dessin = `<polygon points="${hex(32, 37, 28)}" fill="${sombre ? meler(c, "#EDEAE0", 0.45) : foncer(c, 0.62)}"/><polygon points="${hex(32, 32, 28)}" fill="${c}"/>`;
  }
  return `<svg viewBox="0 0 64 68" role="img" aria-label="${NOMS[id]}${etat === "prise" ? ", prise" : etat === "choisie" ? ", choisie" : ""}">${dessin}</svg>`;
}

/** Le pion : la capsule claire, debout sur un socle à la couleur du joueur. */
function pion(id) {
  const c = JOUEURS[id] || "#F1EDE2", socle = (dy) => `22,${42 + dy} 38,${46.5 + dy} 38,${53.5 + dy} 22,${58 + dy} 6,${53.5 + dy} 6,${46.5 + dy}`;
  return `<svg class="pion" viewBox="0 0 44 66" role="img" aria-label="Toi">
    <polygon points="6,46.500 22,42 38,46.500 38,57.500 22,62 6,57.500" fill="none" stroke="#FDFBF6" stroke-width="7" stroke-linejoin="round"/>
    <polygon points="${socle(4)}" fill="${foncer(c, 0.55)}" stroke="#1A1D18" stroke-width="2.5" stroke-linejoin="round"/>
    <polygon points="${socle(0)}" fill="${c}" stroke="#1A1D18" stroke-width="2.5" stroke-linejoin="round"/>
    <rect x="12.500" y="3.500" width="19" height="46" rx="9.500" fill="#FDFBF6" stroke="#1A1D18" stroke-width="2.5"/>
    <path d="M27 12.500v27" stroke="#C7C3B5" stroke-width="2.5" stroke-linecap="round"/></svg>`;
}

// ---------- Les écrans ----------
const couche = (classe, forme, contenu, extra = "") => `<div class="couche ${classe}" data-forme="${forme}" ${extra}>${contenu}</div>`;

function connexion(mode) {
  return `<div class="fond"><svg class="terrain"></svg></div><div class="grain"></div>${ETAT}
  <div class="dessin">${signe()}<div class="nom">Arpendo</div><div class="accroche">prends du terrain</div><div class="quartier">${maquette(0, mode === "sombre", true)}</div></div>
  <div class="action"><button class="google">${GOOGLE}<span>Se connecter avec Google</span></button>
    <div class="liens"><a class="lien">Politique de confidentialité</a><a class="lien">CGU</a></div></div>${GESTES}`;
}

function pseudo(mode) {
  return `<div class="fond"><svg class="terrain"></svg></div><div class="grain"></div>${ETAT}
  <div class="dessin">${signe()}<div class="titres"><h1 class="t-ecran">Choisis ton pseudo</h1><p class="aide">Il sera visible par les autres joueurs.</p></div>
    <div class="quartier">${maquette(0, mode === "sombre", true)}${pion(0)}</div></div>
  <div class="saisie"><div class="champ"><span>Théo</span></div>
    <div class="verdict"><span class="ok">${ico("coche")}<span>Théo est disponible.</span></span><span class="compte">4 / 16</span></div>
    <button class="bouton plein">Continuer</button></div>${GESTES}`;
}

function accueil() {
  const crans = [0, 1, 2, 3, 4, 5, 6, 7].map((i) => `<i class="cran" style="left:${i / 7 * 100}%"></i>`).join("");
  return `<div class="fond"><svg class="terrain"></svg></div><div class="grain"></div>${ETAT}
  <div class="bande"><button class="reglages" aria-label="Paramètres">${ico("reglages")}</button>
    <div class="marque">${signe()}<div><div class="nom">Arpendo</div><div class="accroche">prends du terrain</div></div></div></div>
  <div class="groupe rejoindre"><h2 class="t-groupe">Rejoindre une partie</h2><div class="logements" role="textbox" aria-label="Code de la partie, 6 caractères"><i></i><i></i><i></i><i></i><i></i><i></i></div>
    <p class="aide">Saisis le code à 6 caractères.</p><button class="bouton eteint" disabled>Rejoindre</button></div>
  ${couche("groupe creer", "0.1,5,5,3", `<p class="ou">ou</p><h2 class="t-groupe">Créer une partie</h2>
    <div class="duree"><span>Durée de la partie</span><b>24 h</b></div>
    <div class="curseur-duree" role="slider" aria-valuetext="24 heures"><i class="rail"></i><i class="rempli" style="width:calc(${4 / 7 * 100}% + 8px)"></i>${crans}<i class="pouce" style="left:${4 / 7 * 100}%"></i></div>
    <div class="bornes"><span>30 min</span><span>1 mois</span></div>
    <p class="encart">La partie démarre tout de suite et se termine le 28&nbsp;décembre à 11&nbsp;h&nbsp;42. Tu peux voler une tuile au même joueur toutes les 5&nbsp;min.</p>
    <button class="bouton plein">Créer une partie</button>`)}${GESTES}`;
}

function couleur(mode) {
  const sombre = mode === "sombre", etats = { 7: "choisie", 2: "prise", 3: "prise" };
  const pastilles = Object.keys(JOUEURS).map((id) => pastille(id, etats[id], sombre)).join("");
  return `<div class="arriere"><div class="ecran app accueil ${mode}" data-ecran="accueil">${accueil()}</div></div><div class="voile"></div>
  <div class="espace"></div>
  ${couche("feuille", "0.14,3.4,-6,5", `<h1 class="t-ecran">Choisis ta couleur</h1>${maquette(7, sombre)}<div class="pastilles">${pastilles}</div>
    <button class="bouton plein">Entrer dans la partie</button>`)}${GESTES}`;
}

const hautDeCarte = () => `<div class="sur-haut"><div class="cote"><div class="etiquette gauche score">${jeton(7, 26)}<span class="valeurs"><span><b>124</b> hex</span><span class="sep">·</span><span><b>12&nbsp;400</b> pts</span></span></div>
    <div class="etiquette gauche variation">${ico("hausse")}<span>+100</span></div></div>
  <div class="etiquette droite temps" style="--de:24px"><b>2 j 04 h</b></div></div>`;
const ATTRIBUTION = `<div class="attribution"><i class="logo-mapbox" role="img" aria-label="mapbox"></i><span>© Mapbox</span><span>© OpenStreetMap</span><span class="lien">Improve this map</span></div>`;

function jeu() {
  return `<div class="carte"></div>${ETAT}${hautDeCarte()}
  <div class="espace">${pion(7)}</div>
  <div class="sur-bas"><button class="carre" aria-label="Recentrer">${ico("recentrer")}</button></div>
  ${couche("levre", "0.86,4.2,-4,7", `<div class="rang"><div class="nouvelle">${jeton(10, 18, 2.5)}<span>Chloé rejoint la partie.</span></div><button class="bouton plein">${ico("partie")}<span>Partie</span></button></div>${ATTRIBUTION}`)}${GESTES}`;
}

/** La feuille Partie : deux couches, et leurs deux onglets de carton côte à côte. L'onglet ouvert tient à la couche de devant. */
function feuillePartie(ouvert, contenu) {
  const onglet = (nom) => `<button class="onglet${nom === ouvert ? " ouvert" : ""}" role="tab" aria-selected="${nom === ouvert}">${nom}</button>`;
  return couche("dos", "0.42,7,3,11", `<i class="poignee" style="top:9px"></i>
    <div class="onglets" role="tablist">${onglet("Joueurs")}${onglet("Inviter")}<button class="reglages" aria-label="Paramètres">${ico("reglages")}</button></div>
    ${couche("feuille", "0.3,6.5,4,13", contenu, `style="--i:1"`)}`);
}

function partie() {
  const joueurs = [[5, "Alice", "312", "31&nbsp;200", "il y a 2&nbsp;h"], [3, "Bob", "268", "26&nbsp;800", "il y a 40&nbsp;min"], [7, "Théo (toi)", "124", "12&nbsp;400", "il y a 6&nbsp;min"],
    [10, "Chloé", "96", "9&nbsp;600", "il y a 3&nbsp;h"], [6, "Nour", "41", "4&nbsp;100", "hier"]];
  const lignes = joueurs.map(([id, nom, hex, pts, quand]) => `<div class="joueur${id === 7 ? " moi" : ""}">${jeton(id, 28)}<div class="qui"><b>${nom}</b><span>dernière capture ${quand}</span></div>
    <div class="points"><b>${hex}</b><span>${pts}</span></div></div>`).join("");
  return `<div class="carte"></div>${ETAT}${hautDeCarte()}<div class="espace">${pion(7)}</div>
  ${feuillePartie("Joueurs", `<div class="legende"><span>5 joueurs · fin dans 2&nbsp;j&nbsp;04&nbsp;h</span><span>hex · pts</span></div>${lignes}
    <p class="pied">Le classement se met à jour à chaque capture. Personne ne voit la position de personne.</p>`)}${GESTES}`;
}

function inviter() {
  return `<div class="carte"></div>${ETAT}${hautDeCarte()}<div class="espace">${pion(7)}</div>
  ${feuillePartie("Inviter", `<p class="texte">Donne ce code à tes amis pour qu’ils rejoignent la partie.</p>
    <div class="code" aria-label="K7MQ4P">${"K7MQ4P".split("").map((l) => `<span>${l}</span>`).join("")}</div>
    <p class="aide">Le code reste valide pendant toute la partie.</p>
    <button class="bouton plein">${ico("copier")}<span>Copier le code</span></button><button class="bouton contour">${ico("partager")}<span>Partager</span></button>`)}${GESTES}`;
}

function parametres() {
  return `<div class="carte"></div><div class="voile"></div>${ETAT}<div class="espace"></div>
  ${couche("feuille", "0.16,3.4,-8,17", `<i class="poignee" style="top:15px"></i><div class="tete-feuille"><h1 class="t-ecran">Paramètres</h1></div>
    <div class="identite">${jeton(7, 40, 4)}<div><b>Théo</b><span>compte Google · theo@gmail.com</span><span>Ton pseudo est définitif.</span></div></div>
    <h2 class="section">Permissions</h2><div class="ligne"><span>Tout est autorisé.</span>${ico("dehors")}</div>
    <h2 class="section">Informations</h2><p class="version">Version 1.0.0</p>
    <div class="liens"><a class="lien">Politique de confidentialité</a><a class="lien">Conditions d’utilisation</a><a class="lien">Supprimer mon compte depuis le web</a></div>
    ${couche("fin", "0.1,4,6,19", `<h2 class="section">Cette partie</h2><button class="quitter">${ico("quitter")}<span>Quitter la partie</span></button>`, `style="--i:1"`)}`)}${GESTES}`;
}

const enteteWeb = () => `<div class="grain"></div><div class="entete"><div class="fond"><svg class="terrain"></svg></div>
  <div class="logo">${signe()}<div><div class="nom">Arpendo</div><div class="accroche">prends du terrain</div></div></div></div>`;

function cgu() {
  return `${enteteWeb()}<main>${document.getElementById("t-cgu").innerHTML}</main>`;
}
function suppression() {
  return `${enteteWeb()}<main>${document.getElementById("t-suppression").innerHTML}</main>`;
}
/** L'état d'arrivée de la page de suppression (planche seulement) : le résultat prend la place du titre, dans une étiquette. */
function supprime() {
  return `${enteteWeb()}<main><div class="fiche resultat"><h1>Ton compte Arpendo a été supprimé.</h1><p>Ce qui reste un temps&nbsp;: voir la <a>Politique de confidentialité</a></p></div></main>`;
}

const ECRANS = {
  connexion: [360, 800, connexion], pseudo: [360, 800, pseudo], accueil: [360, 800, accueil], couleur: [360, 800, couleur], jeu: [360, 800, jeu],
  partie: [360, 800, partie], inviter: [360, 800, inviter], parametres: [360, 800, parametres],
  cgu: [390, 844, cgu], "cgu-bureau": [1440, 900, cgu], suppression: [390, 844, suppression], "suppression-bureau": [1440, 900, suppression],
};
const HORS_CONTRAT = { supprime: [390, 844, supprime] };
const LEGENDES = { connexion: "Connexion", pseudo: "Choix du pseudo", accueil: "Accueil", couleur: "Choix de la couleur", jeu: "Jeu", partie: "Partie · Joueurs", inviter: "Partie · Inviter",
  parametres: "Paramètres", cgu: "CGU, mobile", "cgu-bureau": "CGU, bureau", suppression: "Suppression, mobile", "suppression-bureau": "Suppression, bureau" };

function creer(nom, mode, police, W, H) {
  const [, , corps] = ECRANS[nom] || HORS_CONTRAT[nom], web = nom.startsWith("cgu") || nom.startsWith("suppr"), e = document.createElement("div");
  e.className = `ecran ${web ? "web" : "app"} ${nom === "inviter" ? "partie inviter" : nom.replace("-bureau", "")} ${mode}${police === 200 ? " police-200" : ""}${web && W >= 900 ? " bureau" : ""}`;
  e.dataset.ecran = nom.replace("-bureau", "");
  e.style.setProperty("--W", W + "px"); e.style.setProperty("--H", H + "px");
  e.innerHTML = corps(mode);
  return e;
}

// ---------- Le dessin : terrains et découpes, d'après la place réelle de chaque écran ----------
function terrain(svg, W, H, couches) {
  svg.setAttribute("viewBox", `0 0 ${W} ${H}`); svg.setAttribute("preserveAspectRatio", "none"); svg.couches = couches;
  svg.innerHTML = couches.map((c, i) => {
    const d = chemin(lame(courbe(c.x, c.y, c.r, c.rot), 31 + i * 7));
    return `<g style="--i:${i};--dx:${c.dx || 0}px;--dy:${c.dy || 0}px"><path d="${d}" transform="translate(0 2)" style="fill:var(--tr-${c.ton})"/><path d="${d}" style="fill:var(--${c.ton})"/></g>`;
  }).join("");
}
const hautDans = (el, racine) => { let y = 0; for (let n = el; n && n !== racine; n = n.offsetParent) y += n.offsetTop; return y; };
const gaucheDans = (el, racine) => { let x = 0; for (let n = el; n && n !== racine; n = n.offsetParent) x += n.offsetLeft; return x; };
const centreDuSigne = (e) => { const s = e.querySelector(":scope > * > .signe, :scope > * > * > .signe, :scope > * > * > * > .signe"); return [gaucheDans(s, e) + s.offsetWidth * DANS_LE_SIGNE[0], hautDans(s, e) + s.offsetHeight * DANS_LE_SIGNE[1], s.offsetWidth]; };

/** Une colline centrée sur le signe : trois couches, la plus basse posée à yBas. Le même dessin en clair et en sombre. */
function colline(e, zone, rot, pas, dx, dy) {
  const W = e.offsetWidth, [cx, cy] = centreDuSigne(e);
  // La couche qui porte le texte doit le contenir en entier, et couvrir la barre d'état : c'est elle qui fixe le rayon minimal.
  const unite = courbe(0, 0, 1, rot), portee = (x, y) => {
    const a = Math.atan2(y - cy, x - cx), proche = unite.reduce((m, p) => { const d = Math.abs(Math.atan2(Math.sin(Math.atan2(p[1], p[0]) - a), Math.cos(Math.atan2(p[1], p[0]) - a))); return d < m[0] ? [d, Math.hypot(p[0], p[1])] : m; }, [9, 1]);
    return Math.hypot(x - cx, y - cy) / proche[1];
  };
  let loin = Math.max(portee(0, 0), portee(W, 0), portee(0, 26), portee(W, 26));
  zone.querySelectorAll(".nom, .accroche, .titres > *, .quartier").forEach((t) => {
    // La maquette ne remplit pas les coins de sa boîte : on les rentre de 14 %.
    const rentre = t.classList.contains("quartier") ? t.offsetWidth * 0.14 : 0;
    const x0 = gaucheDans(t, e) + rentre, y0 = hautDans(t, e), x1 = x0 + t.offsetWidth - 2 * rentre, y1 = y0 + t.offsetHeight;
    loin = Math.max(loin, portee(x0, y0), portee(x1, y0), portee(x0, y1), portee(x1, y1));
  });
  let yBas = hautDans(zone, e) + zone.offsetHeight - 10, r = rayonPourLeBas(cx, cy, rot, yBas, W);
  // Si la place manque, les couches se resserrent (jamais sous 24 dp de large) avant que la colline ne pousse le bas de l'écran.
  const parts = 2.3;
  pas = Math.max(22, Math.min(pas, (r - loin - 16) / parts));
  const marge = parts * pas + 16;
  if (r < loin + marge) {
    r = loin + marge; yBas = cy + r * Math.max(...unite.map((p) => p[1]));
    zone.style.minHeight = Math.ceil(yBas + 10 - hautDans(zone, e)) + "px";
  }
  const couches = [{ ton: "ton2", r, rot }, { ton: "ton3", r: r - pas * 1.1, rot: rot + 9, g: 0.5 }, { ton: "vert", r: r - pas * 2.3, rot: rot - 6, g: 1 }];
  const glisse = pas * 0.42 * (dx < 0 ? -1 : 1);
  terrain(e.querySelector(":scope > .fond .terrain"), W, e.offsetHeight, couches.map((c) => ({ ...c, x: cx + (1 - (c.g || 0)) * glisse, y: cy - (c.g || 0) * pas * 0.3, dx, dy })));
}
/** Une bande de couches : le bas d'une très grande courbe, posé à yBas. */
function bande(svg, W, H, yBas, xBasPart, rPart, rot, pas) {
  const r = rPart * W, creux = courbe(0, 0, 1, rot).reduce((a, p) => (p[1] > a[1] ? p : a)), cx = xBasPart * W - r * creux[0], cy = yBas - r * creux[1];
  terrain(svg, W, H, [["ton2", r], ["ton3", r - pas], ["vert", r - pas * 2]].map(([ton, rayon]) => ({ ton, r: rayon, rot, x: cx, y: cy, dy: -70 })));
}

/** La bande debout : le flanc droit d'une très grande courbe, posé à xDroit. */
function bandeDeCote(svg, W, H, xDroit, yFlancPart, rPart, rot, pas) {
  const r = rPart * H, flanc = courbe(0, 0, 1, rot).reduce((a, p) => (p[0] > a[0] ? p : a)), cx = xDroit - r * flanc[0], cy = yFlancPart * H - r * flanc[1];
  terrain(svg, W, H, [["ton2", r], ["ton3", r - pas], ["vert", r - pas * 2]].map(([ton, rayon]) => ({ ton, r: rayon, rot, x: cx, y: cy, dx: -70 })));
}

function decouper(e) {
  e.querySelectorAll(".couche").forEach((el) => {
    if (el.closest(".ecran") !== e) return;
    const [cx, r, rot, graine] = el.dataset.forme.split(",").map(Number), W = el.offsetWidth, H = el.offsetHeight;
    const bord = bordHaut(W, cx * W, r * W, rot, graine), forme = (dy) => `polygon(${bord.map(([x, y]) => `${x.toFixed(1)}px ${(y + dy).toFixed(1)}px`).join(",")},${W}px ${H + 4}px,0 ${H + 4}px)`;
    let tranche = el.querySelector(":scope > .tranche"), face = el.querySelector(":scope > .face");
    if (!tranche) { tranche = document.createElement("i"); tranche.className = "tranche"; face = document.createElement("i"); face.className = "face"; el.prepend(tranche, face); }
    tranche.style.clipPath = forme(0); face.style.clipPath = forme(2);
  });
}

function dessiner(e) {
  const nom = e.dataset.ecran, W = e.offsetWidth, H = e.offsetHeight, u = parseFloat(getComputedStyle(e).getPropertyValue("--H")) / 800;
  e.querySelectorAll(".arriere > .ecran").forEach(dessiner);
  if (nom === "connexion") colline(e, e.querySelector(".dessin"), 0, 44 * u, 60, 90);
  if (nom === "pseudo") colline(e, e.querySelector(".dessin"), 58, 42 * u, -60, 90);
  if (nom === "accueil") { const b = e.querySelector(".bande"); bande(e.querySelector(":scope > .fond .terrain"), W, H, hautDans(b, e) + b.offsetHeight - 8, 0.3, 1.75, 4, 26 * Math.min(u, 1.2)); }
  if (e.classList.contains("web")) {
    const t = e.querySelector(".entete"), svg = t.querySelector(".terrain"), w = t.offsetWidth, h = t.offsetHeight;
    if (e.classList.contains("bureau")) {
      // La même bande que sur mobile, debout : le haut et le bas de la page la coupent, on n'en voit jamais un tour.
      // Elle garde la largeur qu'il faut au logo, et ne passe pas la colonne.
      const logo = t.querySelector(".logo"), pas = Math.max(26, Math.min(56, (w - 12 - gaucheDans(logo, t) - logo.offsetWidth - 28) / 2));
      bandeDeCote(svg, w, h, w - 12, 0.36, 1.3, -8, pas);
    } else bande(svg, w, h, h - 8, 0.26, 1.6, 4, 24);
  }
  decouper(e);
}

// ---------- La page : une planche, ou un écran seul ----------
function unSeul(nom, mode, police) {
  const racine = document.getElementById("racine");
  document.body.style.background = mode === "sombre" ? "#101310" : "#F1EDE2";
  const poser = () => { racine.replaceChildren(creer(nom, mode, police, window.innerWidth, window.innerHeight)); dessiner(racine.firstChild); };
  poser(); document.fonts.ready.then(poser); window.onresize = poser;
}

function planche() {
  const racine = document.getElementById("racine"), page = document.createElement("div");
  page.className = "planche";
  page.innerHTML = `<header><h1>d — « Maquette »</h1><p>Arpendo est ton quartier en modèle réduit, posé sur une table, que tu peins en marchant. Chaque écran est fait de couches de carton empilées, découpées dans la courbe du signe ; la tranche de carton, ce trait de 2 dp d’un seul côté, dit l’épaisseur sans ombre.</p></header>`;
  const rangs = [["L’app, clair", ["connexion", "pseudo", "accueil", "couleur", "jeu", "partie", "inviter", "parametres"], "clair", 0.5, null],
    ["L’app, sombre", ["connexion", "pseudo", "accueil", "couleur", "jeu", "partie", "inviter", "parametres"], "sombre", 0.5, null],
    ["Le téléphone réel, 461 × 1024", ["connexion", "accueil", "couleur", "jeu", "partie", "inviter"], "clair", 0.4, [461, 1024]],
    ["Le site, mobile", ["cgu", "suppression"], null, 0.5, null], ["Le site, bureau", ["cgu-bureau", "suppression-bureau"], null, 0.4, null]];
  const ecrans = [];
  rangs.forEach(([titre, noms, mode, echelle, taille]) => {
    const rang = document.createElement("div"); rang.className = "rang";
    noms.forEach((nom) => (mode ? [mode] : ["clair", "sombre"]).forEach((m) => {
      const [w, h] = taille || ECRANS[nom], figure = document.createElement("figure"), vignette = document.createElement("div"), e = creer(nom, m, 0, w, h);
      vignette.className = "vignette"; vignette.style.width = w * echelle + "px"; vignette.style.height = h * echelle + "px";
      e.style.transform = `scale(${echelle})`; e.style.height = h + "px"; e.classList.add("anime");
      vignette.append(e); figure.append(vignette);
      figure.insertAdjacentHTML("beforeend", `<figcaption>${LEGENDES[nom]}${mode ? "" : ", " + m}</figcaption>`);
      rang.append(figure); ecrans.push(e);
    }));
    page.insertAdjacentHTML("beforeend", `<h2>${titre}</h2>`); page.append(rang);
  });
  // Le mouvement et l'état d'arrivée : deux vignettes de plus, hors des douze écrans du contrat.
  page.insertAdjacentHTML("beforeend", `<h2>Le mouvement, et un état d’arrivée</h2><div class="rang" id="plus"></div>`);
  const plus = page.querySelector("#plus"), figure = (noeud, w, h, legende) => { const f = document.createElement("figure"); noeud.style.width = w + "px"; noeud.style.height = h + "px"; f.append(noeud); f.insertAdjacentHTML("beforeend", `<figcaption style="max-width:${Math.max(w, 180)}px">${legende}</figcaption>`); plus.append(f); };
  const passage = document.createElement("div"); passage.className = "vignette";
  figure(passage, 180, 400, "De la Connexion à l’Accueil : le signe ne saute plus, les trois couches glissent l’une après l’autre (90 ms d’écart, 620 ms chacune).");
  const arrivee = document.createElement("div"), fin = creer("supprime", "clair", 0, 390, 844); arrivee.className = "vignette";
  fin.style.transform = "scale(0.5)"; fin.style.height = "844px"; arrivee.append(fin); ecrans.push(fin);
  figure(arrivee, 195, 422, "Suppression réussie : le résultat prend la place du titre, dans une étiquette de papier.");
  racine.replaceChildren(page);
  document.body.style.background = "#77776F";
  const tout = () => { ecrans.forEach(dessiner); mouvement(passage); };
  tout(); document.fonts.ready.then(tout);
}

/** Le passage de la Connexion à l'Accueil : un seul terrain et un seul signe, que le script déplace ; les textes se relaient. */
let boucle = 0;
function mouvement(hote) {
  const W = 360, H = 800, a = creer("connexion", "clair", 0, W, H), b = creer("accueil", "clair", 0, W, H), scene = document.createElement("div");
  scene.className = "ecran app clair"; scene.style.cssText = `--W:${W}px;--H:${H}px;position:absolute;left:0;top:0;height:${H}px;transform:scale(.5);transform-origin:0 0`;
  scene.innerHTML = `<div class="fond"><svg class="terrain"></svg></div><div class="grain"></div><span class="signe" style="position:absolute;left:0;top:0"><svg viewBox="0 0 62 62"><use href="#signe"/></svg></span>`;
  [a, b].forEach((e) => { e.style.cssText += `;position:absolute;left:0;top:0;height:${H}px;background:transparent`; scene.append(e); });
  hote.replaceChildren(scene); dessiner(a); dessiner(b);
  const etats = [a, b].map((e) => { const s = e.querySelector(".signe"), svg = e.querySelector(":scope > .fond .terrain"); s.style.visibility = "hidden"; svg.style.visibility = "hidden"; e.querySelector(".grain").style.display = "none";
    return { couches: svg.couches, x: gaucheDans(s, e), y: hautDans(s, e), t: s.offsetWidth }; });
  const svg = scene.querySelector(".terrain"), signeCommun = scene.querySelector(":scope > .signe"), doux = (t) => t * t * (3 - 2 * t), entre = (u, v, t) => u + (v - u) * t;
  const poser = (t) => {
    const part = (i) => doux(Math.max(0, Math.min(1, (t * 800 - i * 90) / 620)));
    terrain(svg, W, H, etats[0].couches.map((c, i) => { const d = etats[1].couches[i], p = part(2 - i); return { ton: c.ton, x: entre(c.x, d.x, p), y: entre(c.y, d.y, p), r: entre(c.r, d.r, p), rot: entre(c.rot, d.rot, p) }; }));
    const p = part(0);
    signeCommun.style.cssText = `position:absolute;left:${entre(etats[0].x, etats[1].x, p)}px;top:${entre(etats[0].y, etats[1].y, p)}px;width:${entre(etats[0].t, etats[1].t, p)}px;height:${entre(etats[0].t, etats[1].t, p)}px`;
    [...a.children].forEach((n) => { n.style.opacity = Math.max(0, 1 - t * 3); }); [...b.children].forEach((n) => { n.style.opacity = Math.max(0, t * 2.5 - 1.5); });
  };
  cancelAnimationFrame(boucle);
  // #mouvement=0.5 fige le passage à mi-course (pour le regarder ou le capturer) ; sans mouvement demandé au système, pareil.
  const fige = new URLSearchParams(location.hash.slice(1)).get("mouvement");
  if (fige !== null || window.matchMedia("(prefers-reduced-motion: reduce)").matches) { poser(fige === null ? 0.5 : Number(fige)); return; }
  const debut = performance.now(), tour = (maintenant) => {
    const s = ((maintenant - debut) / 1000) % 6.4;   // 1,6 s Connexion · 0,8 s aller · 2,4 s Accueil · 0,8 s retour · 0,8 s Connexion
    poser(s < 1.6 ? 0 : s < 2.4 ? (s - 1.6) / 0.8 : s < 4.8 ? 1 : s < 5.6 ? 1 - (s - 4.8) / 0.8 : 0);
    boucle = requestAnimationFrame(tour);
  };
  boucle = requestAnimationFrame(tour);
}

function lire() {
  const p = new URLSearchParams(location.hash.slice(1)), nom = p.get("ecran");
  if (nom && ECRANS[nom]) unSeul(nom, p.get("mode") === "sombre" ? "sombre" : "clair", Number(p.get("police")) === 200 ? 200 : 0); else planche();
}
window.addEventListener("hashchange", lire);
lire();
