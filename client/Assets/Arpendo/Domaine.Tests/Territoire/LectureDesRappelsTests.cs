using System;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Reseau;
using Arpendo.Domaine.Territoire;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Territoire
{
    /// <summary>
    /// La lecture des rappels de la capture, tels qu'<c>AndroidJavaProxy</c> les livre : leur nom et leurs
    /// arguments. Les noms sont écrits en littéraux, dans l'orthographe de <c>Pont.kt</c>. Ce fichier tourne
    /// par <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de NUnit 3.5 (ADR client-03,
    /// décision 2).
    /// </summary>
    public class LectureDesRappelsTests
    {
        const string Tuile = "8a1fb4662b17fff";

        static readonly LotApplique Lot = new LotApplique(5000, new Capture[0], false, 1, 100);

        // Le lot lu : l'instant et la réponse que la lecture a reçus.
        (long JusquaMs, string Reponse)? lu;

        // NUnit garde une instance par classe de tests.
        [SetUp]
        public void Preparer() => lu = null;

        EvenementDeLocalisation Lire(string rappel, params object[] arguments) => LectureDesRappels.Lire(rappel, arguments, (jusquaMs, reponse) =>
        {
            lu = (jusquaMs, reponse);
            return Lot;
        });

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void Une_position_porte_ses_sept_valeurs(bool immobile, bool simulee)
        {
            var position = (PositionRecue)Lire("position", 5000L, 48.5, 2.25, 12.5, Tuile, immobile, simulee);

            Assert.That((position.InstantMs, position.Point, position.MargeM, position.Tuile, position.Immobile, position.Simulee),
                Is.EqualTo((5000L, new PointDeCarte(48.5, 2.25), 12.5, Tuile, immobile, simulee)));
        }

        [Test]
        public void Un_lot_applique_est_celui_que_rend_la_lecture_de_sa_reponse()
        {
            Assert.That(Lire("lotApplique", 5000L, "{}"), Is.SameAs(Lot));
            Assert.That(lu, Is.EqualTo((5000L, "{}")));
        }

        [Test]
        public void Un_lot_abandonne_porte_le_dernier_instant_couvert()
        {
            Assert.That(((LotAbandonne)Lire("lotAbandonne", 5000L)).JusquaMs, Is.EqualTo(5000L));
        }

        [TestCase("Stable", null, EtatDuReseau.Stable, null)]
        [TestCase("Instable", "ErreurServeur", EtatDuReseau.Instable, IssueDEchange.ErreurServeur)]
        [TestCase("Coupe", "PasDeReseau", EtatDuReseau.Coupe, IssueDEchange.PasDeReseau)]
        public void Un_etat_du_reseau_porte_ce_qui_l_explique(string nom, string issue, EtatDuReseau etat, IssueDEchange? cause)
        {
            var envois = (EtatDesEnvois)Lire("etatReseau", nom, issue);

            Assert.That((envois.Etat, envois.Cause), Is.EqualTo((etat, cause)));
        }

        [Test]
        public void Une_perte_se_lit()
        {
            Assert.That(Lire("perte"), Is.InstanceOf<PositionsPerdues>());
        }

        [TestCase("Fin", RaisonDArret.Fin)]
        [TestCase("Session", RaisonDArret.Session)]
        [TestCase("MiseAJour", RaisonDArret.MiseAJour)]
        [TestCase("Autorisation", RaisonDArret.Autorisation)]
        public void Un_arret_porte_sa_raison(string nom, RaisonDArret raison)
        {
            Assert.That(((LocalisationArretee)Lire("captureArretee", nom)).Raison, Is.EqualTo(raison));
        }

        // Un nom qui n'est pas un rappel ; une signature qui n'est pas la sienne ; puis, champ par champ, une
        // valeur du bon type hors de ses valeurs.
        static readonly object[] Illisibles =
        {
            new object[] { "toString", new object[0] },
            new object[] { "Position", new object[] { 5000L, 48.5, 2.25, 12.5, Tuile, false, false } },
            new object[] { null, new object[0] },
            new object[] { "position", null },
            new object[] { "position", new object[] { 5000L, 48.5, 2.25, 12.5, Tuile, false } },
            new object[] { "position", new object[] { 5000L, 48.5f, 2.25, 12.5, Tuile, false, false } },
            new object[] { "position", new object[] { 5000L, double.NaN, 2.25, 12.5, Tuile, false, false } },
            new object[] { "position", new object[] { 5000L, 48.5, double.PositiveInfinity, 12.5, Tuile, false, false } },
            new object[] { "position", new object[] { 5000L, 48.5, 2.25, double.NaN, Tuile, false, false } },
            new object[] { "position", new object[] { 5000L, 48.5, 2.25, 12.5, null, false, false } },
            new object[] { "position", new object[] { 5000L, 48.5, 2.25, 12.5, "", false, false } },
            new object[] { "lotApplique", new object[] { 5000L } },
            new object[] { "lotApplique", new object[] { 5000L, null } },
            new object[] { "lotAbandonne", new object[] { 5000 } },
            new object[] { "etatReseau", new object[] { "Stable" } },
            new object[] { "etatReseau", new object[] { "Inconnu", "PasDeReseau" } },
            new object[] { "etatReseau", new object[] { "2", "PasDeReseau" } },
            new object[] { "etatReseau", new object[] { null, null } },
            new object[] { "etatReseau", new object[] { "Coupe", "Inconnue" } },
            new object[] { "etatReseau", new object[] { "Coupe", null } },
            new object[] { "etatReseau", new object[] { "Stable", "PasDeReseau" } },
            new object[] { "perte", new object[] { "de trop" } },
            new object[] { "captureArretee", new object[0] },
            new object[] { "captureArretee", new object[] { "Inconnue" } },
            new object[] { "captureArretee", new object[] { "0" } },
            new object[] { "captureArretee", new object[] { null } },
        };

        [TestCaseSource(nameof(Illisibles))]
        public void Un_rappel_illisible_s_ignore(string rappel, object[] arguments)
        {
            Assert.That(Lire(rappel, arguments), Is.Null);
            Assert.That(lu, Is.Null);
        }

        [Test]
        public void Un_lot_dont_la_reponse_ne_se_lit_pas_s_ignore()
        {
            Assert.That(LectureDesRappels.Lire("lotApplique", new object[] { 5000L, "[" }, (jusquaMs, reponse) => null), Is.Null);
        }

        // Une position au journal dirait où est le joueur.
        static readonly object[] Porteurs =
        {
            new PositionRecue(5000, new PointDeCarte(48.5, 2.25), 12.5, Tuile, false, false),
            new Capture(Tuile, DateTimeOffset.UnixEpoch),
            new LotApplique(5000, new[] { new Capture(Tuile, DateTimeOffset.UnixEpoch) }, false, 1, 100),
        };

        [TestCaseSource(nameof(Porteurs))]
        public void Le_texte_de_ce_qui_porte_une_position_ou_une_tuile_n_est_que_le_nom_de_sa_classe(object porteur)
        {
            Assert.That(porteur.ToString(), Is.EqualTo(porteur.GetType().FullName));
        }
    }
}
