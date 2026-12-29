/* Les états : un écran existant, et ce qui y change. Ce fichier porte le mécanisme, les composants et les joueurs ; les
   états se déclarent dans un fichier par famille (pages.js…), dans ce dossier.

     declarer("accueil-parti", "accueil-repos", $ => { $(".creer").insertAdjacentHTML("beforebegin", "…"); });
     declarer("jeu-couleur-3", "jeu-calme", () => {}, { moi: 3 });     // moi : mon color_id, de 1 à 10 (UX §3.1)
     declarer("jeu-perte", "jeu-calme", $ => …, { carte: "perte" });   // carte : une situation de carte_g.py
     agrandir("scores-200", "scores");                                 // le même, texte à 200 %

   La base peut être elle-même un état. `$(sélecteur)` rend l'élément, et casse s'il n'y est plus ; le second argument de la
   fonction est l'écran entier. Une zone qui défile se montre plus bas par son attribut `data-defile` (script.js). Les textes sont
   ceux de la spec, au mot près ; `texte_a_valider`, dans cas.json, nomme les autres. */
const ETATS = {};
const declarer = (nom, base, change, options = {}) => { ETATS[nom] = { base, change, ...options }; };
const agrandir = (nom, base, change = () => {}) => declarer(nom, base, change, { police: "200" });
function poserEtat(nom, mode, police) {
  const { base, change, moi, carte: situation, police: laSienne } = ETATS[nom], cadre = document.createElement("template");
  cadre.innerHTML = poser(base, mode, police || laSienne);
  const ecran = cadre.content.firstElementChild;
  ecran.classList.add("nouveau"); ecran.dataset.ecran = nom;
  if (ecran.classList.contains("p200")) empiler(ecran);
  const pionHaut = ecran.querySelector(".pion-haut");
  if (pionHaut) ecran.querySelector(".feuille").after(ecran.querySelector(".carte"), pionHaut); // une ancre précède ce qui s'y accroche
  if (moi) { ecran.classList.add("a-moi"); for (const [cle, valeur] of Object.entries(maTeinte(moi, mode))) ecran.style.setProperty(cle, valeur); }
  if (situation) ecran.style.setProperty("--carte", `var(--carte-${mode}-${situation})`);
  change(selecteur => { const trouve = ecran.querySelector(selecteur); if (!trouve) throw Error(`${nom} : rien ne répond à « ${selecteur} »`); return trouve; }, ecran);
  return ecran.outerHTML;
}

/* À 200 %, le score et le temps ne tiennent plus côte à côte : le temps passe sous le score, dans la même partie du cadre (UX §7.1). */
function empiler(ecran) {
  const temps = ecran.querySelector(".cadre.temps"); if (!temps) return;
  temps.querySelectorAll(".coin").forEach(c => c.remove()); temps.className = "temps nb"; ecran.querySelector(".cadre.score").append(temps);
}

/* Les couleurs de joueur, par color_id (UX §3.1). Sur les quatre claires, la coche et le texte passent à l'encre (UX §1.5). */
const COLOR_IDS = COULEURS.map((_, i) => i + 1);
const surCouleur = id => [1, 4, 6, 8].includes(id) ? "#1A1D18" : "#FDFBF6";
const maTeinte = (id, mode) => ({ "--moi": COULEURS[id - 1], "--carte": `var(--carte-${mode}-${id})`, "--apercu": `var(--apercu-${mode}-${id})` });

/* L'attente (UX §13.2) : l'arc du client, Indicateur.cs, arrêté dans une position. Dans un bouton, le libellé garde sa place. */
const indicateur = `<svg class="indicateur" viewBox="0 0 24 24" role="img" aria-label="En cours"><path d="M22.75 12A10.75 10.75 0 1 1 12 1.25"/></svg>`;
const attendre = bouton => { bouton.classList.add("attend"); bouton.innerHTML = `<span class="libelle">${bouton.innerHTML}</span>${indicateur}`; };
const eteindre = bouton => { bouton.classList.add("eteint"); bouton.disabled = true; };
const allumer = bouton => { bouton.classList.remove("eteint"); bouton.disabled = false; };

