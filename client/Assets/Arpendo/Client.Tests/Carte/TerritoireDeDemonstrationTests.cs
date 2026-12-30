using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Carte;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Partie;
using NUnit.Framework;

namespace Arpendo.Client.Tests.Carte
{
    /// <summary>Ce que le territoire de démonstration doit montrer à l'arrêt visuel de #215.</summary>
    public class TerritoireDeDemonstrationTests
    {
        const int Ocre = 3, VertPomme = 4, Moi = TerritoireDeDemonstration.Moi, Prune = 9, Magenta = 10;

        static readonly Dictionary<ulong, TuileDessinee> Dessinees = Dessiner();

        static Dictionary<ulong, TuileDessinee> Dessiner()
        {
            var territoires = new Territoires();
            var paquets = territoires.Remplacer(Moi, TerritoireDeDemonstration.Depart);
            return paquets.SelectMany(paquet => territoires.Paquet(paquet).Tuiles).ToDictionary(tuile => tuile.Tuile);
        }

        static IEnumerable<TuileDessinee> Voisines(ulong tuile) =>
            GrilleH3.Voisines(tuile).Where(Dessinees.ContainsKey).Select(voisine => Dessinees[voisine]);

        [Test]
        public void Il_montre_les_dix_couleurs_et_une_tuile_sans_couleur()
        {
            var couleurs = Dessinees.Values.Where(tuile => !tuile.APrendre).Select(tuile => tuile.ColorId).Distinct();

            Assert.That(couleurs, Is.EquivalentTo(Enumerable.Range(1, PaletteDesJoueurs.Hexadecimales.Count).Select(couleur => (int?)couleur).Append(null)));
        }

        [TestCase(Prune, Magenta)]
        [TestCase(Ocre, VertPomme)]
        public void Les_couleurs_proches_se_touchent(int couleur, int autre)
        {
            Assert.That(Dessinees.Values.Any(tuile => tuile.ColorId == couleur && Voisines(tuile.Tuile).Any(voisine => voisine.ColorId == autre)));
        }

        [Test]
        public void Deux_tuiles_a_prendre_se_touchent()
        {
            Assert.That(Dessinees.Values.Any(tuile => tuile.APrendre && Voisines(tuile.Tuile).Any(voisine => voisine.APrendre)));
        }

        [Test]
        public void Les_captures_partent_d_une_tuile_a_prendre_d_une_tuile_d_un_autre_et_du_coeur_de_mon_territoire()
        {
            Assert.That(Dessinees[TerritoireDeDemonstration.APrendre].APrendre);
            Assert.That(Dessinees[TerritoireDeDemonstration.AUnAutre].ColorId, Is.Not.Null.And.Not.EqualTo(Moi));
            Assert.That(Voisines(TerritoireDeDemonstration.AUnAutre).Any(voisine => voisine.ColorId == Moi), "elle touche mon territoire");
            Assert.That(Voisines(TerritoireDeDemonstration.AuCoeur).Count(voisine => voisine.ColorId == Moi), Is.EqualTo(6));
        }
    }
}
