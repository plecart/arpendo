using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Arpendo.Domaine.Interface
{
    /// <summary>
    /// Les textes de l'interface, une table par langue, lus par leur clé (ADR client-07, « Les 9
    /// textes ») : aucun texte n'est écrit en dur dans l'UXML. Les 9 premières clés sont celles de
    /// l'ARB du socle Flutter, et le commentaire de chacune reprend sa description, corrigée là où la
    /// spec a changé depuis ; les suivantes viennent de la spec UX, que leur commentaire cite.
    /// </summary>
    public static class Textes
    {
        /// <summary>
        /// La table <c>fr</c>, seule langue livrée (spec UX §0). Certains textes ont des paramètres, que
        /// <see cref="string.Format(string, object[])"/> compose. Quatre familles finissent par la valeur qu'elles
        /// nomment : <c>duree</c> et <c>dureeParlee</c>, <c>mois</c>, <c>couleur</c>. Les unités du temps restant et du
        /// score ont seules un pluriel (<see cref="Accorder"/>). Une langue de plus serait une table de plus, aux mêmes
        /// clés.
        /// </summary>
        /// <remarks>
        /// Une clé absente lève <see cref="KeyNotFoundException"/> à la lecture. Une clé doublée
        /// lèverait au chargement du type, au lieu d'écraser la première en silence. La table est
        /// en lecture seule jusque sous un transtypage : l'écrire lève
        /// <see cref="System.NotSupportedException"/>.
        /// </remarks>
        /// <example><c>Textes.Fr["attenteActionReessayer"]</c> rend « Réessayer ».</example>
        public static readonly IReadOnlyDictionary<string, string> Fr = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>
        {
            // Le nom — ne se traduit jamais. Le logotype le compose en Roboto w500 (UX §1.2) ; il est
            // dans la table parce qu'aucun texte n'est écrit en dur dans l'interface (ADR client-07).
            { "marqueNom", "Arpendo" },

            // Cité — cadrage §1, ne pas modifier. Accroche, sous le nom : écran d'attente (UX §2.1),
            // Connexion (UX §4), Accueil (UX §5).
            { "marqueAccroche", "prends du terrain" },

            // Cité — spec UX §2.1 et §4, ne pas modifier. Écran d'attente du démarrage, serveur
            // injoignable à n'importe quelle étape de la séquence, avec le bouton « Réessayer » ;
            // jamais le Menu. Et message de l'écran Connexion. À la place de l'accroche.
            { "attenteServeurInjoignable", "Le serveur ne répond pas." },

            // Écran d'attente (UX §2.1) : relance la séquence de démarrage.
            { "attenteActionReessayer", "Réessayer" },

            // Bandeau, priorité 6 de la table UX §2.4 : le téléphone n'a aucune interface réseau
            // active, coupure de moins de 5 min. Sans action.
            { "bandeauPasDeReseau", "Pas de réseau. La reprise est automatique." },

            // Cité — spec UX §2.4, ne pas modifier. Bandeau, priorité 5 : le serveur ne répond pas,
            // réseau présent, coupure de moins de 5 min. Sans action.
            { "bandeauServeurInjoignable", "Le serveur ne répond pas. Garde l'application ouverte, la reprise est automatique." },

            // Cité — spec UX §2.4, ne pas modifier. Bandeau, priorité 4 : la session est perdue —
            // texte générique, que choisit `Bandeau.TexteDeSessionPerdue`. En partie, avec l'action
            // « Se connecter » ; au démarrage, sur l'écran Connexion, sans action.
            { "bandeauSessionPerdue", "Capture interrompue : reconnecte-toi." },

            // Cité — spec UX §2.4, ne pas modifier. Bandeau, priorité 4 : la session a été remplacée
            // par une connexion sur un autre téléphone (raison `session_remplacee`). S'affiche comme
            // `bandeauSessionPerdue`.
            { "bandeauSessionRemplacee", "Ton compte est connecté sur un autre téléphone." },

            // Cité — spec UX §2.4, ne pas modifier. Action du bandeau de priorité 4, en partie : mène à
            // l'écran Connexion.
            { "bandeauSeConnecter", "Se connecter" },

            // Bandeau de la version recommandée non atteinte. Sans emploi : la spec UX §11.2 n'a
            // plus qu'un niveau, « pas de version recommandée, donc pas de bandeau de mise à
            // jour ». Repris avec les 9 valeurs de l'ADR client-07.
            { "bandeauMiseAJourDisponible", "Une nouvelle version est disponible." },

            // Cité — spec UX §11.2, ne pas modifier. Titre de l'écran bloquant de version
            // minimale. Préfixe `miseAJour*` et non `bandeau*` : ce dernier est réservé au
            // composant Bandeau.
            { "miseAJourTitre", "Mise à jour nécessaire" },

            // Cité — spec UX §11.2, ne pas modifier. Corps de l'écran bloquant : dit la cause et le
            // geste, sans jargon de version.
            { "miseAJourCorps", "Cette version d'Arpendo n'est plus compatible avec le serveur. Installe la dernière version pour continuer à jouer." },

            // Cité — spec UX §11.2, ne pas modifier. Action unique de l'écran bloquant : ouvre la
            // fiche du magasin. Seule clé de ce libellé.
            { "miseAJourAction", "Mettre à jour" },

            // Cité — spec UX §4, ne pas modifier. Libellé du bouton de connexion, en bande basse de
            // l'écran Connexion : son action principale.
            { "connexionAction", "Se connecter avec Google" },

            // Cité — spec UX §4, ne pas modifier. Message à la place de l'accroche : tout échec autre
            // que l'annulation, le réseau, le compte banni et le serveur ou Google injoignable.
            { "connexionEchec", "La connexion a échoué. Réessaie." },

            // Cité — spec UX §4, ne pas modifier. Phrase d'acceptation sous le bouton de connexion, dans
            // tous ses états ; ce n'est pas un lien.
            { "connexionAcceptation", "En te connectant, tu acceptes les conditions d'utilisation." },

            // Cité — spec UX §4 et §8, ne pas modifier. Lien juridique sous `connexionAcceptation`, et ligne des
            // Paramètres.
            { "connexionLienConfidentialite", "Confidentialité" },

            // Cité — spec UX §4, ne pas modifier. Lien juridique, après `connexionLienConfidentialite`.
            { "connexionLienCgu", "CGU" },

            // Cité — spec UX §4, ne pas modifier. Modale du compte banni (« Erreur — refus
            // serveur ») : aucun détail, aucun recours dans l'app. Jamais un bandeau.
            { "compteBanniMessage", "Ce compte ne peut plus accéder au jeu." },

            // Cité — spec UX §4, ne pas modifier. Action unique de la modale du compte banni.
            { "compteBanniActionFermer", "Fermer" },

            // Cité — spec UX §4.1, ne pas modifier. Titre de l'écran du choix du pseudo, et libellé
            // TalkBack de son champ.
            { "pseudoTitre", "Choisis ton pseudo" },

            // Cité — spec UX §4.1, ne pas modifier. Message du champ du pseudo, vide ou en cours de
            // saisie ; indication TalkBack du champ.
            { "pseudoAide", "3 à 16 caractères, lettres, chiffres, tiret et souligné." },

            // Cité — spec UX §4.1, ne pas modifier. Format invalide, un élément hors du jeu de
            // caractères qui a un glyphe : {0}, cet élément (`VerdictDuPseudo.ElementFautif`), la
            // partie en italique de la spec. S'affiche après `Pseudo.InactiviteDeFrappeMs` sans
            // frappe, ou à la validation du champ : touche d'action, perte du focus.
            { "pseudoHorsDuJeu", "Pas de {0} dans un pseudo." },

            // Retenu par le mainteneur le 16 décembre 2026 (PR #181) : la spec UX §4.1 n'a pas de
            // texte pour un élément fautif sans glyphe (`VerdictDuPseudo.ElementFautifVisible`
            // faux), qui laisserait un blanc dans `pseudoHorsDuJeu`. S'affiche comme lui.
            { "pseudoEspace", "Pas d'espace dans un pseudo." },

            // Cité — spec UX §4.1, ne pas modifier. Format invalide, moins de 3 caractères.
            // S'affiche comme `pseudoHorsDuJeu`.
            { "pseudoTropCourt", "Il faut au moins 3 caractères." },

            // Cité — spec UX §4.1, ne pas modifier. Sous le champ, précédé d'un cadenas, quand le pseudo est
            // valide et disponible : le seul avertissement avant « Continuer ».
            { "pseudoDefinitif", "Définitif" },

            // Cité — spec UX §4.1, ne pas modifier. Message du champ pendant qu'une vérification de
            // disponibilité est en route.
            { "pseudoVerification", "Vérification…" },

            // Cité — spec UX §4.1, ne pas modifier. Le filtre de grossièretés du serveur refuse le
            // pseudo (`pseudo_refuse`) : jamais de détail.
            { "pseudoRefuse", "Ce pseudo n'est pas autorisé." },

            // Cité — spec UX §4.1, ne pas modifier. Un autre compte a ce pseudo
            // (`pseudo_indisponible`) : {0}, le pseudo saisi, en italique dans la spec.
            { "pseudoPris", "{0} est déjà pris." },

            // Cité — spec UX §4.1, ne pas modifier. Le pseudo est valide et disponible : {0}, comme
            // dans `pseudoPris`. Annoncé par le lecteur d'écran, jamais affiché : la coche suffit.
            { "pseudoDisponible", "{0} est disponible" },

            // Cité — spec UX §4.1, ne pas modifier. Message du champ quand un pseudo bien formé attend
            // le réseau pour être vérifié.
            { "pseudoHorsLigne", "Ton pseudo sera vérifié au retour du réseau." },

            // Cité — spec UX §4.1, ne pas modifier. Bouton de l'écran du choix du pseudo : l'enregistre
            // aussitôt.
            { "pseudoContinuer", "Continuer" },

            // Cité — spec UX §5.2, ne pas modifier. Intitulé du bloc « Rejoindre une partie » de
            // l'Accueil, et libellé TalkBack du champ du code de partie.
            { "rejoindreTitre", "Rejoindre une partie" },

            // Indication TalkBack du champ du code de partie, jamais affichée : vide, il n'a pas de message (spec
            // UX §5.2), et ses six traits ne se lisent pas à voix haute (§0).
            { "codeAide", "Saisis le code à 6 caractères." },

            // Cité — spec UX §5.1, ne pas modifier. Intitulé du bloc « Créer ta partie » de l'Accueil, puis le nom
            // de son bouton flèche au lecteur d'écran.
            { "creerTitre", "Créer ta partie" },
            { "creerAction", "Créer la partie" },

            // Nom du curseur de durée pour le lecteur d'écran : il ne s'affiche pas (spec UX §5.1).
            { "dureeTitre", "Durée de la partie" },

            // Cité — spec UX §5.1, ne pas modifier. Les huit durées du curseur, la clé finissant par
            // `DureeDePartie.Secondes`.
            { "duree1800", "30 min" },
            { "duree3600", "1 h" },
            { "duree7200", "2 h" },
            { "duree14400", "4 h" },
            { "duree86400", "24 h" },
            { "duree172800", "48 h" },
            { "duree604800", "1 semaine" },
            { "duree2592000", "1 mois" },

            // Les mêmes durées, dites par le lecteur d'écran : l'unité en toutes lettres, comme « 24 heures »
            // dans la spec UX §5.1, « Accessibilité ».
            { "dureeParlee1800", "30 minutes" },
            { "dureeParlee3600", "1 heure" },
            { "dureeParlee7200", "2 heures" },
            { "dureeParlee14400", "4 heures" },
            { "dureeParlee86400", "24 heures" },
            { "dureeParlee172800", "48 heures" },
            { "dureeParlee604800", "1 semaine" },
            { "dureeParlee2592000", "1 mois" },

            // Cité — spec UX §5.1, ne pas modifier. La fin de la partie, au bloc « Créer ta partie », que compose
            // `LigneDeFin` selon le jour : {0}, l'heure ; {1}, les minutes sur deux chiffres ; {2}, le jour du mois ;
            // {3}, le mois. Ses espaces insécables gardent sur une ligne l'heure, et la date.
            { "finAujourdHui", "fin aujourd'hui, {0}\u00A0h\u00A0{1}" },
            { "finDemain", "fin demain, {0}\u00A0h\u00A0{1}" },
            { "finLe", "fin le {2}\u00A0{3}, {0}\u00A0h\u00A0{1}" },

            // Le {2} de `finLe` au premier du mois ; les autres jours s'écrivent en chiffres.
            { "jourPremier", "1er" },

            // Le {3} de `finLe`, la clé finissant par le numéro du mois.
            { "mois1", "janvier" },
            { "mois2", "février" },
            { "mois3", "mars" },
            { "mois4", "avril" },
            { "mois5", "mai" },
            { "mois6", "juin" },
            { "mois7", "juillet" },
            { "mois8", "août" },
            { "mois9", "septembre" },
            { "mois10", "octobre" },
            { "mois11", "novembre" },
            { "mois12", "décembre" },

            // Cité — spec UX §5.1, ne pas modifier. Au bloc « Créer ta partie », son bouton touché hors ligne.
            { "creerHorsLigne", "Pas de réseau. La partie n'est pas créée." },

            // Cité — spec UX §5.2, ne pas modifier. Le nom, au lecteur d'écran, du bouton flèche du bloc « Rejoindre une
            // partie » : il vérifie le code.
            { "rejoindreAction", "Rejoindre" },

            // Le nom, au lecteur d'écran, de l'icône « coller » du champ du code (spec UX §1.8, §5.2).
            { "codeColler", "Coller" },

            // Cité — spec UX §5.2, ne pas modifier. Les quatre refus d'un code, sous son champ :
            // `code_inconnu`, `partie_terminee`, `partie_complete`, `deja_dans_une_partie`.
            { "codeInconnu", "Ce code n'existe pas." },
            { "codePartieTerminee", "Cette partie est terminée." },
            { "codePartieComplete", "Cette partie a déjà 10 joueurs." },
            { "codeDejaEnPartie", "Tu es déjà dans une partie." },

            // Cité — spec UX §5.2, ne pas modifier. Au bloc « Rejoindre une partie », son bouton touché hors ligne.
            { "codeHorsLigne", "Pas de réseau. Le code n'est pas vérifié." },

            // Cité — spec UX §5.3, ne pas modifier. Titre de la page des couleurs.
            { "couleurTitre", "Choisis ta couleur" },

            // Cité — spec UX §5.3, ne pas modifier. Bouton de la page des couleurs quand « Lève la tête » suit : y
            // mène.
            { "couleurSuivant", "Suivant" },

            // Cité — spec UX §5.3 et §6, ne pas modifier. Bouton de la page des couleurs une fois l'avertissement
            // accepté, et de « Lève la tête » : crée ou rejoint la partie.
            { "jouer", "Jouer" },

            // Cité — spec UX §5.3, ne pas modifier. Sous la grille : un autre joueur vient de prendre la
            // couleur choisie (`couleur_prise`).
            { "couleurVientDEtrePrise", "Cette couleur vient d'être prise. Choisis-en une autre." },

            // Cité — spec UX §5.3, ne pas modifier. À la place de la grille, avec `attenteActionReessayer` : sa
            // lecture a échoué.
            { "couleursErreur", "Les couleurs disponibles ne sont pas arrivées." },

            // Cité — spec UX §3.1, colonne « Nom (interne) », ne pas modifier. Le nom d'une pastille pour le lecteur
            // d'écran, la clé finissant par le `color_id`.
            { "couleur1", "rouge clair" },
            { "couleur2", "brique" },
            { "couleur3", "ocre" },
            { "couleur4", "vert pomme" },
            { "couleur5", "émeraude" },
            { "couleur6", "cyan" },
            { "couleur7", "bleu" },
            { "couleur8", "lilas" },
            { "couleur9", "prune" },
            { "couleur10", "magenta" },

            // L'état d'une pastille prise pour le lecteur d'écran, après son nom (spec UX §5.3, « États d'une
            // couleur »).
            { "couleurPrise", "prise" },

            // Cité — spec UX §6, ne pas modifier. L'avertissement de sécurité, une fois par compte : son titre,
            // ses deux règles et son lien vers les CGU, qui est aussi une ligne des Paramètres (§8) ; son bouton est
            // `jouer`.
            { "avertissementTitre", "Lève la tête" },
            { "avertissementVolant", "Jamais au volant" },
            { "avertissementLieuPrive", "Jamais dans un lieu privé" },
            { "avertissementLien", "Conditions d'utilisation" },

            // Cité — spec UX §7.0, ne pas modifier. Les trois liens de l'attribution, que Mapbox exige
            // sur toute carte de son SDK : ses propres termes, le dernier en anglais, ne se traduisent
            // pas.
            { "attributionMapbox", "© Mapbox" },
            { "attributionOpenStreetMap", "© OpenStreetMap" },
            { "attributionAmeliorer", "Improve this map" },

            // Cité — spec UX §7.2, ne pas modifier. Le bouton flottant qui ramène la carte au joueur : à icône
            // seule, son nom ne se lit qu'au lecteur d'écran.
            { "recentrer", "Recentrer" },

            // Cité — spec UX §7.1, « Le timer », ne pas modifier. Le temps restant, que compose `TempsRestant` : {0} et
            // {1}, les quantités, de la plus grande unité à la plus petite. Ses espaces insécables le gardent sur une
            // ligne.
            { "tempsJours", "{0}\u00A0j" },
            { "tempsJoursEtHeures", "{0}\u00A0j\u00A0{1:00}\u00A0h" },
            { "tempsHeures", "{0}\u00A0h" },
            { "tempsHeuresEtMinutes", "{0}\u00A0h\u00A0{1:00}" },
            { "tempsMinutes", "{0}\u00A0min" },
            { "tempsMinutesEtSecondes", "{0:00}:{1:00}" },
            { "tempsEcoule", "Terminée" },

            // Le même temps, dit par le lecteur d'écran, comme « Temps restant : 2 jours et 4 heures » (issue #214,
            // décision 19) : `tempsLu` reçoit une quantité, ou deux par `tempsLuEt`. Chaque unité s'accorde (`Accorder`).
            { "tempsLu", "Temps restant : {0}" },
            { "tempsLuEt", "{0} et {1}" },
            { "tempsLuJour", "{0} jour" },
            { "tempsLuJours", "{0} jours" },
            { "tempsLuHeure", "{0} heure" },
            { "tempsLuHeures", "{0} heures" },
            { "tempsLuMinute", "{0} minute" },
            { "tempsLuMinutes", "{0} minutes" },
            { "tempsLuSeconde", "{0} seconde" },
            { "tempsLuSecondes", "{0} secondes" },

            // Cité — spec UX §7.1, ne pas modifier. Le score du cadre, que compose `ScoreAffiche` : un nombre, ses
            // milliers séparés, ou un tiret tant qu'il n'est pas reçu.
            { "scoreInconnu", "—" },
            { "scorePoints", "{0}\u00A0pts" },

            // Le même score, dit par le lecteur d'écran, « 124 hexagones, 12 400 points » (spec UX §7.1), accordé comme
            // les unités du temps. `scoreLuInconnu` n'est pas dans la spec (issue #214, décision 19).
            { "scoreLu", "{0}, {1}" },
            { "scoreLuTuile", "{0} hexagone" },
            { "scoreLuTuiles", "{0} hexagones" },
            { "scoreLuPoint", "{0} point" },
            { "scoreLuPoints", "{0} points" },
            { "scoreLuInconnu", "Score pas encore reçu" },

            // Cité — spec UX §8, ne pas modifier. Titre des Paramètres, dans la bande verte de la feuille (§2.5) ;
            // nom, au lecteur d'écran, de l'icône de l'Accueil qui les ouvre (§5).
            { "parametresTitre", "Paramètres" },

            // Cité — spec UX §8 et §8.1, ne pas modifier. Ligne des Paramètres : ouvre les réglages Android de
            // l'application.
            { "parametresPermissions", "Permissions" },

            // Cité — spec UX §8, ne pas modifier. Ligne des Paramètres : ouvre un e-mail à `contactAdresse`, dont
            // elle est aussi l'objet.
            { "parametresSignaler", "Signaler un joueur" },

            // L'adresse où le joueur écrit (#223, décision 8) ; ne se traduit pas.
            { "contactAdresse", "arpendo.game@gmail.com" },

            // Retenu par le mainteneur le 31 décembre 2026 (#191, décision 2) : la spec UX §8 n'a pas de texte.
            // Sous `parametresSignaler`, sur un téléphone sans application d'e-mail : {0}, `contactAdresse`.
            { "parametresSansEmail", "Écris à {0}." },

            // Cité — spec UX §8, ne pas modifier. La suppression du compte : au Menu, l'action, qui se fait dans
            // l'application ; en partie, le lien vers la page web, qui au Menu porte le second nom.
            { "parametresSupprimer", "Supprimer mon compte" },
            { "parametresSupprimerDepuisLeWeb", "Supprimer mon compte depuis le web" },

            // Cité — spec UX §8, ne pas modifier. Action des Paramètres, au Menu seulement.
            { "parametresDeconnexion", "Se déconnecter de Google" },

            // Retenu le 31 décembre 2026 (#191, décision 5), sur le modèle de `connexionEchec` : la spec UX §8 n'a
            // pas de texte. Sous `parametresDeconnexion`, quand le téléphone n'a pas su effacer la session.
            { "parametresDeconnexionEchec", "La déconnexion a échoué. Réessaie." },

            // Cité — spec UX §8, ne pas modifier. Sous la dernière ligne des Paramètres : {0}, la version de
            // l'application.
            { "parametresVersion", "Version {0}" },

            // Cité — spec UX §8.3, ne pas modifier. La confirmation de la suppression du compte : son titre, son
            // corps, ses quatre conséquences, et son action, qui porte un trait d'union conditionnel : à 200 %, sur un
            // écran large, son dernier mot ne tient pas sur une ligne du bouton.
            { "supprimerTitre", "Supprimer ton compte\u00A0?" },
            { "supprimerCorps", "Ton compte est effacé immédiatement." },
            { "supprimerPseudo", "Ton pseudo devient «\u00A0Joueur supprimé\u00A0» dans les classements." },
            { "supprimerCouleur", "Ta couleur est libérée." },
            { "supprimerHexagones", "Tes hexagones redeviennent libres." },
            { "supprimerReattribution", "Ton pseudo ne sera jamais réattribué." },
            { "supprimerAction", "Supprimer définitive\u00ADment" },

            // Cité — spec UX §8.3, ne pas modifier. Consigne du champ de cette confirmation : {0}, le mot à écrire,
            // en gras dans la spec ; puis ce mot, que compare `MotAConfirmer`.
            { "supprimerConsigne", "Écris {0} pour confirmer" },
            { "supprimerMot", "supprimer" },

            // Cité — spec UX §2.6, ne pas modifier. Toute confirmation : le bouton qui la ferme sans rien faire, puis
            // son échec hors ligne ; l'autre échec est `attenteServeurInjoignable`.
            { "annuler", "Annuler" },
            { "confirmationPasDeReseau", "Pas de réseau." },

            // Cité — spec UX §8.3, ne pas modifier. Écran Connexion, à la place de l'accroche, après la suppression
            // du compte.
            { "compteSupprime", "Ton compte a été supprimé." },
        });

        /// <summary>Un texte accordé à un nombre : celui de la clé, au singulier, ou de la même suivie d'un « s », à partir
        /// de 2.</summary>
        /// <param name="textes">Une table, <see cref="Fr"/> par exemple.</param>
        /// <param name="cle">La clé du singulier.</param>
        /// <param name="nombre">Le nombre.</param>
        /// <returns>Le texte, son paramètre encore à composer.</returns>
        public static string Accorder(IReadOnlyDictionary<string, string> textes, string cle, long nombre) =>
            textes[nombre > 1 ? cle + "s" : cle];
    }
}
