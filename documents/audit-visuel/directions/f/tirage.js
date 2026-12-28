const ECRANS = ["connexion", "pseudo", "accueil", "couleur", "jeu", "partie", "inviter", "parametres"];
const PAGES = ["cgu", "suppression"];
const COULEURS = ["#E9878A", "#BD3216", "#A6841D", "#97C425", "#007559", "#56C4CA", "#3B6DF4", "#BE85F9", "#773B95", "#EB31A5"];
const NOMS = ["rouge clair", "brique", "ocre", "vert pomme", "émeraude", "cyan", "bleu", "lilas", "prune", "magenta"];
const CHOISIE = 6, PRISES = [1, 2];
const modele = (id) => document.getElementById(id).content.firstElementChild.cloneNode(true);
let serie = 0;

// Un hexagone pointe en haut, de largeur l, centré en (x, y).
const hexagone = (x, y, l) => { const h = l / 2, r = l / Math.sqrt(3); return `M${x} ${y - r}l${h} ${r / 2}v${r}l${-h} ${r / 2}l${-h} ${-r / 2}v${-r}z`; };

// L'aperçu : trois tuiles telles que la carte les montre, la rue plus claire dans la même encre.
function fragment(svg) {
  const l = 214, id = `f${++serie}`, y = 118;
  const tuiles = [180 - l, 180, 180 + l].map((x) => hexagone(x, y, l)).join("");
  svg.innerHTML = `<defs><clipPath id="${id}"><path d="${tuiles}"/></clipPath></defs>
    <path d="${tuiles}" fill="var(--moi-rue)" transform="translate(-1.300 1.300)"/>
    <g clip-path="url(#${id})"><rect x="-200" y="-40" width="760" height="320" fill="var(--moi)"/>
      <g fill="none" stroke="var(--moi-mur)" transform="translate(0 4.500)" stroke-linecap="butt"><path d="M-60 214L128 78 250-30" stroke-width="15"/><path d="M128 78L300 178 420 214" stroke-width="22"/><path d="M36-30L128 78" stroke-width="10"/><path d="M226 135L340 20" stroke-width="10"/><path d="M40 142L104 260" stroke-width="10"/></g>
      <g fill="none" stroke="var(--moi-rue)"><path d="M-60 214L128 78 250-30" stroke-width="15"/><path d="M128 78L300 178 420 214" stroke-width="22"/><path d="M36-30L128 78" stroke-width="10"/><path d="M226 135L340 20" stroke-width="10"/><path d="M40 142L104 260" stroke-width="10"/></g></g>
    <path d="M${180 - l / 2} ${y - 62}v124M${180 + l / 2} ${y - 62}v124" stroke="var(--feuille)" stroke-width="3"/>`;
}

function nuancier(boite) {
  boite.innerHTML = COULEURS.map((c, i) => {
    const prise = PRISES.includes(i), id = `h${++serie}`, bord = hexagone(28, 30, 50);
    const plein = prise
      ? `<defs><pattern id="${id}" width="6" height="6" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><rect width="2" height="6" fill="${c}"/></pattern></defs><path d="${bord}" fill="url(#${id})" stroke="${c}" stroke-width="1.500"/>`
      : `<path class="teinte" style="--c:${c}" d="${bord}" fill="${c}"/>`;
    const choix = i === CHOISIE
      ? `<path d="${bord}" fill="none" stroke="var(--encre)" stroke-width="9"/><path d="${bord}" fill="${c}" stroke="var(--feuille)" stroke-width="3.500"/><path d="M18.500 30.500l6.500 6.500 13-13.500" fill="none" stroke="#FDFBF6" stroke-width="4"/>` : "";
    return `<button aria-label="${NOMS[i]}${prise ? ", prise" : ""}" ${prise ? 'aria-disabled="true"' : ""}><svg viewBox="0 0 56 60">${plein}${choix}</svg></button>`;
  }).join("");
}

// Le pion : une capsule tirée en deux encres. Sa couleur, un éclat de papier, l'ombre en hachures, dans une réserve.
const PION = `<path d="M15 84h20M10 87.500h30M8 91h34M12 94.500h26" stroke="var(--reserve)" stroke-width="5"/><path d="M15 84h20M10 87.500h30M8 91h34M12 94.500h26" stroke="var(--encre)" stroke-width="1.600"/>
  <rect x="6" y="6" width="38" height="70" rx="19" fill="#FDFBF6" stroke="#FDFBF6" stroke-width="8"/>
  <rect x="7.500" y="7.500" width="35" height="67" rx="17.500" fill="var(--moi)" stroke="#1A1D18" stroke-width="3.500"/>
  <path d="M33 13.500a12.500 12.500 0 0 1 6 11.500v32a13 13 0 0 1-13 13q-3 0-6-1.500 13-1 13-16z" fill="#1A1D18"/>
  <path d="M15.500 53V26.500a9.500 9.500 0 0 1 5-8.500" fill="none" stroke="#FDFBF6" stroke-width="4"/>`;

function garnir(e) {
  e.querySelectorAll("[data-tete]").forEach((n) => n.replaceWith(modele("tete-du-site")));
  e.querySelectorAll("[data-fragment]").forEach(fragment);
  e.querySelectorAll("[data-nuancier]").forEach(nuancier);
  e.querySelectorAll("[data-pion]").forEach((n) => { n.innerHTML = PION; });
  e.querySelectorAll("[data-sous]").forEach((n) => {
    const dessous = modele(n.dataset.sous);
    n.className += ` ${n.dataset.sous}`;
    n.append(...dessous.childNodes);
  });
  if (!e.classList.contains("page")) {
    e.insertAdjacentHTML("beforeend", `<div class="etat"><span>11:42</span><svg viewBox="0 0 34 11" width="34"><use href="#reseau"/></svg></div><div class="gestes"></div>`);
  }
  const champ = e.querySelector(".suppression .champ, .page .champ"), google = e.querySelector(".page .google");
  if (champ) champ.addEventListener("input", () => { google.hidden = champ.value.trim() !== "supprimer"; });
  return e;
}

