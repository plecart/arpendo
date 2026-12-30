using System;
using Arpendo.Domaine.Compte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Compte
{
    /// <summary>
    /// Les arguments d'un appel de la façade <c>Pont</c>, vérifiés contre sa signature
    /// (<see cref="NomsDuPont.Methodes.Arguments"/>) : ce que <c>RelaisAndroid</c> passe à
    /// <c>AndroidJavaObject</c>. Une chaîne C# ou <c>null</c> pour <c>String</c>, un <c>bool</c> pour
    /// <c>boolean</c>, tout objet non nul pour <c>Activity</c> et <c>Rappel</c>. Ce fichier tourne par
    /// <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de NUnit 3.5 (ADR client-03,
    /// décision 2).
    /// </summary>
    public class NomsDuPontTests
    {
        // Chaque méthode de la façade, avec les arguments de sa signature.
        static readonly object[] AppelsConformes =
        {
            new object[] { "<init>", new object[] { new object() } },
            new object[] { "seConnecter", new object[] { "client-web", "https://api.example.org", new object() } },
            new object[] { "seConnecter", new object[] { null, null, new object() } },
            new object[] { "jetonAcces", new object[] { true, new object() } },
            new object[] { "seDeconnecter", new object[] { new object() } },
            new object[] { "supprimerCompte", new object[] { new object() } },
            new object[] { "numeroDeBuild", new object[0] },
            new object[] { "vibrer", new object[0] },
        };

        [TestCaseSource(nameof(AppelsConformes))]
        public void Les_arguments_de_la_signature_passent_tels_quels(string methode, object[] arguments)
        {
            Assert.That(NomsDuPont.Methodes.Arguments(methode, arguments), Is.SameAs(arguments));
        }

        // Un argument de moins, de trop, d'un autre type, un objet nul, aucun tableau.
        static readonly object[] AppelsDerives =
        {
            new object[] { "seConnecter", new object[] { "client-web", new object() } },
            new object[] { "seConnecter", new object[] { "client-web", "https://api.example.org", new object(), "de trop" } },
            new object[] { "seConnecter", new object[] { "client-web", 42L, new object() } },
            new object[] { "jetonAcces", new object[] { "true", new object() } },
            new object[] { "jetonAcces", new object[] { true, null } },
            new object[] { "<init>", new object[] { null } },
            new object[] { "numeroDeBuild", new object[] { 1L } },
            new object[] { "seDeconnecter", null },
        };

        [TestCaseSource(nameof(AppelsDerives))]
        public void Des_arguments_d_une_autre_signature_levent(string methode, object[] arguments)
        {
            Assert.Throws<ArgumentException>(() => NomsDuPont.Methodes.Arguments(methode, arguments));
        }
    }
}
