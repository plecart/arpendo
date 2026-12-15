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
        /// La table <c>fr</c>, seule langue livrée (spec UX §0) : 17 textes, sans pluriel. Deux ont
        /// des paramètres, que <see cref="string.Format(string, object[])"/> compose :
        /// <c>pseudoHorsDuJeu</c> et <c>pseudoCompteur</c>. Une langue de plus serait une table de
        /// plus, aux mêmes clés.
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

            // Cité — spec UX §2.1, ne pas modifier. Écran d'attente du démarrage, serveur
            // injoignable — à l'étape 3 de la séquence (UX §2.1) comme à l'échec de la lecture de
            // /version (`ControleDeVersion`) —, avec le bouton « Réessayer » ; jamais le Menu.
            { "attenteServeurInjoignable", "Le serveur ne répond pas." },

            // Écran d'attente (UX §2.1) : relance le contrôle de version.
            { "attenteActionReessayer", "Réessayer" },

            // Bandeau, priorité 6 de la table UX §2.4 : le téléphone n'a aucune interface réseau
            // active, coupure de moins de 5 min. Sans action.
            { "bandeauPasDeReseau", "Pas de réseau. La reprise est automatique." },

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

            // Hypothèse de la relecture de la PR #181, en attente du mainteneur : la spec UX §4.1 n'a
            // pas de texte pour un élément fautif sans glyphe (`VerdictDuPseudo.ElementFautifVisible`
            // faux), qui laisserait un blanc dans `pseudoHorsDuJeu`. S'affiche comme lui.
            { "pseudoEspace", "Pas d'espace dans un pseudo." },

            // Cité — spec UX §4.1, ne pas modifier. Format invalide, moins de 3 caractères.
            // S'affiche comme `pseudoHorsDuJeu`.
            { "pseudoTropCourt", "Il faut au moins 3 caractères." },

            // Compteur sous le champ du pseudo, « 7 / 16 » dans la spec UX §4.1 : {0}, le nombre de
            // caractères saisis ; {1}, le maximum (`Pseudo.LongueurMaximale`).
            { "pseudoCompteur", "{0} / {1}" },

            // Cité — spec UX §5.2, ne pas modifier. Intitulé du bloc « Rejoindre une partie » de
            // l'Accueil, et libellé TalkBack du champ du code de partie.
            { "rejoindreTitre", "Rejoindre une partie" },

            // Cité — spec UX §5.2, ne pas modifier. Message du champ du code de partie, vide ;
            // indication TalkBack du champ.
            { "codeAide", "Saisis le code à 6 caractères." },
        });
    }
}
