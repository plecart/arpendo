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
        /// La table <c>fr</c>, seule langue livrée (spec UX §0) : 40 textes, sans pluriel. Cinq ont
        /// des paramètres, que <see cref="string.Format(string, object[])"/> compose :
        /// <c>pseudoHorsDuJeu</c>, <c>pseudoCompteur</c>, <c>pseudoPris</c>, <c>pseudoDisponible</c> et
        /// <c>pseudoConfirmationCorps</c>. Une langue de plus serait une table de plus, aux mêmes clés.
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
            // Le nom — ne se traduit jamais. Le logotype le compose en Roboto w500, hauteur de
            // capitale 24 dp (UX §4, amendement du 3 septembre 2026) ; il est dans la table parce
            // qu'aucun texte n'est écrit en dur dans l'interface (ADR client-07).
            { "marqueNom", "Arpendo" },

            // Cité — cadrage §1, ne pas modifier. Accroche du bloc marque (signe, nom, accroche),
            // sous le logotype : écran d'attente (UX §2.1), Connexion (UX §4), Accueil (UX §5).
            { "marqueAccroche", "prends du terrain" },

            // Cité — spec UX §2.1 et §4, ne pas modifier. Écran d'attente du démarrage, serveur
            // injoignable à n'importe quelle étape de la séquence, avec le bouton « Réessayer » ;
            // jamais le Menu. Et message en ligne de l'écran Connexion, au-dessus de son bouton.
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

            // Cité — spec UX §4, ne pas modifier. Message en ligne au-dessus du bouton de connexion :
            // tout échec autre que l'annulation, le réseau, le compte banni et le serveur ou Google
            // injoignable.
            { "connexionEchec", "La connexion a échoué. Réessaie." },

            // Cité — spec UX §4, ne pas modifier. Lien juridique sous le bouton de connexion.
            { "connexionLienConfidentialite", "Politique de confidentialité" },

            // Cité — spec UX §4, ne pas modifier. Lien juridique sous le bouton de connexion, après
            // `connexionLienConfidentialite`.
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

            // Compteur sous le champ du pseudo, « 7 / 16 » dans la spec UX §4.1 : {0}, le nombre de
            // caractères saisis ; {1}, le maximum (`Pseudo.LongueurMaximale`).
            { "pseudoCompteur", "{0} / {1}" },

            // Cité — spec UX §4.1, ne pas modifier. Sous-titre de l'écran du choix du pseudo.
            { "pseudoSousTitre", "Il sera visible par les autres joueurs." },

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
            // dans `pseudoPris`.
            { "pseudoDisponible", "{0} est disponible." },

            // Cité — spec UX §4.1, ne pas modifier. Message du champ quand un pseudo bien formé attend
            // le réseau pour être vérifié.
            { "pseudoHorsLigne", "Ton pseudo sera vérifié au retour du réseau." },

            // Cité — spec UX §4.1, ne pas modifier. Bouton de l'écran du choix du pseudo : ouvre la
            // boîte de confirmation.
            { "pseudoContinuer", "Continuer" },

            // Cité — spec UX §4.1, ne pas modifier. Titre de la boîte de confirmation du pseudo.
            { "pseudoConfirmationTitre", "Ce pseudo sera définitif" },

            // Cité — spec UX §4.1, ne pas modifier. Corps de la boîte de confirmation : {0}, comme dans
            // `pseudoPris`.
            { "pseudoConfirmationCorps", "Tu ne pourras plus changer {0}. Vérifie l'orthographe." },

            // Cité — spec UX §4.1, ne pas modifier. Action de la boîte de confirmation : enregistre le
            // pseudo.
            { "pseudoConfirmationAction", "Garder ce pseudo" },

            // Cité — spec UX §4.1, ne pas modifier. Annuler, dans la boîte de confirmation : la ferme,
            // la saisie gardée.
            { "pseudoConfirmationAnnuler", "Modifier" },

            // Cité — spec UX §5.2, ne pas modifier. Intitulé du bloc « Rejoindre une partie » de
            // l'Accueil, et libellé TalkBack du champ du code de partie.
            { "rejoindreTitre", "Rejoindre une partie" },

            // Cité — spec UX §5.2, ne pas modifier. Message du champ du code de partie, vide ;
            // indication TalkBack du champ.
            { "codeAide", "Saisis le code à 6 caractères." },

            // Cité — spec UX §7.0, ne pas modifier. Les trois liens de l'attribution, que Mapbox exige
            // sur toute carte de son SDK : ses propres termes, le dernier en anglais, ne se traduisent
            // pas.
            { "attributionMapbox", "© Mapbox" },
            { "attributionOpenStreetMap", "© OpenStreetMap" },
            { "attributionAmeliorer", "Improve this map" },
        });
    }
}
