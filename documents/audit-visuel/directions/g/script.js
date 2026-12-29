const OEUF = "%OEUF%", HEX = "M54 36L67 43.5V58.5L54 66L41 58.5V43.5Z";
const ic = c => `<i class="ic" aria-hidden="true">&#x${c};</i>`;
const IC = { gear: "e270", copier: "e1ca", partager: "e408", ok: "e184", heure: "e19a", coller: "e198", sortir: "e42a", bouclier: "e40c", ailleurs: "e092", arrivee: "ea38", suite: "e13a", volant: "e9ac", oeil: "e220", maison: "e2c4", podium: "ed62", viseur: "e1d8", cadenas: "e2fa", fleche: "e06c" };
const pres = (t, suite = "") => `<svg class="pres" viewBox="24.3 22.3 62 62" aria-hidden="true"><path class="oeuf" d="${OEUF}"/>${suite}<use href="#${t}"/><path class="plein" d="${HEX}"/></svg>`;
const presVue = pres("t-pres", `<circle class="disque" cx="54" cy="51" r="20.500"/>`).replace('<path class="oeuf"', `<path class="dehors" fill-rule="evenodd" d="M-40 -40H150V150H-40Z${OEUF}"/><path class="oeuf"`);
const signe = `<svg viewBox="24.3 22.3 62 62" aria-hidden="true"><g fill="none" stroke="currentColor" stroke-width="3" stroke-linejoin="round"><path d="${OEUF}" opacity=".5"/><circle cx="54" cy="51" r="19" opacity=".74"/></g><path d="${HEX}" fill="currentColor"/></svg>`;
const relief = `<div class="relief" aria-hidden="true"><i></i><i></i>${signe}</div>`;
const etat = `<div class="etat"><span>11:42</span><svg viewBox="0 0 17 11"><path d="M0 8h3v3H0zM4.5 5.5h3V11h-3zM9 3h3v8H9zM13.5 0h3v11h-3z"/></svg><svg viewBox="0 0 22 11"><path d="M0 0h20v11H0zM1.4 1.4v8.200h17.200V1.400zM2.500 2.500h12v6h-12zM20.700 3.500h1.300v4h-1.300z" fill-rule="evenodd"/></svg></div>`;
const gestes = `<div class="gestes"></div>`;
const h = (l, c, plus = "") => `<path d="M${l / 2} 0L${l} ${l * .28868}V${l * .86603}L${l / 2} ${l * 1.1547}L0 ${l * .86603}V${l * .28868}Z" fill="${c}" ${plus}/>`;
const COULEURS = ["#E9878A", "#BD3216", "#A6841D", "#97C425", "#007559", "#56C4CA", "#3B6DF4", "#BE85F9", "#773B95", "#EB31A5"];
const NOMS = ["rouge clair", "brique", "ocre", "vert pomme", "émeraude", "cyan", "bleu", "lilas", "prune", "magenta"];
const foncer = c => "#" + [1, 3, 5].map(i => Math.round(parseInt(c.slice(i, i + 2), 16) * .68).toString(16).padStart(2, "0")).join("");
/* Trois pions, sans socle ; le mainteneur a choisi « plein ». */
const PIONS = {
  tuile: `<path class="coeur" d="M30 22L41 28.4V41L30 47.400L19 41V28.400Z"/>`,
  bandes: `<g clip-path="url(#capsule)"><path class="coeur" d="M0 36h60v13H0zM0 60h60v13H0z"/><path class="flanc" d="M42 0h18v102H42z"/></g>`,
  plein: `<g clip-path="url(#capsule)"><path class="coeur" d="M0 0h60v102H0z"/><path class="flanc" style="opacity:.3" d="M43 0h17v102H43z"/><path d="M20 26v34" stroke="#FDFBF6" stroke-width="5" stroke-linecap="round" fill="none"/></g>`,
};
const pion = (type = PION) => `<svg class="pion" viewBox="0 0 60 104" aria-hidden="true"><ellipse class="ombre" cx="30" cy="100" rx="19" ry="4.500"/><rect class="halo" x="6" y="4" width="48" height="88" rx="24"/><rect class="corps" x="6" y="4" width="48" height="88" rx="24"/>${PIONS[type]}<rect class="corps" x="6" y="4" width="48" height="88" rx="24" style="fill:none"/></svg>`;
let PION = "plein";

