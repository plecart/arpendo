using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;

namespace Arpendo.Editeur.Tests
{
    /// <summary>
    /// Les deux refus de la build (ADR client-02, décision 4.11), le cas où elle part, et la garde
    /// qui les joue pour toute build du joueur, lue sur les vraies entrées du projet.
    /// </summary>
    public class ConstruireTests
    {
        // Où « Mapbox > Token Configuration » écrit le jeton, relatif à la racine du projet : le
        // Constants.Path.MAPBOX_CONFIG_ABSOLUTE du SDK 3.2.0, qu'Arpendo.Carte.Tests épingle contre ce
        // même chemin.
        const string CheminDuJeton = "Assets/Resources/Mapbox/MapboxConfiguration.txt";

        [Test]
        public void Sans_le_symbole_Mapbox_la_build_est_refusee()
        {
            Assert.That(Construire.MotifDeRefus(symboleMapboxDefini: false, fichierJetonPresent: false), Is.Not.Null.And.Contains("ARPENDO_MAPBOX"));
        }

        [Test]
        public void Avec_le_fichier_de_jeton_la_build_est_refusee()
        {
            Assert.That(Construire.MotifDeRefus(symboleMapboxDefini: true, fichierJetonPresent: true), Is.Not.Null.And.Contains("MapboxConfiguration.txt"));
        }

        [Test]
        public void Avec_le_symbole_et_sans_fichier_de_jeton_la_build_part()
        {
            Assert.That(Construire.MotifDeRefus(symboleMapboxDefini: true, fichierJetonPresent: false), Is.Null);
        }

        // Le rappel est cherché par son interface, dans le TypeCache : sans lui, une build lancée
        // hors de Construire.Aab() partirait sans les refus. Le fichier de jeton est
        // posé au vrai chemin s'il manque, et seul ce que le test a créé est supprimé : le jeton du
        // mainteneur, s'il est là, ne change pas le verdict.
        [Test]
        public void Avec_le_fichier_de_jeton_le_rappel_de_pre_build_refuse_toute_build()
        {
            var crees = CreerSIlManque(CheminDuJeton);
            try
            {
                var motifs = TypeCache.GetTypesDerivedFrom<IPreprocessBuildWithReport>()
                    .Where(type => type.Assembly == typeof(Construire).Assembly)
                    .Select(type => MotifDuRefus((IPreprocessBuildWithReport)Activator.CreateInstance(type, nonPublic: true)))
                    .Where(motif => motif != null);
                Assert.That(motifs, Is.Not.Empty);
            }
            finally
            {
                foreach (var chemin in crees)
                {
                    if (File.Exists(chemin))
                        File.Delete(chemin);
                    else
                        Directory.Delete(chemin);
                }
            }
        }

        static string MotifDuRefus(IPreprocessBuildWithReport rappel)
        {
            try
            {
                rappel.OnPreprocessBuild(null);
                return null;
            }
            catch (BuildFailedException refus)
            {
                return refus.Message;
            }
        }

        // Rend ce qui a été créé, dans l'ordre où le supprimer : le fichier, puis ses dossiers du
        // plus profond au moins profond.
        static List<string> CreerSIlManque(string fichier)
        {
            var crees = new List<string>();
            if (File.Exists(fichier))
                return crees;

            crees.Add(fichier);
            for (var dossier = Path.GetDirectoryName(fichier); !Directory.Exists(dossier); dossier = Path.GetDirectoryName(dossier))
                crees.Add(dossier);
            Directory.CreateDirectory(Path.GetDirectoryName(fichier));
            File.WriteAllText(fichier, string.Empty);
            return crees;
        }
    }
}
