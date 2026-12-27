using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>La feuille du parcours d'entrée en partie, mise en page (spec UX §5.3, §6).</summary>
    public class FeuilleDuParcoursTests : TestsDeRendu
    {
        readonly List<string> _ouvertes = new List<string>();
        FeuilleDuParcours _feuille;

        [SetUp]
        public void Poser()
        {
            _ouvertes.Clear();
            _feuille = new FeuilleDuParcours(Textes.Fr, "https://exemple.fr/cgu", _ouvertes.Add);
        }

        [UnityTest]
        public IEnumerator Le_lien_de_l_avertissement_ouvre_les_CGU_et_la_feuille_reste()
        {
            var demandes = 0;
            _feuille.FermetureDemandee += () => demandes++;
            _feuille.Montrer(Calques, FeuilleDEntree.Avertissement, annulable: false);
            yield return FinDeTransition();
            Doigt.Toucher(Calques.panel, Le("Lire les conditions d'utilisation").worldBound.center);
            Doigt.Toucher(Calques.panel, new Vector2(180f, 200f));
            yield return FinDeTransition();
            Assert.That(_ouvertes, Is.EqualTo(new[] { "https://exemple.fr/cgu" }));
            Assert.That((demandes, Calques[Calque.Feuille].childCount), Is.EqualTo((0, 1)), "le voile ne la ferme pas");
        }

        // Elle est pleine sans lui, et sa hauteur est fixe.
        [UnityTest]
        public IEnumerator Le_message_sous_entrer_laisse_en_vue_la_grille_et_le_bouton([Values(1f, 2f)] float police)
        {
            _feuille.Montrer(Calques, FeuilleDEntree.Couleur, annulable: true);
            _feuille.AfficherLaCouleur(EtatDeLaGrille.Prete, new int[0], 7, peutEntrer: true);
            yield return Regler(systeme => (systeme.EchelleDePolice, systeme.ZoneSure) = (police, new Rect(0f, 24f, 360f, 740f)));
            yield return FinDeTransition();
            _feuille.AfficherLaCouleur(EtatDeLaGrille.Prete, new int[0], 7, peutEntrer: true, messageDEntrer: Textes.Fr["attenteServeurInjoignable"]);
            yield return MiseEnPage();
            yield return MiseEnPage();

            var fenetre = Calques.Q<ScrollView>().contentViewport.worldBound;
            foreach (var pastille in Calques.Query(className: "pastille").ToList().Select(pastille => pastille.worldBound))
                Assert.That(pastille.yMin >= fenetre.yMin - 0.5f && pastille.yMax <= fenetre.yMax + 0.5f, Is.True, $"{pastille} sort de {fenetre}");
            var (bouton, message) = (Le("Entrer dans la partie").worldBound, Calques.Q(className: "action__message").worldBound);
            Assert.That(message.yMin, Is.EqualTo(bouton.yMax + 8f));
            Assert.That(message.yMax, Is.EqualTo(800f - 24f - 16f));
        }

        Bouton Le(string libelle) => Calques.Query<Bouton>().Where(bouton => bouton.Libelle == libelle).First();
    }
}