const tete = (gauche, droite = "") => `<header class="tete">${gauche}${droite}</header>`;
const marque = `<div class="marque"><b>Arpendo</b><span>prends du terrain</span></div>`;
const reglages = `<button class="rond" aria-label="Paramètres">${ic(IC.gear)}</button>`;
const coin = (style, c) => `<i class="coin" style="${style};--c:${c}"></i>`;

function jeton(i, laChoisie = 6, prises = [1, 2], coche = "#fff") {
  const c = COULEURS[i], prise = prises.includes(i), choisie = i === laChoisie;
  return `<svg class="jeton" viewBox="0 0 56 64.660" role="img" aria-label="${NOMS[i]}${prise ? ", prise" : choisie ? ", choisie" : ""}">`
    + (choisie ? `<path d="M28 -7.500L62.500 12.400V56.300L28 76.200L-6.500 56.300V12.400Z" fill="none" stroke="var(--encre)" stroke-width="3"/>` : "")
    + (prise ? `<defs><pattern id="r${i}" width="8" height="8" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><path d="M0 0h4v8H0z" fill="${c}"/></pattern></defs>${h(56, `url(#r${i})`, `stroke="${c}" stroke-width="1.500"`)}`
      : `<g transform="translate(0 4)">${h(56, foncer(c))}</g>${h(56, c)}`)
    + (choisie ? `<path d="M17 33l8 8 15-16" fill="none" stroke="${coche}" stroke-width="5"/>` : "") + `</svg>`;
}
const haut = `<div class="cadres"><div class="cadre ligne"></div><div class="cadre score nb" role="text" aria-label="124 hexagones, 12 400 points"><svg viewBox="0 0 27 31.200">${h(27, "var(--moi)", 'stroke="#FDFBF6" stroke-width="2"')}</svg><p><b>124</b><span>12 400 pts</span></p>${coin("right:calc(var(--r)*-1);top:28px", "100% 100%")}${coin("left:0;bottom:calc(var(--r)*-1)", "100% 100%")}</div>`
  + `<div class="cadre temps nb" aria-label="Temps restant : 2 jours et 4 heures">${ic(IC.heure)}2 j 04 h${coin("left:calc(var(--r)*-1);top:28px", "0 100%")}${coin("right:0;bottom:calc(var(--r)*-1)", "0 100%")}</div></div>`;
const carte = (decalage = 0) => `<div class="carte" style="top:${decalage}px;bottom:${-decalage}px"></div>`;
const mapbox = `<div class="mapbox"><i role="img" aria-label="Mapbox"></i><span>© Mapbox</span><span>© OpenStreetMap</span><span>Improve this map</span></div>`;
/* La feuille (UX §2.5) : sa bande, son contenu, qui défile au-delà de 55 % de l'écran, et la mention Mapbox tant que la carte se voit
   derrière elle (UX §7.0) : tout en bas, à sa place de l'écran Jeu, au-dessus du voile. */
const mention = `<footer class="pied">${mapbox}</footer>`;
const feuille = (bande, contenu, classe = "", bas = mention) => `<section class="feuille ${classe}">${bande}<div class="contenu">${contenu}</div>${bas}</section>`;
const coinsDeFeuille = coin("left:0", "100% 0") + coin("right:0", "0 0");
const titreDeFeuille = titre => `<div class="haut titre">${coinsDeFeuille}${titre}</div>`;
const carteRemontee = `${carte(-150)}${haut}${etat}`, pionRemonte = () => `<div class="pion-haut" style="--d:150px">${pion()}</div>`;
const piece = (cl, l, corps, nom) => `<button class="piece ${cl}" style="border:0;background:none;padding:0" aria-label="${nom}"><svg viewBox="0 0 ${l} ${l * 1.1547}">${h(l, "")}</svg><div>${corps}</div></button>`;
const TERRAIN = (() => { const l = 60, a = l * .57735; let d = ""; for (let y = 0; y < 4; y++) for (let x = -1; x < 9; x++) { const cx = x * l + (y % 2) * l / 2, cy = y * a * 1.5; d += `M${cx} ${cy - a}l${l / 2} ${a / 2}v${a}l${-l / 2} ${a / 2}`; }
  return `<svg class="terrain" viewBox="0 0 420 156" preserveAspectRatio="xMidYMid slice" aria-hidden="true"><path d="${d}" fill="none" stroke="var(--filet)" stroke-width="1.500"/></svg>`; })();
const nouvelle = (c, texte) => `<div class="nouvelle"><svg viewBox="0 0 17 19.600">${h(17, c, 'stroke="#FDFBF6" stroke-width="1.500"')}</svg><span>${texte}</span></div>`;
const onglets = ici => `<div class="haut">${coinsDeFeuille}${["Joueurs", "Inviter", "Activité"].map((nom, i) => `<span class="onglet ${i === ici ? "ici" : ""}">${nom}</span>`).join("")}${reglages}</div>`;
const joueur = (nom, c, n, pts, quand, moi) => `<div class="joueur ${moi ? "moi" : ""}" style="--c:${c}"><svg viewBox="0 0 71.590 82.670">${h(71.59, "var(--papier)")}<g transform="translate(1.800 2.080) scale(.95)">${h(71.59, c)}</g>${moi ? `<g transform="translate(20.800 17.300) scale(.5)"><g class="pion">${pion().replace(/<\/?svg[^>]*>/g, "")}</g></g>` : ""}</svg><p><b>${nom}</b><small>${quand}</small></p><p class="nb"><b>${n}</b><small>${pts} pts</small></p></div>`;
/* L'activité : les hexagones se suivent comme des pas, le plus récent en haut. */
const pas = (c, texte, quand) => `<li style="--c:${c}"><svg viewBox="0 0 34 39.300" aria-hidden="true">${h(34, c)}</svg><p><b>${texte}</b><small>${quand}</small></p></li>`;
const rang = (i, texte, fin = "") => `<li>${i ? ic(i) : ""}${texte}${fin}</li>`;

const lien = texte => rang("", texte, `<i class="ic suite">&#x${IC.ailleurs};</i>`);
const permissions = rang(IC.bouclier, "Permissions", `<span class="ok">${ic(IC.ok)}Tout est autorisé</span>`);
const version = `<p class="version">Version 1.0</p>`;

const CLAVIER = `<div class="clavier" aria-hidden="true">${["azertyuiop", "qsdfghjklm", "⇧wxcvbn'⌫", "?␣."].map(l => `<div>${[...l].map(t => `<span${t === "␣" ? ' class="espace"' : ""}>${t === "␣" ? "" : t}</span>`).join("")}</div>`).join("")}</div>`;
const champ = seul => `<div${seul ? ' class="plein"' : ""}><span class="lettres" aria-label="Code de la partie">${"<u></u>".repeat(6)}<i class="ic coller" aria-hidden="true">&#x${IC.coller};</i></span></div>`;
const champDuCode = `<h2>Rejoindre une partie</h2><div class="code">${champ()}<button aria-label="Rejoindre">${ic(IC.fleche)}</button></div>`;
const curseur = `<div class="crans">${[0, 1, 2, 3, 4, 5, 6, 7].map(i => `<i class="${i < 4 ? "pris" : ""}" style="left:calc(${i / 7} * (100% - 12px) + 6px)"></i>`).join("")}<svg viewBox="0 0 34 39.300">${h(34, "var(--action)", 'stroke="var(--papier)" stroke-width="3"')}</svg></div>`;

const AMANDE = "M8 120C66 48 128 24 186 24C250 24 312 60 352 110C304 172 246 202 184 202C116 202 54 172 8 120Z";
const ECRANS = {
  connexion: () => `${relief}${etat}<div class="nom">Arpendo</div><div class="sous"><div class="dit"><p>prends du terrain</p></div><button class="google"><i></i><span>Se connecter avec Google</span></button><small>En te connectant, tu acceptes les conditions d’utilisation.</small><div class="liens"><a href="#">Confidentialité</a><a href="#">CGU</a></div></div>${gestes}`,
  pseudo: (clavier = "") => `${pres("t-pres")}${etat}${tete("<h1>Choisis ton pseudo</h1>")}<div class="zone ecrire"><div class="grand-nom" style="--n:${Math.max(4, "Théo".length)}" aria-label="Pseudo : Théo, disponible"><b>Théo</b>${clavier ? "<i></i>" : ""}${ic(IC.ok)}</div><p>${ic(IC.cadenas)}Définitif</p></div><div class="zone bas"><button class="action">Continuer</button></div>${clavier || gestes}`,
  "pseudo-clavier": () => ECRANS.pseudo(CLAVIER),
  accueil: () => `${pres("t-pres")}${etat}${tete(marque, reglages)}<div class="zone creer ensemble">${champDuCode}<div class="titre2"><h2 class="second">Créer ta partie</h2><b>24 h</b></div>${curseur}<div class="creer-fin"><span>fin demain, 11 h 42</span><button aria-label="Créer la partie">${ic(IC.fleche)}</button></div></div>${gestes}`,
  "accueil-b": () => `${pres("t-pres")}${etat}${tete(marque, reglages)}<div class="zone rejoindre deux"><button class="autre">Rejoindre</button><button>Créer</button></div>
    <div class="zone creer"><div class="duree"><span>Durée</span><b>24 h</b></div>${curseur}<p class="fin">${ic(IC.arrivee)}<span>Fin demain à <b>11 h 42</b></span></p><button class="action">Créer la partie</button></div>${gestes}`,
  "accueil-b2": () => `${pres("t-pres")}${etat}${tete(marque, reglages)}<div class="zone rejoindre deux"><button>Rejoindre</button><button class="autre">Créer</button></div>
    <div class="zone creer"><div class="seul-champ">${champ(true)}</div><button class="action">Rejoindre la partie</button></div>${gestes}`,
  couleur: () => `<div class="vue"><i></i></div>${presVue}${etat}${tete("<h1>Choisis ta couleur</h1>")}<div class="zone palette"><div class="rang">${[0, 1, 2, 3, 4].map(i => jeton(i)).join("")}</div><div class="rang">${[5, 6, 7, 8, 9].map(i => jeton(i)).join("")}</div></div><div class="zone bas"><button class="action">Suivant</button></div>${gestes}`,
  prudence: () => `<div class="ciel">${relief}<svg class="regard" viewBox="0 0 360 230" aria-hidden="true"><defs><clipPath id="amande"><path d="${AMANDE}"/></clipPath></defs>
      <g fill="none" stroke="#C9D3C6" stroke-width="3" stroke-linecap="round" opacity=".62"><path d="M40 76C92 22 146 4 196 4C256 4 306 30 340 70"/><path d="M58 186C102 214 142 224 184 224C234 224 280 206 316 174"/></g>
      <path d="${AMANDE}" fill="#FDFBF6"/><g clip-path="url(#amande)"><g transform="translate(182 112) scale(4.100) translate(-54 -51)"><path d="${OEUF}" fill="none" stroke="#123D1E" stroke-width="3" opacity=".2"/><use href="#t-oeil" fill="#123D1E"/><path d="${HEX}" fill="#123D1E"/></g></g></svg></div>${etat}
    <div class="message"><h1>Garde les yeux sur la rue</h1><ul><li>${ic(IC.volant)}Jamais au volant</li><li>${ic(IC.maison)}Jamais chez les gens</li></ul></div><div class="zone bas"><a href="#">Conditions d’utilisation</a><button class="action">Compris</button></div>${gestes}`,
  "prudence-b": () => `${relief}${etat}<div class="bas"><h1 class="nom">Lève<br>la tête</h1><ul class="deux-regles"><li>${ic(IC.volant)}Jamais au volant</li><li>${ic(IC.maison)}Jamais dans un lieu privé</li></ul><button class="action">Jouer</button><div class="liens"><a href="#">Conditions d’utilisation</a></div></div>${gestes}`,
  "prudence-c": () => `${pres("t-pres")}${etat}<div class="zone leve"><h1>Lève la tête</h1></div><div class="zone bas"><ul class="deux-regles"><li>${ic(IC.volant)}Jamais au volant</li><li>${ic(IC.maison)}Jamais chez les gens</li></ul><button class="action">Compris</button><div class="liens"><a href="#">Conditions d’utilisation</a></div></div>${gestes}`,
  jeu: (journal = "") => `${carte()}${haut}${etat}<span class="gain nb">+100</span>${pion()}
    <div class="journal" role="log">${journal === "repos" ? `<button class="historique" aria-label="Voir les nouvelles">${ic("e1a0")}</button>` : journal + nouvelle("#EB31A5", "Chloé rejoint la partie")}</div><div class="cadres"><footer class="cadre pied">${coin("left:0;top:calc(var(--r)*-1)", "100% 0")}${coin("right:0;top:calc(var(--r)*-1)", "0 0")}${mapbox}</footer></div>
    ${piece("partie", 86, `${ic(IC.podium)}Partie`, "Partie")}${piece("moi", 54, ic(IC.viseur), "Recentrer")}${gestes}`,
  "jeu-repos": () => ECRANS.jeu("repos").replace(/<span class="gain nb">.*?<\/span>/, ""),
  "jeu-nouvelles": () => ECRANS.jeu([["#A6841D", "Bob rejoint la partie"], ["#007559", "Alice rejoint la partie"], ["#773B95", "Sam part, 137 tuiles libres"], ["#56C4CA", "Nour rejoint la partie"]].map(n => nouvelle(...n)).join("")),
  partie: () => `${carteRemontee}${pionRemonte()}${feuille(onglets(0), `<div class="essaim">${joueur("Alice", "#007559", 312, "31 200", "il y a 2 h")}${joueur("Bob", "#A6841D", 268, "26 800", "il y a 40 min")}${joueur("Théo", "var(--moi)", 124, "12 400", "il y a 6 min", true)}${joueur("Chloé", "#EB31A5", 96, "9 600", "il y a 3 h")}${joueur("Nour", "#56C4CA", 41, "4 100", "hier")}</div>`)}${gestes}`,
  inviter: (copie = false) => `${carteRemontee}${pionRemonte()}${feuille(onglets(1), `<button class="plaque" aria-label="Copier le code K7MQ4P">${TERRAIN}<span class="tuiles">${[..."K7MQ4P"].map(l => `<span><svg viewBox="0 0 56 68.660"><g transform="translate(0 4)">${h(56, "var(--tranche)")}</g>${h(56, "var(--tuile)")}</svg><b>${l}</b></span>`).join("")}</span>${ic(copie ? IC.ok : IC.copier)}</button><button class="action">${ic(IC.partager)}Partager</button>`, "partage")}${gestes}`,
  activite: () => `${carteRemontee}${pionRemonte()}${feuille(onglets(2), `<ul class="trace">${pas("#773B95", "Sam part, 137 tuiles libres", "il y a 12 min")}${pas("#EB31A5", "Chloé rejoint la partie", "8 h 20")}${pas("#56C4CA", "Nour rejoint la partie", "Hier 18 h 42")}${pas("#773B95", "Sam rejoint la partie", "Hier 18 h 05")}${pas("#A6841D", "Bob rejoint la partie", "Hier 17 h 51")}</ul>`)}${gestes}`,
  "inviter-copie": () => ECRANS.inviter(true),
  parametres: () => `${carteRemontee}<div class="voile"></div>${feuille(titreDeFeuille("Paramètres"), `<div class="fiche"><svg viewBox="0 0 204 124" aria-hidden="true"><g transform="translate(0 3)">${h(98, "var(--moi)")}</g><g transform="translate(101 3)">${h(98, "var(--moi)")}</g><g transform="translate(123 16.400) scale(.9)"><g class="pion">${pion().replace(/<\/?svg[^>]*>/g, "")}</g></g></svg><div><b>Théo</b><span>theo@gmail.com</span></div></div>
    <ul class="rangs">${permissions}</ul>
    <ul class="rangs">${lien("Confidentialité")}${lien("Conditions d’utilisation")}${lien("Signaler un joueur")}${lien("Supprimer mon compte")}</ul>
    <ul class="rangs"><li class="quitter">${ic(IC.sortir)}Quitter la partie</li></ul>${version}`)}${gestes}`,
  cgu: () => `${pres("t-tete")}<main><b class="nom">Arpendo</b>%CGU%</main>`,
  suppression: () => `${pres("t-tete")}<main><b class="nom">Arpendo</b>%SUPPRESSION%</main>`,
};
const poser = (nom, mode, p) => { if (nom in ETATS) return poserEtat(nom, mode, p); const base = nom.replace("-bureau", ""), famille = { "pseudo-clavier": "pseudo", "prudence-b": "connexion alerte", "prudence-c": "prudence fixe", "accueil-b": "accueil", "accueil-b2": "accueil", "jeu-nouvelles": "jeu", "jeu-repos": "jeu", "inviter-copie": "inviter" }[base] || base, web = base === "cgu" || base === "suppression"; const corps = ECRANS[base]();
  return `<article class="ecran ${famille} ${web ? "page" : ""} ${nom.endsWith("-bureau") ? "bureau" : ""} ${mode === "sombre" ? "sombre" : ""} ${p === "200" ? "p200" : ""}" data-ecran="${nom}">${nom.endsWith("-bureau") ? corps.replace("#t-tete", "#t-bureau") : corps}</article>`; };
function montrer(ancre = location.hash) {
  const q = new URLSearchParams(ancre.slice(1)), nom = q.get("ecran"); if (q.get("pion")) PION = q.get("pion");
  document.body.classList.toggle("masse", q.get("carte") !== "fil"); document.body.classList.toggle("seul", !!nom);
  document.querySelector("#scene").innerHTML = nom ? poser(nom, q.get("mode") || "clair", q.get("police"))
    : `<div class="planche">${["clair", "sombre"].map(m => `<h2>${m === "clair" ? "De jour" : "De nuit"}</h2><div class="rangee">${["connexion", "pseudo", "accueil", "prudence", "couleur", "jeu", "partie", "inviter", "parametres", "cgu", "suppression", "cgu-bureau", "suppression-bureau"].map(n => poser(n, m)).join("")}</div>`).join("")}</div>`;
  descendre(); document.fonts.ready.then(descendre);
}
/* Un état peut montrer une zone déjà défilée, `data-defile` : « bas », ou ce qu'elle amène en haut. */
const descendre = () => document.querySelectorAll("[data-defile]").forEach(z => { z.scrollTop = z.dataset.defile === "bas" ? z.scrollHeight : z.querySelector(z.dataset.defile).offsetTop; });
%ETATS%
addEventListener("hashchange", () => montrer()); montrer();