const SEVERITES = { info: "e2ce", avertissement: "e4e0", bloquant: "e4e4" };
const secondaire = libelle => `<button class="secondaire">${libelle}</button>`;
/* Ce qui se pose sur un écran, sous la seule barre de gestes. */
const poserDevant = contenu => $ => $(".gestes").insertAdjacentHTML("beforebegin", contenu);

/* Un message en ligne (UX §13.3) : `ton` colore le glyphe, jamais le texte. */
const GLYPHES = { refus: "e4f8", alerte: "e4e0" };
const avis = (ton, texte) => `<p class="avis ${ton}" role="status">${ic(GLYPHES[ton])}<span>${texte}</span></p>`;
/* Ce qui n'est pas arrivé, à la place du contenu. */
const manque = texte => `<div class="echec">${avis("alerte", texte)}${secondaire("Réessayer")}</div>`;
/* Le bandeau (UX §2.4) : une action partage la rangée du message, deux descendent dessous. */
const bandeau = (severite, texte, ...actions) => `<div class="bandeau ${severite} ${actions.length > 1 ? "deux-actions" : ""}" role="status"><p>${ic(SEVERITES[severite])}<span>${texte}</span></p>`
  + (actions.length ? `<div class="actions">${actions.map(a => `<button class="texte">${a}</button>`).join("")}</div>` : "") + `</div>`;
const HORS_LIGNE = bandeau("avertissement", "Pas de réseau. La reprise est automatique.");
const COUPURE = bandeau("avertissement", "Coupure de plus de 5\u00a0min. Tes pas ne comptent pas pour l’instant.", "Réessayer");
/* La boîte (UX §2.6), sur son voile : un titre en h2, un corps en p, un bouton d'action. `dessous` — le clavier, la mention Mapbox —
   garde le bas de l'écran : la boîte et son voile s'arrêtent au-dessus, et son contenu défile. */
const boite = (contenu, dessous = "") => `<div class="devant"><div class="place"><div class="voile"></div><div class="boite" role="dialog" aria-modal="true">${contenu}</div></div>${dessous}</div>`;

/* Les dix joueurs, un par color_id, du plus grand territoire au plus petit : pseudo, couleur, tuiles, fraîcheur. */
const MOI = "Théo", DIX = [["Alice", 5, 312, "il y a 2 h"], ["Bob", 3, 268, "il y a 40 min"], ["Ines", 1, 197, "il y a 25 min"], ["Hugo", 2, 151, "hier"], [MOI, 7, 124, "il y a 6 min"],
  ["Chloé", 10, 96, "il y a 3 h"], ["Zoe", 4, 73, "il y a 5 h"], ["Max", 8, 58, "il y a 1 h"], ["Nour", 6, 41, "hier"], ["Sam", 9, 12, "il y a 12 min"]];
const PSEUDO_16 = "Marcheur_du_soir"; // le plus long que le format permette (UX §4.1)
/* Mes tuiles et mes points, dans le cadre du haut. */
const nombre = n => n.toLocaleString("fr-FR").replace(/\s/g, "\u00a0");
const marquer = ($, tuiles) => { $(".cadre.score b").textContent = nombre(tuiles); $(".cadre.score span").textContent = `${nombre(tuiles * 100)} pts`; };

/* Une planche de dix vignettes : dix états posés entiers, réduits de moitié, chacun montré entre `haut` et `bas` (en % de l'écran). */
const enPlanche = (noms, haut, bas) => (_, ecran) => {
  const mode = ecran.classList.contains("sombre") ? "sombre" : "clair";
  ecran.innerHTML = `<div class="vignettes" style="--haut:${haut};--bas:${bas}">${noms.map(nom => `<div>${poser(nom, mode)}</div>`).join("")}</div>`;
};
