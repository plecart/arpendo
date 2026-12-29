/* L'écran Jeu : cadre et score vivant (UX §7.1), bandeaux (§2.4), capture (§3.3), carte masquée (§12.2), nouvelles (§7.2.1). */

const poserSurLaCarte = message => $ => $(".gestes").insertAdjacentHTML("beforebegin", message);
const restant = ($, texte) => { $(".temps > .ic").nextSibling.data = texte; };

/* Deux bases. La caméra suit le personnage : il est au centre, et « Recentrer » n'est pas là. Ou elle est libre : l'inverse (UX §7.2). */
const sans = (...absents) => $ => {
  for (const s of [".gain", ".nouvelle", ...absents]) $(s).remove();
  $(".gestes").before($(".journal")); // après le cadre du bas, sur le bord duquel il se pose
};
declarer("jeu-calme", "jeu", sans(".piece.moi"));
declarer("jeu-libre", "jeu", sans(".pion"), { carte: "ailleurs" });

/* Le cadre */
declarer("jeu-score-inconnu", "jeu-calme", $ => {
  $(".cadre.score b").textContent = "—"; $(".cadre.score span").textContent = "— pts";
  $(".carte").classList.add("nue"); eteindre($(".piece.partie"));
});
declarer("jeu-dix-minutes", "jeu-calme", $ => { restant($, "09:47"); $(".temps").classList.add("presse"); });
declarer("jeu-terminee", "jeu-calme", $ => restant($, "Terminée"));
declarer("jeu-encoche", "jeu-calme", ($, ecran) => { ecran.classList.add("a-encoche"); $(".etat").insertAdjacentHTML("beforeend", `<i class="encoche"></i>`); });

/* Les bandeaux, sous le cadre. Le Jeu reste tel qu'il était : la carte ne se grise ni ne se vide. */
const REGLAGES = "Réglages", MASQUER = "Masquer pour cette partie";
const prevenir = (nom, ...message) => declarer(nom, "jeu-calme", poserSurLaCarte(bandeau(...message)));
prevenir("jeu-session-perdue", "avertissement", "Ton compte est connecté sur un autre téléphone.", "Se connecter");
prevenir("jeu-serveur", "avertissement", "Le serveur ne répond pas. Garde l’application ouverte, la reprise est automatique.");
declarer("jeu-hors-ligne", "jeu-calme", poserSurLaCarte(HORS_LIGNE));
declarer("jeu-coupure", "jeu-calme", poserSurLaCarte(COUPURE));
prevenir("jeu-vitesse", "avertissement", "Trop vite : tes pas ne comptent pas.");
prevenir("jeu-instable", "info", "Connexion instable");
prevenir("jeu-arriere-plan", "avertissement", "Ta progression s’arrêtera si ton téléphone redémarre", REGLAGES, MASQUER);
prevenir("jeu-notifications", "avertissement", "Arpendo ne peut pas t’avertir si la capture s’arrête.", REGLAGES, MASQUER);
prevenir("jeu-captures-perdues", "info", "La coupure a duré trop longtemps : tes pas n’ont pas compté.");

/* Le score vivant : une plaque au-dessus du personnage, ou sous le score quand il est hors de l'écran. */
const plaque = (texte, classe = "") => poserSurLaCarte(`<span class="gain nb ${classe}" role="status">${texte}</span>`);
const TUILE_ECRITE = `<svg viewBox="0 0 12 13.860" role="img" aria-label="tuiles">${h(12, "currentColor")}</svg>`;
const varier = (tuiles, ...message) => $ => { marquer($, tuiles); plaque(...message)($); };
declarer("jeu-perte", "jeu-calme", varier(122, "−200"), { carte: "perte" });
declarer("jeu-bilan", "jeu-calme", varier(120, `−4 ${TUILE_ECRITE} pendant ton absence`), { carte: "bilan" });
declarer("jeu-plaque-sous-score", "jeu-libre", varier(125, "+100", "sous-score"));
/* Le repère d'arrivée chez Alice (UX §7.4) : bordé de crème, sinon il se perdrait sur une tuile de sa couleur. */
declarer("jeu-repere", "jeu-libre", poserSurLaCarte(`<svg class="repere" viewBox="0 0 16 18.475" aria-hidden="true">${h(16, COULEURS[4], 'stroke="#FDFBF6" stroke-width="2"')}</svg>`));

