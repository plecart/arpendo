using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Depot
{
    /// <summary>
    /// La table <c>contrats/pont.json</c>, appliquée aux constantes du domaine. <c>Capture</c> et
    /// <c>Pont</c> l'appliquent aux leurs (<c>PontContratTest.kt</c>, dans le <c>src/test/</c> de chaque
    /// <c>.androidlib</c>) : un nom renommé ou retiré d'un seul côté rougit (ADR client-06,
    /// « Décision », point 4).
    /// </summary>
    /// <remarks>
    /// Chaque groupe du C# est l'ensemble des constantes d'une classe imbriquée de
    /// <see cref="NomsDuPont"/>, lu par réflexion : une constante ajoutée d'un seul côté rougit aussi.
    /// Le nombre de chaque groupe est épinglé ici : un nom retiré des deux côtés passerait sans lui, et
    /// une classe dont la réflexion ne lirait plus rien aussi.
    /// </remarks>
    public class PontContratTests
    {
        const int NombreDIssues = 12;

        [Test]
        public void Les_issues_du_pont_sont_celles_du_domaine()
        {
            var issues = Liste("issues");

            Assert.That(issues.Length, Is.EqualTo(NombreDIssues));
            Assert.That(issues, Is.EquivalentTo(Enum.GetNames(typeof(IssueDEchange))));
        }

        // Le groupe de la table, la classe des constantes du domaine, et leur nombre.
        [TestCase("raisons", typeof(NomsDuPont.Raisons), 6)]
        [TestCase("codes", typeof(NomsDuPont.Codes), 4)]
        [TestCase("codes_pont", typeof(NomsDuPont.CodesDuPont), 3)]
        [TestCase("etats_reseau", typeof(NomsDuPont.EtatsDuReseau), 3)]
        [TestCase("raisons_arret", typeof(NomsDuPont.RaisonsDArret), 4)]
        public void Un_groupe_de_noms_du_pont_est_celui_des_constantes_du_domaine(string groupe, Type constantes, int nombre)
        {
            var noms = Liste(groupe);

            Assert.That(noms.Length, Is.EqualTo(nombre));
            Assert.That(noms, Is.EquivalentTo(Constantes(constantes).Select(constante => constante.Valeur)));
        }

        // Le groupe de signatures de la table, la classe des constantes du domaine, ses signatures, et
        // leur nombre : le constructeur et les dix méthodes de la façade, ses neuf rappels et les six de
        // la capture.
        static readonly object[] GroupesDeSignatures =
        {
            new object[] { "methodes", typeof(NomsDuPont.Methodes), NomsDuPont.Methodes.Parametres, 11 },
            new object[] { "rappels", typeof(NomsDuPont.Rappels), NomsDuPont.Rappels.Parametres, 9 },
            new object[] { "rappels_de_capture", typeof(NomsDuPont.RappelsDeCapture), NomsDuPont.RappelsDeCapture.Parametres, 6 },
        };

        /// <summary>
        /// Chaque signature de la table est celle du domaine : son nom, une constante de la classe, et
        /// les types Java de ses paramètres, dans l'ordre. Un paramètre ajouté, retiré, retypé ou
        /// déplacé d'un seul côté rougit, si les deux paramètres déplacés n'ont pas le même type.
        /// </summary>
        /// <remarks>
        /// Le cliquet : toutes les signatures que le C# appelle ou reçoit par JNI, recensées depuis
        /// <c>Pont.kt</c> — le constructeur, les dix méthodes publiques de la façade, les neuf méthodes de
        /// <c>Rappel</c> et les six de <c>RappelDeCapture</c> : 26. <c>PontContratTest.kt</c> y compare,
        /// par réflexion, celles de Kotlin.
        /// </remarks>
        [TestCaseSource(nameof(GroupesDeSignatures))]
        public void Un_groupe_de_signatures_du_pont_est_celui_du_domaine(
            string groupe, Type constantes, IReadOnlyDictionary<string, IReadOnlyList<string>> parametres, int nombre)
        {
            var signatures = Contrat().GetProperty(groupe).EnumerateObject()
                .Select(paire => Signature(paire.Name, paire.Value.EnumerateArray().Select(type => type.GetString())))
                .ToArray();

            Assert.That(signatures.Length, Is.EqualTo(nombre));
            Assert.That(signatures, Is.EquivalentTo(parametres.Select(paire => Signature(paire.Key, paire.Value))));
            Assert.That(parametres.Keys, Is.EquivalentTo(Constantes(constantes).Select(constante => constante.Valeur)));
        }

        // Les paires d'un objet : la clé de la table est le nom de la constante, en minuscules et sans ses
        // tirets bas.
        [Test]
        public void Les_classes_du_pont_sont_les_constantes_du_domaine()
        {
            var classes = Contrat().GetProperty("classes").EnumerateObject()
                .Select(paire => (paire.Name.Replace("_", ""), paire.Value.GetString())).ToArray();

            Assert.That(classes.Length, Is.EqualTo(3));
            Assert.That(classes, Is.EquivalentTo(Constantes(typeof(NomsDuPont.Classes))
                .Select(constante => (constante.Nom.ToLowerInvariant(), constante.Valeur))));
        }

        static JsonElement Contrat() => Contrats.Lire("pont.json");

        static string[] Liste(string groupe) =>
            Contrat().GetProperty(groupe).EnumerateArray().Select(nom => nom.GetString()).ToArray();

        // Une signature en texte, comme le test JVM de Pont l'écrit : seConnecter(String, String, Rappel).
        static string Signature(string nom, IEnumerable<string> types) => nom + "(" + string.Join(", ", types) + ")";

        // Les constantes publiques de type chaîne qu'une classe déclare : leur nom et leur valeur.
        static (string Nom, string Valeur)[] Constantes(Type classe) =>
            classe.GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(champ => champ.IsLiteral && champ.FieldType == typeof(string))
                .Select(champ => (champ.Name, (string)champ.GetRawConstantValue()))
                .ToArray();
    }
}
