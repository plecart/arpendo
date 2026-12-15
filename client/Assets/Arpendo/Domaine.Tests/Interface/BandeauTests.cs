using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Domaine.Interface;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Interface
{
    /// <summary>
    /// Les priorités du bandeau. Ses cas viennent d'<c>entree_bandeau_test.dart</c> et de
    /// <c>lignes_test.dart</c>, dans le socle Flutter (ADR client-07, « Bandeau »), repris contre la
    /// table actuelle de la spec UX §2.4. Le contenu des entrées — sévérité, actions, délai — n'est
    /// pas comparé à la spec : sa fidélité se relit (PRD #4, « Décisions de test ») ; seules les
    /// règles qui le bornent sont testées. Ce fichier tourne par <c>dotnet test</c> et en EditMode :
    /// il s'en tient au sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class BandeauTests
    {
        static ConditionDuBandeau Gagnante(params ConditionDuBandeau[] actives) => Bandeau.Resoudre(actives).Condition;

        // Les rangs 12, 5 et 9 du cas Dart, lus sur la table actuelle. Puis l'autre cas Dart : le
        // réseau absent, rang 5 alors et 6 aujourd'hui, contre le rang 12, qui portait la mise à jour
        // recommandée, sortie du MVP (spec UX §11.2), et porte aujourd'hui les notifications refusées.
        [TestCase(new[] { ConditionDuBandeau.NotificationsRefusees, ConditionDuBandeau.ServeurInjoignable, ConditionDuBandeau.VolSousVerrou }, ConditionDuBandeau.ServeurInjoignable)]
        [TestCase(new[] { ConditionDuBandeau.NotificationsRefusees, ConditionDuBandeau.PasDeReseau }, ConditionDuBandeau.PasDeReseau)]
        public void Plusieurs_conditions_vraies_seule_la_plus_prioritaire_est_rendue(ConditionDuBandeau[] actives, ConditionDuBandeau gagnante)
        {
            Assert.That(Gagnante(actives), Is.EqualTo(gagnante));
        }

        [Test]
        public void Aucune_condition_vraie_aucun_bandeau()
        {
            Assert.That(Bandeau.Resoudre(new ConditionDuBandeau[0]), Is.Null);
        }

        // L'ordre des 13 entrées, par paires voisines : chacune bat la suivante, donnée avant ou
        // après elle. Le couple 1/2 fait exception : la 1 bat donc la 3, et la 2 la 3.
        [TestCase(ConditionDuBandeau.LocalisationRefusee, ConditionDuBandeau.PermissionRetireeEnPartie)]
        [TestCase(ConditionDuBandeau.LocalisationRefuseeApresDeuxRefus, ConditionDuBandeau.PermissionRetireeEnPartie)]
        [TestCase(ConditionDuBandeau.PermissionRetireeEnPartie, ConditionDuBandeau.SessionPerdueEnPartie)]
        [TestCase(ConditionDuBandeau.SessionPerdueEnPartie, ConditionDuBandeau.ServeurInjoignable)]
        [TestCase(ConditionDuBandeau.ServeurInjoignable, ConditionDuBandeau.PasDeReseau)]
        [TestCase(ConditionDuBandeau.PasDeReseau, ConditionDuBandeau.CoupureDeCinqMinutesOuPlus)]
        [TestCase(ConditionDuBandeau.CoupureDeCinqMinutesOuPlus, ConditionDuBandeau.VitesseAuDessusDuPlafond)]
        [TestCase(ConditionDuBandeau.VitesseAuDessusDuPlafond, ConditionDuBandeau.VolSousVerrou)]
        [TestCase(ConditionDuBandeau.VolSousVerrou, ConditionDuBandeau.ConnexionInstable)]
        [TestCase(ConditionDuBandeau.ConnexionInstable, ConditionDuBandeau.ArrierePlanRefuse)]
        [TestCase(ConditionDuBandeau.ArrierePlanRefuse, ConditionDuBandeau.NotificationsRefusees)]
        [TestCase(ConditionDuBandeau.NotificationsRefusees, ConditionDuBandeau.CapturesPerdues)]
        public void Chaque_entree_bat_la_suivante(ConditionDuBandeau prioritaire, ConditionDuBandeau suivante)
        {
            Assert.That(Gagnante(prioritaire, suivante), Is.EqualTo(prioritaire));
            Assert.That(Gagnante(suivante, prioritaire), Is.EqualTo(prioritaire));
        }

        // Le couple 1/2, seule exception écrite à la priorité (spec UX §2.4, « Notes de
        // comportement ») : la condition 2 précise la 1, et son texte doit paraître après le second
        // refus.
        [Test]
        public void Les_conditions_1_et_2_vraies_ensemble_rendent_l_entree_2()
        {
            var deuxiemeRefus = ConditionDuBandeau.LocalisationRefuseeApresDeuxRefus;

            Assert.That(Gagnante(ConditionDuBandeau.LocalisationRefusee, deuxiemeRefus), Is.EqualTo(deuxiemeRefus));
            Assert.That(Gagnante(deuxiemeRefus, ConditionDuBandeau.LocalisationRefusee), Is.EqualTo(deuxiemeRefus));
        }

        // Une entrée retirée fait rougir ce compte avec d'autres cas ; une entrée ajoutée sans sa
        // paire, avec sa condition, ne fait rougir que lui.
        [Test]
        public void La_table_compte_13_entrees()
        {
            Assert.That(Bandeau.Entrees.Count, Is.EqualTo(13));
        }

        // Une condition n'a qu'une entrée, à un seul rang, celui de la condition : la table n'en
        // double ni n'en oublie aucune. Le rang tient aussi l'ordre du couple 1/2, que la résolution
        // ne montre plus.
        [Test]
        public void Chaque_condition_a_une_seule_entree_a_son_rang()
        {
            Assert.That(Bandeau.Entrees.Select(entree => entree.Condition), Is.EqualTo(Enum.GetValues(typeof(ConditionDuBandeau))));
        }

        // L'anatomie du bandeau : de zéro à deux boutons texte (spec UX §2.4, « Paramètres du
        // composant »).
        [Test]
        public void Aucune_entree_ne_porte_plus_de_deux_actions()
        {
            Assert.That(Bandeau.Entrees.Select(entree => entree.Actions.Count), Has.All.LessThanOrEqualTo(2));
        }

        // Le bandeau qui disparaît seul n'a pas d'action possible (spec UX §2.4, « Notes de
        // comportement », priorité 13).
        [Test]
        public void Une_entree_qui_disparait_seule_n_a_aucune_action()
        {
            var ephemeres = Bandeau.Entrees.Where(entree => entree.DisparitionSeuleMs != null).ToList();

            Assert.That(ephemeres, Is.Not.Empty, "une table sans entrée qui disparaît seule ne prouverait rien");
            Assert.That(ephemeres.Select(entree => entree.Actions.Count), Has.All.EqualTo(0));
        }

        // La table est partagée par tout le client : ni elle ni les actions d'une entrée ne
        // s'écrivent après un transtypage. Chaque écriture remet la valeur déjà en place, pour
        // qu'une table encore modifiable ne fausse pas les autres cas en rougissant ici.
        [Test]
        public void La_table_refuse_l_ecriture_meme_apres_un_transtypage()
        {
            var entrees = (IList<EntreeDuBandeau>)Bandeau.Entrees;
            var avecActions = Bandeau.Entrees.Where(entree => entree.Actions.Count > 0).ToList();

            Assert.That(avecActions, Is.Not.Empty, "une table sans action ne prouverait rien");
            Assert.Throws<NotSupportedException>(() => entrees[0] = entrees[0]);
            foreach (var entree in avecActions)
            {
                var actions = (IList<ActionDuBandeau>)entree.Actions;
                Assert.Throws<NotSupportedException>(() => actions[0] = actions[0]);
            }
        }
    }
}