/* Une capture, sur une tuile prise à Alice : la couleur, le bord qui pulse, puis le score. Annulée, la tuile lui revient. */
declarer("jeu-capture-1", "jeu-calme", () => {}, { carte: "prise" });
declarer("jeu-capture-2", "jeu-calme", () => {}, { carte: "pulse" });
declarer("jeu-capture-3", "jeu-calme", varier(125, "+100"), { carte: "prise" });
declarer("jeu-capture-annulee", "jeu-calme", () => {}, { carte: "chez-alice" });
declarer("jeu-verrou", "jeu-calme", poserSurLaCarte(bandeau("info", `<b>Cette tuile est à Alice.</b><br><span class="nb">Tu pourras la reprendre dans 1\u00a0min\u00a012\u00a0s.</span>`)), { carte: "chez-alice" });

/* La carte masquée (UX §12.2) : elle n'existe pas, donc ni mention Mapbox, ni personnage. « Partie » reste la seule sortie. */
const MOTIF = `<svg class="motif" aria-hidden="true"><defs><pattern id="alveoles" width="60" height="103.920" patternUnits="userSpaceOnUse">`
  + [[1.5, 19.05], [-28.5, -32.910], [31.5, -32.910], [-28.5, 71.010], [31.5, 71.010]].map(([x, y]) => `<g transform="translate(${x} ${y})">${h(57, "var(--filet)")}</g>`).join("")
  + `</pattern></defs><rect width="100%" height="100%" fill="url(#alveoles)"/></svg>`;
const masquer = (nom, texte) => declarer(nom, "jeu-calme", $ => {
  $(".carte").outerHTML = MOTIF; $(".pion").remove(); $(".mapbox").remove();
  poserSurLaCarte(bandeau("bloquant", texte, REGLAGES))($);
});
masquer("jeu-masquee", "Sans ta position, Arpendo ne sait pas où tu marches.");
masquer("jeu-masquee-deux-refus", "Android ne redemandera plus. Ouvre les réglages pour autoriser la localisation.");
masquer("jeu-masquee-en-partie", "Tu es toujours dans la partie. Autorise la localisation pour reprendre la capture.");

/* Les nouvelles, dans leur forme courte (UX §7.4). Seul le pseudo se tronque ; « tuiles » ne s'écrit qu'à partir de 410 dp. */
const enBref = (id, pseudo, suite = "rejoint la partie") => nouvelle(COULEURS[id - 1], `<span class="pseudo">${pseudo}</span><span class="suite"> ${suite}</span>`);
const deLaPartie = texte => `<div class="nouvelle">${ic(IC.heure)}<span class="suite">${texte}</span></div>`;
const annoncer = (...nouvelles) => $ => { $(".journal").innerHTML = nouvelles.join(""); };
declarer("nouvelle-fin", "jeu-calme", $ => { restant($, "1 h 00"); annoncer(deLaPartie("Fin dans 1 h"))($); });
declarer("nouvelle-terminee", "jeu-terminee", annoncer(deLaPartie("Partie terminée")));

/* Les dix couleurs : le personnage sur sa tuile, puis une nouvelle de chacun, sur la surface la plus claire et sur la couleur opposée. */
for (const id of COLOR_IDS) declarer(`jeu-couleur-${id}`, "jeu-calme", () => {}, { moi: id });
declarer("jeu-dix-personnages", "jeu", enPlanche(COLOR_IDS.map(id => `jeu-couleur-${id}`), 31, 69));
const OPPOSEE = { 1: 6, 2: 6, 3: 7, 4: 8, 5: 10, 6: 1, 7: 3, 8: 4, 9: 4, 10: 5 }; // la couleur de joueur la plus éloignée, en teinte OKLCH
const surFonds = fond => (_, ecran) => {
  ecran.innerHTML = `<div class="fonds">${COLOR_IDS.map(id => `<div class="journal" style="background:${fond(id)}">${enBref(id, DIX.find(([, sien]) => sien === id)[0])}</div>`).join("")}</div>`;
};
declarer("nouvelles-dix-rue", "jeu", surFonds(() => "var(--rue)"));
declarer("nouvelles-dix-opposee", "jeu", surFonds(id => COULEURS[OPPOSEE[id] - 1]));

/* À 200 % */
declarer("jeu-200", "jeu-calme", annoncer(enBref(10, "Chloé")), { police: 200 });
declarer("nouvelles-200", "jeu-calme", $ => annoncer(enBref(3, "Bob"), enBref(5, PSEUDO_16), enBref(9, "Sam", `part, 137 <span class="au-large">tuiles </span>libres`), enBref(6, "Nour"), enBref(10, "Chloé"))($), { police: 200 });
for (const nom of ["jeu-masquee", "jeu-arriere-plan", "jeu-verrou"]) declarer(`${nom}-200`, nom, () => {}, { police: 200 });
declarer("jeu-capture-200", "jeu-capture-3", () => {}, { police: 200 });
declarer("jeu-arriere-plan-200-bas", "jeu-arriere-plan-200", $ => { $(".bandeau").dataset.defile = "bas"; });
