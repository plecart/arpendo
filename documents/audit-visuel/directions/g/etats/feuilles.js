/* Les feuilles et leurs confirmations : « Partie » (UX §7.4), Paramètres (§8), tableau des scores (§9), quitter et supprimer (§2.6). */

const remplir = ($, contenu) => { $(".contenu").innerHTML = contenu; };
const manque = texte => `<div class="echec">${avis("alerte", texte)}${secondaire("Réessayer")}</div>`;
const enAttente = `<div class="attente">${indicateur}</div>`;
const MIS_A_JOUR = `<p class="mis-a-jour">Mis à jour il y a 6 min</p>`;
/* Un pseudo se replie après un souligné ou un tiret, avant de se couper n'importe où. */
const cesure = pseudo => pseudo.replace(/[_-]/g, "$&<wbr>");
const COUPURE = bandeau("avertissement", "Coupure de plus de 5\u00a0min. Tes pas ne comptent pas pour l’instant.", "Réessayer");
const sousLeCadre = ($, message) => $(".feuille").insertAdjacentHTML("beforebegin", message);

/* Les dix joueurs, un par color_id, du plus grand territoire au plus petit : pseudo, couleur, tuiles, fraîcheur. */
const MOI = "Théo", DIX = [["Alice", 5, 312, "il y a 2 h"], ["Bob", 3, 268, "il y a 40 min"], ["Ines", 1, 197, "il y a 25 min"], ["Hugo", 2, 151, "hier"], [MOI, 7, 124, "il y a 6 min"],
  ["Chloé", 10, 96, "il y a 3 h"], ["Zoe", 4, 73, "il y a 5 h"], ["Max", 8, 58, "il y a 1 h"], ["Nour", 6, 41, "hier"], ["Sam", 9, 12, "il y a 12 min"]];
const nombre = n => n.toLocaleString("fr-FR").replace(/\s/g, "\u00a0");
const essaim = (joueurs, fraicheur = true) => `<div class="essaim">${joueurs.map(([pseudo, id, tuiles, quand]) =>
  joueur(cesure(pseudo), COULEURS[id - 1], nombre(tuiles), nombre(tuiles * 100), fraicheur ? quand : "", pseudo === MOI)).join("")}</div>`;
const CINQ = DIX.filter(([pseudo]) => ["Alice", "Bob", MOI, "Chloé", "Nour"].includes(pseudo));
const marquer = ($, tuiles) => { $(".cadre.score b").textContent = nombre(tuiles); $(".cadre.score span").textContent = `${nombre(tuiles * 100)} pts`; };

/* Onglet « Joueurs » */
const joueurs = liste => $ => remplir($, essaim(liste));
declarer("joueurs-seul", "partie", $ => remplir($, `${essaim(CINQ.filter(([pseudo]) => pseudo === MOI))}<div class="seul-ici"><p>Personne d’autre pour l’instant.</p><button class="action">Inviter</button></div>`));
declarer("joueurs-chargement", "partie", $ => remplir($, enAttente));
declarer("joueurs-erreur", "partie", $ => remplir($, manque("La liste des joueurs n’est pas arrivée.")));
declarer("joueurs-hors-ligne", "partie", $ => { remplir($, MIS_A_JOUR + essaim(CINQ)); sousLeCadre($, COUPURE); });
declarer("joueurs-sans-capture", "partie", joueurs([...CINQ.slice(0, 4), ["Nour", 6, 0, "aucune capture pour l’instant"]]));
declarer("joueurs-dix", "partie", joueurs(DIX));
/* Un score à cinq chiffres, un pseudo de 16 caractères, dans la liste ; et mon score, dans le cadre. */
declarer("joueurs-larges", "partie", $ => {
  joueurs([[PSEUDO_16, 5, 38240, "il y a 40 min"], [MOI, 7, 12475, "il y a 6 min"], ["Grimpeuse-du-lac", 10, 10086, "il y a 2 h"], ["Nour", 6, 41, "hier"]])($);
  marquer($, 12475);
});
declarer("joueurs-larges-200", "joueurs-larges", () => {}, { police: 200 });
declarer("joueurs-200", "partie", joueurs(CINQ), { police: 200 });

