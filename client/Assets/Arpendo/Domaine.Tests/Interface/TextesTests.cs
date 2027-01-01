using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Interface
{
    /// <summary>
    /// La table des textes <c>fr</c>. Ses 9 premières valeurs sont celles d'<c>app_fr.arb</c>,
    /// l'ARB du socle Flutter, recopiées en littéraux (ADR client-07, « Les 9 textes ») : l'ARB est
    /// parti avec le socle, lisible dans l'historique git, et ce fichier reste la trace de chaque
    /// valeur. Les suivantes sont celles de la spec UX, §2.4, §2.6, §3.1, §4, §4.1, §5 à §6, §7.0 à §7.2, §8 et §8.3,
    /// mot pour mot, leurs paramètres à la place des exemples de la spec — sauf <c>pseudoEspace</c>, retenu par le
    /// mainteneur, <c>contactAdresse</c>, <c>parametresSansEmail</c> et <c>parametresDeconnexionEchec</c>, par l'issue
    /// #191 (décisions 2 et 5), <c>scoreLuInconnu</c>, une hypothèse (issue #214, décision 19), ce que la spec ne donne
    /// qu'en exemple : les durées parlées, les mois, « 1er » et la lecture du temps restant, et ce qu'elle ne montre
    /// pas : <c>codeAide</c>, <c>dureeTitre</c> et <c>codeColler</c>. Il tourne par <c>dotnet test</c> et en EditMode :
    /// il s'en tient au sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class TextesTests
    {
        [TestCase("marqueNom", "Arpendo")]
        [TestCase("marqueAccroche", "prends du terrain")]
        [TestCase("attenteServeurInjoignable", "Le serveur ne répond pas.")]
        [TestCase("attenteActionReessayer", "Réessayer")]
        [TestCase("bandeauPasDeReseau", "Pas de réseau. La reprise est automatique.")]
        [TestCase("bandeauMiseAJourDisponible", "Une nouvelle version est disponible.")]
        [TestCase("miseAJourTitre", "Mise à jour nécessaire")]
        [TestCase("miseAJourCorps", "Cette version d'Arpendo n'est plus compatible avec le serveur. Installe la dernière version pour continuer à jouer.")]
        [TestCase("miseAJourAction", "Mettre à jour")]
        [TestCase("pseudoTitre", "Choisis ton pseudo")]
        [TestCase("pseudoAide", "3 à 16 caractères, lettres, chiffres, tiret et souligné.")]
        [TestCase("pseudoHorsDuJeu", "Pas de {0} dans un pseudo.")]
        [TestCase("pseudoEspace", "Pas d'espace dans un pseudo.")]
        [TestCase("pseudoTropCourt", "Il faut au moins 3 caractères.")]
        [TestCase("pseudoDefinitif", "Définitif")]
        [TestCase("pseudoVerification", "Vérification…")]
        [TestCase("pseudoRefuse", "Ce pseudo n'est pas autorisé.")]
        [TestCase("pseudoPris", "{0} est déjà pris.")]
        [TestCase("pseudoDisponible", "{0} est disponible")]
        [TestCase("pseudoHorsLigne", "Ton pseudo sera vérifié au retour du réseau.")]
        [TestCase("pseudoContinuer", "Continuer")]
        [TestCase("rejoindreTitre", "Rejoindre une partie")]
        [TestCase("codeAide", "Saisis le code à 6 caractères.")]
        [TestCase("creerTitre", "Créer ta partie")]
        [TestCase("creerAction", "Créer la partie")]
        [TestCase("dureeTitre", "Durée de la partie")]
        [TestCase("duree1800", "30 min")]
        [TestCase("duree3600", "1 h")]
        [TestCase("duree7200", "2 h")]
        [TestCase("duree14400", "4 h")]
        [TestCase("duree86400", "24 h")]
        [TestCase("duree172800", "48 h")]
        [TestCase("duree604800", "1 semaine")]
        [TestCase("duree2592000", "1 mois")]
        [TestCase("dureeParlee1800", "30 minutes")]
        [TestCase("dureeParlee3600", "1 heure")]
        [TestCase("dureeParlee7200", "2 heures")]
        [TestCase("dureeParlee14400", "4 heures")]
        [TestCase("dureeParlee86400", "24 heures")]
        [TestCase("dureeParlee172800", "48 heures")]
        [TestCase("dureeParlee604800", "1 semaine")]
        [TestCase("dureeParlee2592000", "1 mois")]
        [TestCase("finAujourdHui", "fin aujourd'hui, {0}\u00A0h\u00A0{1}")]
        [TestCase("finDemain", "fin demain, {0}\u00A0h\u00A0{1}")]
        [TestCase("finLe", "fin le {2}\u00A0{3}, {0}\u00A0h\u00A0{1}")]
        [TestCase("jourPremier", "1er")]
        [TestCase("mois1", "janvier")]
        [TestCase("mois2", "février")]
        [TestCase("mois3", "mars")]
        [TestCase("mois4", "avril")]
        [TestCase("mois5", "mai")]
        [TestCase("mois6", "juin")]
        [TestCase("mois7", "juillet")]
        [TestCase("mois8", "août")]
        [TestCase("mois9", "septembre")]
        [TestCase("mois10", "octobre")]
        [TestCase("mois11", "novembre")]
        [TestCase("mois12", "décembre")]
        [TestCase("creerHorsLigne", "Pas de réseau. La partie n'est pas créée.")]
        [TestCase("rejoindreAction", "Rejoindre")]
        [TestCase("codeColler", "Coller")]
        [TestCase("codeInconnu", "Ce code n'existe pas.")]
        [TestCase("codePartieTerminee", "Cette partie est terminée.")]
        [TestCase("codePartieComplete", "Cette partie a déjà 10 joueurs.")]
        [TestCase("codeDejaEnPartie", "Tu es déjà dans une partie.")]
        [TestCase("codeHorsLigne", "Pas de réseau. Le code n'est pas vérifié.")]
        [TestCase("couleurTitre", "Choisis ta couleur")]
        [TestCase("couleurSuivant", "Suivant")]
        [TestCase("jouer", "Jouer")]
        [TestCase("couleurVientDEtrePrise", "Cette couleur vient d'être prise. Choisis-en une autre.")]
        [TestCase("couleursErreur", "Les couleurs disponibles ne sont pas arrivées.")]
        [TestCase("couleur1", "rouge clair")]
        [TestCase("couleur2", "brique")]
        [TestCase("couleur3", "ocre")]
        [TestCase("couleur4", "vert pomme")]
        [TestCase("couleur5", "émeraude")]
        [TestCase("couleur6", "cyan")]
        [TestCase("couleur7", "bleu")]
        [TestCase("couleur8", "lilas")]
        [TestCase("couleur9", "prune")]
        [TestCase("couleur10", "magenta")]
        [TestCase("couleurPrise", "prise")]
        [TestCase("avertissementTitre", "Lève la tête")]
        [TestCase("avertissementVolant", "Jamais au volant")]
        [TestCase("avertissementLieuPrive", "Jamais dans un lieu privé")]
        [TestCase("avertissementLien", "Conditions d'utilisation")]
        [TestCase("bandeauSessionPerdue", "Capture interrompue : reconnecte-toi.")]
        [TestCase("bandeauSessionRemplacee", "Ton compte est connecté sur un autre téléphone.")]
        [TestCase("bandeauSeConnecter", "Se connecter")]
        [TestCase("connexionAction", "Se connecter avec Google")]
        [TestCase("connexionAcceptation", "En te connectant, tu acceptes les conditions d'utilisation.")]
        [TestCase("connexionLienConfidentialite", "Confidentialité")]
        [TestCase("connexionLienCgu", "CGU")]
        [TestCase("compteBanniMessage", "Ce compte ne peut plus accéder au jeu.")]
        [TestCase("compteBanniActionFermer", "Fermer")]
        [TestCase("connexionEchec", "La connexion a échoué. Réessaie.")]
        [TestCase("bandeauServeurInjoignable", "Le serveur ne répond pas. Garde l'application ouverte, la reprise est automatique.")]
        [TestCase("attributionMapbox", "© Mapbox")]
        [TestCase("attributionOpenStreetMap", "© OpenStreetMap")]
        [TestCase("attributionAmeliorer", "Improve this map")]
        [TestCase("recentrer", "Recentrer")]
        [TestCase("tempsJours", "{0}\u00A0j")]
        [TestCase("tempsJoursEtHeures", "{0}\u00A0j\u00A0{1:00}\u00A0h")]
        [TestCase("tempsHeures", "{0}\u00A0h")]
        [TestCase("tempsHeuresEtMinutes", "{0}\u00A0h\u00A0{1:00}")]
        [TestCase("tempsMinutes", "{0}\u00A0min")]
        [TestCase("tempsMinutesEtSecondes", "{0:00}:{1:00}")]
        [TestCase("tempsEcoule", "Terminée")]
        [TestCase("tempsLu", "Temps restant : {0}")]
        [TestCase("tempsLuEt", "{0} et {1}")]
        [TestCase("tempsLuJour", "{0} jour")]
        [TestCase("tempsLuJours", "{0} jours")]
        [TestCase("tempsLuHeure", "{0} heure")]
        [TestCase("tempsLuHeures", "{0} heures")]
        [TestCase("tempsLuMinute", "{0} minute")]
        [TestCase("tempsLuMinutes", "{0} minutes")]
        [TestCase("tempsLuSeconde", "{0} seconde")]
        [TestCase("tempsLuSecondes", "{0} secondes")]
        [TestCase("scoreInconnu", "—")]
        [TestCase("scorePoints", "{0}\u00A0pts")]
        [TestCase("scoreLu", "{0}, {1}")]
        [TestCase("scoreLuTuile", "{0} hexagone")]
        [TestCase("scoreLuTuiles", "{0} hexagones")]
        [TestCase("scoreLuPoint", "{0} point")]
        [TestCase("scoreLuPoints", "{0} points")]
        [TestCase("scoreLuInconnu", "Score pas encore reçu")]
        [TestCase("parametresTitre", "Paramètres")]
        [TestCase("parametresPermissions", "Permissions")]
        [TestCase("parametresSignaler", "Signaler un joueur")]
        [TestCase("contactAdresse", "arpendo.game@gmail.com")]
        [TestCase("parametresSansEmail", "Écris à {0}.")]
        [TestCase("parametresSupprimer", "Supprimer mon compte")]
        [TestCase("parametresSupprimerDepuisLeWeb", "Supprimer mon compte depuis le web")]
        [TestCase("parametresDeconnexion", "Se déconnecter de Google")]
        [TestCase("parametresDeconnexionEchec", "La déconnexion a échoué. Réessaie.")]
        [TestCase("parametresVersion", "Version {0}")]
        [TestCase("supprimerTitre", "Supprimer ton compte\u00A0?")]
        [TestCase("supprimerCorps", "Ton compte est effacé immédiatement.")]
        [TestCase("supprimerPseudo", "Ton pseudo devient «\u00A0Joueur supprimé\u00A0» dans les classements.")]
        [TestCase("supprimerCouleur", "Ta couleur est libérée.")]
        [TestCase("supprimerHexagones", "Tes hexagones redeviennent libres.")]
        [TestCase("supprimerReattribution", "Ton pseudo ne sera jamais réattribué.")]
        [TestCase("supprimerConsigne", "Écris {0} pour confirmer")]
        [TestCase("supprimerMot", "supprimer")]
        [TestCase("supprimerAction", "Supprimer définitive\u00ADment")]
        [TestCase("annuler", "Annuler")]
        [TestCase("confirmationPasDeReseau", "Pas de réseau.")]
        [TestCase("compteSupprime", "Ton compte a été supprimé.")]
        public void Chaque_cle_porte_son_texte(string cle, string texte)
        {
            Assert.That(Textes.Fr[cle], Is.EqualTo(texte));
        }

        // Une durée, un mois ou une couleur sans son texte lèverait à l'affichage.
        [Test]
        public void Chaque_duree_chaque_mois_et_chaque_couleur_a_son_texte()
        {
            var cles = DureeDePartie.Toutes.SelectMany(duree => new[] { "duree" + duree.Secondes, "dureeParlee" + duree.Secondes })
                .Concat(Enumerable.Range(1, 12).Select(mois => "mois" + mois))
                .Concat(Enumerable.Range(1, PaletteDesJoueurs.Hexadecimales.Count).Select(colorId => "couleur" + colorId));

            Assert.That(cles.Where(cle => !Textes.Fr.ContainsKey(cle)), Is.Empty);
        }

        // Une clé retirée de la table fait rougir son cas ci-dessus et ce compte ; une clé ajoutée
        // sans son cas ne se voit qu'ici.
        [Test]
        public void La_table_fr_compte_148_textes()
        {
            Assert.That(Textes.Fr.Count, Is.EqualTo(148));
        }

        // La table est partagée par tout le client : un transtypage ne doit pas suffire à l'écrire.
        // La valeur écrite est celle qui y est déjà, pour qu'une table encore modifiable ne fausse
        // pas les autres cas en rougissant ici.
        [Test]
        public void La_table_fr_refuse_l_ecriture_meme_apres_un_transtypage()
        {
            var table = (IDictionary<string, string>)Textes.Fr;

            Assert.Throws<NotSupportedException>(() => table["marqueNom"] = Textes.Fr["marqueNom"]);
        }
    }
}
