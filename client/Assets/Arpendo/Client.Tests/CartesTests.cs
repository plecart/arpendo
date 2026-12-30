using System;
using System.Collections.Generic;
using Arpendo.Domaine.Carte;
using NUnit.Framework;
using UnityEngine;

namespace Arpendo.Client.Tests
{
    /// <summary>
    /// Le choix de la carte (ADR client-03, décision 3), des deux côtés : la fabrique enregistrée
    /// par Arpendo.Carte, ou aucune quand le SDK manque.
    /// </summary>
    public class CartesTests
    {
        sealed class FausseCarte : ICarte
        {
            public Texture2D Logo => null;

            public void Afficher(CameraDeCarte camera, Func<string> jetonCourant, Action vibrer)
            {
            }

            public void RemplacerLesTuiles(int? maCouleur, IEnumerable<EtatDeTuile> ensemble)
            {
            }

            public void ChangerLesTuiles(IEnumerable<EtatDeTuile> changements)
            {
            }

            public void CapturerLaTuile(ulong tuile)
            {
            }
        }

        [Test]
        public void Avec_une_fabrique_enregistree_la_carte_est_celle_qu_elle_fabrique()
        {
            var fausse = new FausseCarte();
            Assert.That(Cartes.Choisir(() => fausse), Is.SameAs(fausse));
        }

        [Test]
        public void Sans_fabrique_enregistree_la_carte_est_CarteAbsente()
        {
            Assert.That(Cartes.Choisir(null), Is.InstanceOf<CarteAbsente>());
        }
    }
}