/* Onglet « Inviter » */
const sansCode = place => $ => { $(".plaque").outerHTML = place; eteindre($(".partage .action")); };
declarer("inviter-chargement", "inviter", sansCode(`<div class="plaque">${TERRAIN}${indicateur}</div>`));
declarer("inviter-erreur", "inviter", sansCode(manque("Le code n’est pas arrivé.")));
declarer("inviter-200", "inviter", () => {}, { police: 200 });

/* Onglet « Activité » */
const trace = `<ul class="trace">${[["Sam part, 137 tuiles libres", 9, "il y a 12 min"], ["Chloé rejoint la partie", 10, "8 h 20"], ["Nour rejoint la partie", 6, "Hier 18 h 42"], ["Sam rejoint la partie", 9, "Hier 18 h 05"], ["Bob rejoint la partie", 3, "Hier 17 h 51"]]
  .map(([texte, id, quand]) => pas(COULEURS[id - 1], texte, quand)).join("")}</ul>`;
declarer("activite-vide", "activite", $ => remplir($, `<p class="rien">Rien à relever pour l’instant.</p>`));
declarer("activite-chargement", "activite", $ => remplir($, enAttente));
declarer("activite-erreur", "activite", $ => remplir($, manque("L’activité n’est pas arrivée.")));
declarer("activite-hors-ligne", "activite", $ => { remplir($, MIS_A_JOUR + trace); sousLeCadre($, COUPURE); });
declarer("activite-200", "activite", $ => remplir($, trace), { police: 200 });

/* Une feuille ouverte sur l'Accueil : un voile, et pas de mention, faute de carte. */
const surLAccueil = ($, feuilleOuverte) => { $(".creer").classList.add("defile"); $(".gestes").insertAdjacentHTML("beforebegin", `<div class="voile"></div>${feuilleOuverte}`); };

/* Paramètres (UX §8), au Menu et en partie. */
declarer("parametres-menu", "accueil-repos", $ => surLAccueil($, feuille(titreDeFeuille("Paramètres"), `<div class="fiche sans-tuile"><div><b>${MOI}</b><span>theo@gmail.com</span></div></div>
  <ul class="rangs">${permissions}</ul>
  <ul class="rangs">${["Confidentialité", "Conditions d’utilisation", "Signaler un joueur", "Supprimer mon compte depuis le web"].map(lien).join("")}</ul>
  <ul class="rangs"><li class="deconnexion">${ic(IC.sortir)}Se déconnecter de Google</li><li class="supprimer">Supprimer mon compte</li></ul>${version}`, "", "")));
declarer("parametres-200", "parametres-menu", () => {}, { police: 200 });
const permissionManquante = manquant => $ => { $(".rangs li").outerHTML = `<li class="incomplet">${ic(IC.bouclier)}<p>Permissions<small>${manquant}</small></p></li>`; };
declarer("parametres-permission-manquante", "parametres", permissionManquante("Localisation en arrière-plan non autorisée"));
declarer("parametres-permissions-manquantes", "parametres", permissionManquante("2 autorisations manquantes"));
declarer("parametres-permissions-200", "parametres-permission-manquante", $ => { $(".contenu").dataset.defile = ".incomplet"; }, { police: 200 });

/* Tableau des scores (UX §9). « Fermer » ne défile pas. */
const tableau = (contenu, titre = "Tableau des scores") => $ => surLAccueil($, feuille(titreDeFeuille(titre), contenu, "", `<div class="fermer"><button class="action">Fermer</button></div>`));
const PARTIS = `<p class="partis">Les joueurs ayant quitté la partie n’apparaissent pas au classement.</p>`;
declarer("scores", "accueil-repos", tableau(essaim(DIX, false) + PARTIS));
declarer("scores-abandonnee", "accueil-repos", tableau(`<p class="rien">Tous les joueurs ont quitté la partie.</p>${essaim(CINQ.slice(0, 3), false)}${PARTIS}`, "Partie abandonnée"));
declarer("scores-vide", "accueil-repos", tableau(`<p class="rien">Cette partie s’est terminée sans joueur.</p>`, "Partie abandonnée"));
declarer("scores-chargement", "accueil-repos", tableau(enAttente));
declarer("scores-erreur", "accueil-repos", tableau(manque("Le classement n’est pas arrivé.")));
declarer("scores-200", "scores", () => {}, { police: 200 });

