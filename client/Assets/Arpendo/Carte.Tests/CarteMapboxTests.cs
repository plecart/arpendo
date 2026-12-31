using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Arpendo.Client;
using Arpendo.Client.Carte;
using Mapbox.BaseModule.Unity;
using Mapbox.BaseModule.Utilities;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Arpendo.Carte.Tests
{
    /// <summary>
    /// La carte du SDK, en Play Mode, SDK présent (ADR client-03, décision 3).
    /// </summary>
    public class CarteMapboxTests
    {
        // Les erreurs que le SDK 3.2.0 journalise sans fichier de jeton, et elles seules :
        // MapboxContext.LoadAndParseConfig écrit la première, puis lève une Exception sans message,
        // qu'Unity journalise depuis la coroutine d'initialisation de la carte. Reconnues à leur
        // message et à leur pile, qui passe par LoadAndParseConfig : une Exception nue venue
        // d'ailleurs reste une erreur. Ignorées si elles viennent, jamais exigées : avec le jeton du
        // mainteneur, elles ne viennent pas.
        static readonly Regex[] ErreursSansJeton =
        {
            new Regex(@"^Need Mapbox Access Token$"),
            new Regex(@"^Exception: Exception of type 'System\.Exception' was thrown\.$"),
        };

        static bool EstUneErreurSansJeton(string message, string pile) =>
            pile.Contains("LoadAndParseConfig") && ErreursSansJeton.Any(connue => connue.IsMatch(message));

        // Assez d'images pour que la coroutine d'initialisation du SDK passe la lecture du jeton.
        const int Images = 30;

        // Détruire la carte arrête la coroutine du SDK : rien de ce qu'elle journalise ne déborde
        // sur le test suivant.
        [UnityTearDown]
        public IEnumerator ViderJeu()
        {
            var jeu = SceneManager.GetSceneByName("Jeu");
            if (jeu.isLoaded)
                foreach (var racine in jeu.GetRootGameObjects())
                    Object.Destroy(racine);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Jeu_unity_chargee_l_ecran_Jeu_retient_la_carte_du_SDK_qui_ne_demande_pas_la_localisation()
        {
            var erreurs = new List<string>();
            void Relever(string message, string pile, LogType type)
            {
                if (type != LogType.Log && type != LogType.Warning && !EstUneErreurSansJeton(message, pile))
                    lock (erreurs)
                        erreurs.Add(message);
            }

            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceivedThreaded += Relever;
            try
            {
                yield return SceneManager.LoadSceneAsync("Jeu");
                for (var image = 0; image < Images; image++)
                    yield return null;

                Assert.That(Object.FindFirstObjectByType<EcranJeu>().Carte, Is.InstanceOf<CarteMapbox>());
                Assert.That(Object.FindFirstObjectByType<RythmeDuRendu>(), Is.Not.Null, "le rythme du rendu, carte ouverte");
                var teinte = new MaterialPropertyBlock();
                Object.FindFirstObjectByType<Personnage>().GetComponent<Renderer>().GetPropertyBlock(teinte);
                Assert.That(teinte.GetInteger("_Joueur"), Is.EqualTo(7), "le personnage, à la couleur de la partie de démonstration");
                // La demande du SDK l'accorde dans l'éditeur (LocationPermissionHandler) : elle se verrait ici.
                Assert.That(Object.FindFirstObjectByType<CarteDuSdk>().UnityContext.LocationPermissionState,
                    Is.EqualTo(LocationPermissionState.Waiting));
                lock (erreurs)
                    Assert.That(erreurs, Is.Empty);
            }
            finally
            {
                Application.logMessageReceivedThreaded -= Relever;
            }
        }

        // Le SDK écrit le jeton à ce chemin ; Construire refuse la build quand ce fichier existe,
        // même pas encore importé. Arpendo.Editeur.Tests épingle ce chemin du côté de la garde.
        [Test]
        public void Le_SDK_ecrit_son_jeton_au_chemin_dont_la_presence_refuse_la_build()
        {
            Assert.That(Path.GetFullPath(Constants.Path.MAPBOX_CONFIG_ABSOLUTE),
                Is.EqualTo(Path.GetFullPath("Assets/Resources/Mapbox/MapboxConfiguration.txt")));
        }

        // Construire demande ce nom au moteur, par Resources.Load<TextAsset>, avant toute build. Le
        // SDK le compose par Path.Combine, avec le séparateur de la plateforme.
        [Test]
        public void Le_SDK_charge_son_jeton_sous_le_nom_que_cherche_la_garde_de_build()
        {
            Assert.That(Constants.Path.MAPBOX_RESOURCES_RELATIVE,
                Is.EqualTo("Mapbox/MapboxConfiguration".Replace('/', Path.DirectorySeparatorChar)));
        }
    }
}
