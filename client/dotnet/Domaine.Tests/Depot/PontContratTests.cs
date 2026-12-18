using System;
using System.IO;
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
        [TestCase("methodes", typeof(NomsDuPont.Methodes), 5)]
        [TestCase("rappels", typeof(NomsDuPont.Rappels), 9)]
        public void Un_groupe_de_noms_du_pont_est_celui_des_constantes_du_domaine(string groupe, Type constantes, int nombre)
        {
            var noms = Liste(groupe);

            Assert.That(noms.Length, Is.EqualTo(nombre));
            Assert.That(noms, Is.EquivalentTo(Constantes(constantes).Select(constante => constante.Valeur)));
        }

        // Les paires d'un objet : la clé de la table est le nom de la constante, en minuscules.
        [Test]
        public void Les_classes_du_pont_sont_les_constantes_du_domaine()
        {
            using var document = Contrat();
            var classes = document.RootElement.GetProperty("classes").EnumerateObject()
                .Select(paire => (paire.Name, paire.Value.GetString())).ToArray();

            Assert.That(classes.Length, Is.EqualTo(2));
            Assert.That(classes, Is.EquivalentTo(Constantes(typeof(NomsDuPont.Classes))
                .Select(constante => (constante.Nom.ToLowerInvariant(), constante.Valeur))));
        }

        static JsonDocument Contrat() => JsonDocument.Parse(File.ReadAllText(Racine.Chemin("contrats", "pont.json")));

        static string[] Liste(string groupe)
        {
            using var document = Contrat();
            return document.RootElement.GetProperty(groupe).EnumerateArray().Select(nom => nom.GetString()).ToArray();
        }

        // Les constantes publiques de type chaîne qu'une classe déclare : leur nom et leur valeur.
        static (string Nom, string Valeur)[] Constantes(Type classe) =>
            classe.GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(champ => champ.IsLiteral && champ.FieldType == typeof(string))
                .Select(champ => (champ.Name, (string)champ.GetRawConstantValue()))
                .ToArray();
    }
}
