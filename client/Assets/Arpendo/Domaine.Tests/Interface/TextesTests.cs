using System;
using System.Collections.Generic;
using Arpendo.Domaine.Interface;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Interface
{
    /// <summary>
    /// La table des textes <c>fr</c>. Ses 9 premières valeurs sont celles d'<c>app_fr.arb</c>,
    /// l'ARB du socle Flutter, recopiées en littéraux (ADR client-07, « Les 9 textes ») : l'ARB est
    /// parti avec le socle, lisible dans l'historique git, et ce fichier reste la trace de chaque
    /// valeur. Les suivantes sont celles de la spec UX, §2.4, §4, §4.1, §5.2 et §7.0, mot pour mot, leurs
    /// paramètres à la place des exemples de la spec — sauf <c>pseudoEspace</c>, retenu par le
    /// mainteneur. Il tourne par <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de
    /// NUnit 3.5 (ADR client-03, décision 2).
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
        [TestCase("pseudoCompteur", "{0} / {1}")]
        [TestCase("pseudoSousTitre", "Il sera visible par les autres joueurs.")]
        [TestCase("pseudoVerification", "Vérification…")]
        [TestCase("pseudoRefuse", "Ce pseudo n'est pas autorisé.")]
        [TestCase("pseudoPris", "{0} est déjà pris.")]
        [TestCase("pseudoDisponible", "{0} est disponible.")]
        [TestCase("pseudoHorsLigne", "Ton pseudo sera vérifié au retour du réseau.")]
        [TestCase("pseudoContinuer", "Continuer")]
        [TestCase("pseudoConfirmationTitre", "Ce pseudo sera définitif")]
        [TestCase("pseudoConfirmationCorps", "Tu ne pourras plus changer {0}. Vérifie l'orthographe.")]
        [TestCase("pseudoConfirmationAction", "Garder ce pseudo")]
        [TestCase("pseudoConfirmationAnnuler", "Modifier")]
        [TestCase("rejoindreTitre", "Rejoindre une partie")]
        [TestCase("codeAide", "Saisis le code à 6 caractères.")]
        [TestCase("bandeauSessionPerdue", "Capture interrompue : reconnecte-toi.")]
        [TestCase("bandeauSessionRemplacee", "Ton compte est connecté sur un autre téléphone.")]
        [TestCase("connexionAction", "Se connecter avec Google")]
        [TestCase("connexionLienConfidentialite", "Politique de confidentialité")]
        [TestCase("connexionLienCgu", "CGU")]
        [TestCase("compteBanniMessage", "Ce compte ne peut plus accéder au jeu.")]
        [TestCase("compteBanniActionFermer", "Fermer")]
        [TestCase("connexionEchec", "La connexion a échoué. Réessaie.")]
        [TestCase("bandeauServeurInjoignable", "Le serveur ne répond pas. Garde l'application ouverte, la reprise est automatique.")]
        [TestCase("attributionMapbox", "© Mapbox")]
        [TestCase("attributionOpenStreetMap", "© OpenStreetMap")]
        [TestCase("attributionAmeliorer", "Improve this map")]
        public void Chaque_cle_porte_son_texte(string cle, string texte)
        {
            Assert.That(Textes.Fr[cle], Is.EqualTo(texte));
        }

        // Une clé retirée de la table fait rougir son cas ci-dessus et ce compte ; une clé ajoutée
        // sans son cas ne se voit qu'ici.
        [Test]
        public void La_table_fr_compte_40_textes()
        {
            Assert.That(Textes.Fr.Count, Is.EqualTo(40));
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