// Compte supprimé : le résultat remplace le titre, en bloc d'encre ; les conséquences et le champ s'effacent.
function compteSupprime(e) {
  e.classList.add("faite");
  const titre = e.querySelector("h1");
  titre.className = "resultat";
  titre.textContent = "Ton compte Arpendo a été supprimé.";
  e.querySelectorAll(".graves, section").forEach((n) => n.remove());
  return e;
}

function ecran(nom, mode, police) {
  const e = garnir(modele(nom.replace("-bureau", "")));
  e.classList.add(mode);
  if (police === "200") e.classList.add("p200");
  return e;
}

const figure = (nom, mode, genre) => {
  const f = document.createElement("figure");
  f.className = genre;
  const fait = nom === "suppression-faite";
  const vue = fait ? compteSupprime(ecran("suppression", mode)) : ecran(nom, mode);
  f.append(vue, Object.assign(document.createElement("figcaption"), { textContent: fait ? `suppression, compte supprimé, ${mode}` : `${nom}, ${mode}` }));
  return f;
};

// Les états d'une tuile, sur la planche seulement : l'encre et la trame disent tout, sans transparence.
function tuile(genre) {
  const id = `t${++serie}`, bord = hexagone(85, 92, 150), rues = '<path d="M-10 60L100 100 190 40M100 100L70 200" stroke-width="13"/>';
  const encre = { prise: "#3B6DF4", arrive: "#3B6DF4", delai: "#EB31A5" }[genre], rue = { prise: "#94AFF5", delai: "#F396CB" }[genre];
  const points = [];
  if (genre === "arrive") for (let l = 0; l < 20; l++) for (let c = 0; c < 17; c++) points.push(`<path d="${hexagone(c * 11 + (l % 2) * 5.5 - 3, l * 9.526, 11)}"/>`);
  return `<svg viewBox="0 0 170 184"><defs><clipPath id="${id}"><path d="${bord}"/></clipPath><pattern id="${id}h" width="9" height="9" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><rect width="2.6" height="9" fill="#FDFBF6"/></pattern></defs>
    <rect width="170" height="184" fill="#E1DAC9"/><g fill="none" stroke="#FDFBF6">${rues}</g>
    ${encre && genre !== "arrive" ? `<g clip-path="url(#${id})"><rect width="170" height="184" fill="${encre}"/><g fill="none" stroke="${rue}">${rues}</g>${genre === "delai" ? `<rect width="170" height="184" fill="url(#${id}h)"/>` : ""}</g><path d="${bord}" fill="none" stroke="#1A1D18" stroke-width="3" transform="translate(.7 .7)"/>` : ""}
    ${genre === "voisine" ? `<path d="${hexagone(85, 92, 26)}" fill="#FDFBF6" stroke="#FDFBF6" stroke-width="16"/><path d="${hexagone(85, 92, 26)}" fill="none" stroke="#3B6DF4" stroke-width="8"/>` : ""}
    ${genre === "arrive" ? `<g class="trame-prise" clip-path="url(#${id})" fill="#3B6DF4">${points.join("")}</g>` : ""}</svg>`;
}
const TUILES = [["libre", "Libre, loin", "rien : le papier"], ["voisine", "Libre, voisine", "un point évidé : la place y est, l’encre pas encore"], ["arrive", "On y entre", "les points grossissent en 200 ms"],
  ["prise", "Prise", "l’aplat ; la rue plus claire"], ["delai", "En délai de reprise", "hachures de papier : à quelqu’un, mais pas maintenant"]];

function planche() {
  const p = document.createElement("div");
  p.className = "planche joue";
  p.innerHTML = "<header><h1>f — Tirage</h1><p>Arpendo est une image imprimée qu’on montre. Trois encres (papier, noir, vert), plus celle du joueur. Un seul sujet par écran, trop grand pour le cadre. Le point de trame est un hexagone : quand il grossit, il touche ses voisins et l’aplat est fait, comme une tuile qu’on prend.</p></header>";
  p.insertAdjacentHTML("beforeend", `<h2 class="t">Une tuile, d’un état à l’autre</h2><div class="etats">${TUILES.map(([g, n, d]) => `<figure>${tuile(g)}<b>${n}</b>${d}</figure>`).join("")}</div>`);
  for (const mode of ["clair", "sombre"]) {
    const t = Object.assign(document.createElement("h2"), { className: "t", textContent: mode === "clair" ? "De jour" : "De nuit" });
    const app = document.createElement("div"), web = document.createElement("div");
    app.className = web.className = "rang";
    web.style.marginTop = "32px";
    app.append(...ECRANS.map((n) => figure(n, mode, "app")));
    const bureaux = Object.assign(document.createElement("div"), { className: "empiles" });
    bureaux.append(...PAGES.map((n) => figure(`${n}-bureau`, mode, "bureau")));
    web.append(...[...PAGES, "suppression-faite"].map((n) => figure(n, mode, "mobile")), bureaux);
    p.append(t, app, web);
  }
  return p;
}

function afficher() {
  const lu = new URLSearchParams(location.hash.slice(1)), nom = lu.get("ecran");
  document.querySelectorAll("body>.ecran,body>.planche").forEach((n) => n.remove());
  document.body.classList.toggle("seul", Boolean(nom));
  document.body.append(nom ? ecran(nom, lu.get("mode") || "clair", lu.get("police")) : planche());
}
addEventListener("hashchange", afficher);
afficher();
