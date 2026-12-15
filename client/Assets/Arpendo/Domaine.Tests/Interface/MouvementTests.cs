using Arpendo.Domaine.Interface;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Interface
{
    /// <summary>
    /// Les constantes de mouvement, contre les valeurs de la spec UX §1.6 écrites en littéraux.
    /// Ce fichier tourne par <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de
    /// NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class MouvementTests
    {
        // Une constante se désigne par son nom, pas par sa valeur : NUnit nomme un cas d'après
        // ses arguments, et un cas qui porterait la valeur changerait de nom avec elle.
        static int Duree(string constante) => (int)typeof(Mouvement).GetField(constante).GetValue(null);

        [TestCase(nameof(Mouvement.PressEntreeMs), 120)]
        [TestCase(nameof(Mouvement.PressSortieMs), 90)]
        [TestCase(nameof(Mouvement.FastMs), 120)]
        [TestCase(nameof(Mouvement.BaseEntreeMs), 240)]
        [TestCase(nameof(Mouvement.BaseSortieMs), 180)]
        [TestCase(nameof(Mouvement.MapMs), 300)]
        [TestCase(nameof(Mouvement.CameraMs), 600)]
        public void Chaque_duree_est_celle_de_la_spec(string constante, int millisecondes)
        {
            Assert.That(Duree(constante), Is.EqualTo(millisecondes));
        }

        [TestCase(nameof(Mouvement.PressEntreeMs), nameof(Mouvement.PressSortieMs))]
        [TestCase(nameof(Mouvement.BaseEntreeMs), nameof(Mouvement.BaseSortieMs))]
        public void La_sortie_dure_75_pour_cent_de_l_entree(string entree, string sortie)
        {
            Assert.That(4 * Duree(sortie), Is.EqualTo(3 * Duree(entree)));
        }

        [Test]
        public void L_appui_reduit_la_cible_a_98_pour_cent()
        {
            Assert.That(Mouvement.EchelleDAppui, Is.EqualTo(0.98f));
        }

        [Test]
        public void La_profondeur_d_appui_ne_depasse_pas_1_dp()
        {
            Assert.That(Mouvement.ProfondeurDAppuiMaxDp, Is.EqualTo(1));
        }
    }
}
