/* Les pages : Connexion, amorces de permission, pseudo, Accueil, couleur, « Lève la tête ». */

/* Connexion (UX §4, §2.1) et mise à jour (UX §11.2). Le message prend la place de l'accroche, « prends du terrain ». */
const dire = ($, ton, texte) => { $(".dit").innerHTML = avis(ton, texte); };
declarer("connexion-serveur", "connexion", $ => dire($, "alerte", "Le serveur ne répond pas."));
declarer("connexion-echec", "connexion", $ => dire($, "alerte", "La connexion a échoué. Réessaie."));
declarer("connexion-attente", "connexion", $ => attendre($(".google")));
declarer("connexion-hors-ligne", "connexion", $ => {
  eteindre($(".google"));
  $(".gestes").insertAdjacentHTML("beforebegin", bandeau("avertissement", "Pas de réseau. La reprise est automatique."));
});
declarer("connexion-session-perdue", "connexion", $ => $(".gestes").insertAdjacentHTML("beforebegin", bandeau("avertissement", "Capture interrompue : reconnecte-toi.")));
declarer("compte-banni", "connexion", $ => $(".gestes").insertAdjacentHTML("afterend", boite(`<p>Ce compte ne peut plus accéder au jeu.</p><button class="action">Fermer</button>`)));
declarer("mise-a-jour", "connexion", $ => {
  $(".sous").innerHTML = `<div class="dit"><h1>Mise à jour nécessaire</h1><p>Cette version d’Arpendo n’est plus compatible avec le serveur. Installe la dernière version pour continuer à jouer.</p></div><button class="action">Mettre à jour</button>`;
});
declarer("mise-a-jour-200", "mise-a-jour", () => {}, { police: 200 });

/* Les amorces, avant la boîte d'Android (UX §12.3, §10.3). « Continuer » n'est pas dans la spec : à valider. */
const amorcer = phrase => $ => { $(".nom").remove(); $(".sous").outerHTML = `<div class="amorce"><p>${phrase}</p><button class="action">Continuer</button></div>`; };
declarer("amorce-position", "connexion", amorcer("Arpendo a besoin de ta position pour colorer les hexagones où tu marches."));
declarer("amorce-notifications", "connexion", amorcer("Arpendo t’avertit si la capture s’arrête."));
declarer("amorce-arriere-plan", "connexion", amorcer("Arpendo collecte ta localisation même quand l’application est fermée, pour que la capture reprenne toute seule après un redémarrage de ton téléphone."));
declarer("amorce-arriere-plan-200", "amorce-arriere-plan", () => {}, { police: 200 });

/* Pseudo (UX §4.1). Le glyphe est au bout de la ligne ; le message prend la place de « Définitif », dessous. */
const PSEUDO_16 = "Marcheur_du_soir";
function ecrirePseudo($, pseudo, bout, message, classe = "") {
  $(".grand-nom").outerHTML = `<div class="grand-nom ${classe}" style="--n:${Math.max(4, pseudo.length)}"><b>${pseudo || "&#8203;"}</b><i></i>${bout}</div>`;
  if (message) { $(".ecrire > p").outerHTML = `<p class="sous-champ" role="status">${message}</p>`; eteindre($(".action")); }
}
const refuserPseudo = (pseudo, message) => $ => ecrirePseudo($, pseudo, ic(GLYPHES.refus), message, "refus");
const AIDE = "3 à 16 caractères, lettres, chiffres, tiret et souligné.";
declarer("pseudo-vide", "pseudo-clavier", $ => ecrirePseudo($, "", "", AIDE));
declarer("pseudo-verification", "pseudo-clavier", $ => ecrirePseudo($, "Theo", indicateur, "Vérification…"));
declarer("pseudo-invalide", "pseudo-clavier", refuserPseudo("Théo", "Pas de é dans un pseudo."));
declarer("pseudo-pris", "pseudo-clavier", refuserPseudo("Alex", "Alex est déjà pris."));
declarer("pseudo-serveur", "pseudo", $ => {
  ecrirePseudo($, "Theo", ic(GLYPHES.alerte), "Le serveur ne répond pas.", "alerte");
  $(".ecrire").insertAdjacentHTML("beforeend", secondaire("Réessayer"));
});
declarer("pseudo-hors-ligne", "pseudo-clavier", $ => ecrirePseudo($, "Theo", ic(GLYPHES.alerte), "Ton pseudo sera vérifié au retour du réseau.", "alerte"));
declarer("pseudo-16", "pseudo-clavier", $ => ecrirePseudo($, PSEUDO_16, ic(IC.ok)));
declarer("pseudo-200", "pseudo-clavier", $ => {
  ecrirePseudo($, "Theo", ic(GLYPHES.alerte), "Le serveur ne répond pas.", "alerte");
  $(".ecrire").insertAdjacentHTML("beforeend", secondaire("Réessayer"));
  $(".ecrire").append($(".action")); $(".ecrire").classList.add("defile");
}, { police: 200 });