/* Les deux confirmations à mot écrit, et ce qui leur arrive. `dessous` : ce que ni la boîte ni son voile ne recouvrent. */
const confirmer = ({ titre, corps, mot, action }, dessous) => $ => {
  $(".gestes").insertAdjacentHTML("beforebegin", boite(`<h2>${titre}</h2>${corps}<p class="libelle-du-mot">Écris <b>${mot}</b> pour confirmer</p><div class="mot"></div><button class="action">${action}</button><div class="ecart"></div><button class="texte annuler">Annuler</button>`, dessous));
  eteindre($(".boite .action"));
};
function declarerLaConfirmation(nom, base, demande, dessous) {
  declarer(nom, base, confirmer(demande, dessous));
  declarer(`${nom}-mot`, nom, $ => { $(".mot").textContent = demande.mot; allumer($(".boite .action")); });
  declarer(`${nom}-attente`, `${nom}-mot`, $ => { attendre($(".boite .action")); eteindre($(".annuler")); });
  declarer(`${nom}-echec`, `${nom}-mot`, $ => { $(".ecart").innerHTML = avis("alerte", "Le serveur ne répond pas."); });
  declarer(`${nom}-clavier`, nom, ($, ecran) => {
    $(".mot").innerHTML = `${demande.mot.slice(0, 5)}<i></i>`; $(".mot").classList.add("focus"); $(".boite").dataset.defile = "bas";
    ecran.querySelector(".devant > .pied")?.remove(); $(".devant").insertAdjacentHTML("beforeend", CLAVIER); $(".gestes").remove();
  });
  declarer(`${nom}-200`, `${nom}-echec`, () => {}, { police: 200 });
}
declarerLaConfirmation("supprimer", "parametres-menu", { titre: "Supprimer ton compte\u00a0?", mot: "supprimer", action: "Supprimer définitive\u00adment",
  corps: `<p>Ton compte est effacé immédiatement.</p><ul>${["Ton pseudo devient «\u00a0Joueur supprimé\u00a0» dans les classements.", "Ta couleur est libérée.", "Tes hexagones redeviennent libres.", "Ton pseudo ne sera jamais réattribué."].map(l => `<li>${l}</li>`).join("")}</ul>` });
const REVENIR = "<p>Tu peux rejoindre à nouveau, mais tu repars de zéro.</p>";
const PERDRE = "<p>Tu laisses 124 hexagones derrière toi. Ils redeviennent libres, et tu ne les récupéreras pas.</p>";
/* À 200 %, « définitivement » est plus large que la boîte : une césure invisible (U+00AD) lui donne où se couper. */
const quitter = corps => ({ titre: "Quitter définitive\u00adment\u00a0?", mot: "définitivement", action: "Quitter définitive\u00adment", corps });
declarerLaConfirmation("quitter", "parametres", quitter(PERDRE + REVENIR), mention);
declarer("quitter-sans-hexagone", "parametres", $ => { confirmer(quitter(REVENIR), mention)($); marquer($, 0); }, { carte: "sans-moi" });
declarer("quitter-dernier", "parametres", confirmer(quitter(`${PERDRE}<p>Tu es le dernier joueur\u00a0: la partie s’arrête avec toi.</p>`), mention));

/* Le bas de ce qui défile, pour la planche : ces vues sont des annexes, hors des comptes. */
for (const [nom, zone] of [["parametres", ".contenu"], ["parametres-menu", ".contenu"], ["joueurs-dix", ".contenu"], ["scores", ".contenu"], ["supprimer-200", ".boite"], ["quitter-200", ".boite"]])
  declarer(`${nom}-bas`, nom, $ => { $(zone).dataset.defile = "bas"; });
declarer("scores-milieu-bas", "scores", $ => { $(".contenu").dataset.defile = ".joueur:nth-child(5)"; });