/* Accueil (UX §5). Les flèches n'y sont éteintes que faute de code (UX §5.2). */
const duree = (cran, libelle, fin) => $ => {
  $(".crans").outerHTML = `<div class="crans" style="--cran:${cran}">${[0, 1, 2, 3, 4, 5, 6, 7].map(i => `<i class="${i < cran ? "pris" : ""}" style="--i:${i}"></i>`).join("")}<svg viewBox="0 0 34 39.300">${h(34, "var(--action)", 'stroke="var(--papier)" stroke-width="3"')}</svg></div>`;
  $(".titre2 b").textContent = libelle; $(".creer-fin span").textContent = fin;
};
const heure = texte => texte.replace(/ h /, "\u00a0h\u00a0");
const LETTRES = 6;
function taperCode($, code) {
  $(".lettres").innerHTML = [...code].map(c => `<span>${c}</span>`).join("") + "<u></u>".repeat(LETTRES - code.length) + `<i class="ic coller" aria-hidden="true">&#x${IC.coller};</i>`;
  const fleche = $(".code button"); fleche.classList.toggle("eteint", code.length < LETTRES); fleche.disabled = code.length < LETTRES;
}
const CODE = "K7MQ4P";
declarer("accueil-repos", "accueil", $ => { taperCode($, ""); duree(4, "24 h", heure("fin demain, 11 h 42"))($); });
declarer("accueil-parti", "accueil-repos", $ => $(".creer").insertAdjacentHTML("beforebegin", `<p class="zone parti" role="status">Tu as quitté la partie.</p>`));
declarer("accueil-localisation-refusee", "accueil-repos", $ => $(".gestes").insertAdjacentHTML("beforebegin", bandeau("bloquant", "Sans ta position, Arpendo ne sait pas où tu marches.", "Réglages")));
declarer("accueil-30-min", "accueil-repos", duree(0, "30 min", heure("fin aujourd’hui, 12 h 12")));
declarer("accueil-1-mois", "accueil-repos", duree(7, "1 mois", heure("fin le 14 août, 11 h 42")));
/* Clavier ouvert : « Rejoindre » monte au-dessus de lui, « Créer » reste dessous dans le défilement. */
declarer("accueil-clavier", "accueil-repos", ($, ecran) => {
  const blocs = $(".creer"), rejoindre = document.createElement("div");
  rejoindre.className = "rejoindre"; rejoindre.append($(".creer h2"), $(".code")); blocs.prepend(rejoindre);
  blocs.classList.remove("ensemble"); blocs.classList.add("defile", "au-clavier");
  $(".code").classList.add("focus"); $(".gestes").outerHTML = CLAVIER; $(".clavier").classList.add("capitales");
});
declarer("accueil-code-incomplet", "accueil-clavier", $ => taperCode($, "K7MQ"));
declarer("accueil-code-complet", "accueil-repos", $ => taperCode($, CODE));
const sousLeCode = (ton, texte) => $ => { $(".code").insertAdjacentHTML("afterend", avis(ton, texte)); $(".code").classList.toggle("refus", ton === "refus"); };
declarer("accueil-code-refuse", "accueil-code-complet", sousLeCode("refus", "Cette partie a déjà 10 joueurs."));
declarer("accueil-code-verification", "accueil-code-complet", $ => attendre($(".code button")));
declarer("accueil-code-hors-ligne", "accueil-code-complet", sousLeCode("alerte", "Pas de réseau. Le code n’est pas vérifié."));
declarer("accueil-creer-echec", "accueil-repos", $ => $(".creer-fin").insertAdjacentHTML("afterend", avis("alerte", "Pas de réseau. La partie n’est pas créée.")));
declarer("accueil-200", "accueil-code-refuse", $ => $(".creer").classList.add("defile"), { police: 200 });

/* Couleur (UX §5.3). Sans couleur choisie, les trois tuiles de l'aperçu sont libres et le bouton est éteint. */
const palette = (choisie, prises) => { const jetons = COLOR_IDS.map(id => jeton(id - 1, choisie - 1, prises.map(p => p - 1), surCouleur(id)));
  return `<div class="rang">${jetons.slice(0, 5).join("")}</div><div class="rang">${jetons.slice(5).join("")}</div>`; };
const sansChoix = contenu => $ => { $(".vue i").classList.add("libre"); $(".palette").innerHTML = contenu; eteindre($(".action")); };
const DEJA_PRISES = [2, 3], MA_COULEUR = 7;
for (const id of COLOR_IDS) declarer(`couleur-${id}`, "couleur", $ => { $(".palette").innerHTML = palette(id, []); }, { moi: id });
declarer("couleur-dix", "couleur", (_, ecran) => { ecran.innerHTML = vignettes(COLOR_IDS.map(id => `couleur-${id}`), ecran.classList.contains("sombre") ? "sombre" : "clair", 38.5, 75.5); });
declarer("couleur-neuf-prises", "couleur", sansChoix(palette(0, COLOR_IDS.filter(id => id !== MA_COULEUR))));
declarer("couleur-aucune", "couleur", sansChoix(palette(0, DEJA_PRISES)));
declarer("couleur-chargement", "couleur", sansChoix(indicateur));
declarer("couleur-erreur", "couleur", sansChoix(`<div class="echec">${avis("alerte", "Les couleurs disponibles ne sont pas arrivées.")}${secondaire("Réessayer")}</div>`));
declarer("couleur-prise-entre-temps", "couleur", sansChoix(palette(0, [...DEJA_PRISES, MA_COULEUR]) + avis("alerte", "Cette couleur vient d’être prise. Choisis-en une autre.")));
declarer("couleur-200", "couleur-prise-entre-temps", $ => { $(".palette").append($(".action")); $(".palette").classList.add("defile"); }, { police: 200 });

/* « Lève la tête » (UX §6) : l'échec est celui de « Jouer » (UX §5.3), écrit au-dessus de lui. */
declarer("prudence-attente", "prudence-b", $ => attendre($(".action")));
declarer("prudence-echec", "prudence-b", $ => $(".action").insertAdjacentHTML("beforebegin", avis("alerte", "Le serveur ne répond pas.")));
declarer("prudence-200", "prudence-echec", () => {}, { police: 200 });
