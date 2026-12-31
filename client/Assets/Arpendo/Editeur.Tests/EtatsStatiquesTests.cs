using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using Assembly = System.Reflection.Assembly;

namespace Arpendo.Editeur.Tests
{
    /// <summary>
    /// L'éditeur entre en Play Mode sans recharger le domaine : un champ statique y garde sa valeur d'une entrée à
    /// l'autre, un événement statique ses abonnés (doc Unity 6000.3, « Enter Play mode with domain reload disabled »).
    /// Ces tests tiennent la règle sur nos assemblies du joueur, lues telles qu'elles sont compilées.
    /// </summary>
    public class EtatsStatiquesTests
    {
        // Le contenu de ces champs privés n'est écrit qu'à sa création (relus le 31 décembre 2026). Le test ne verrait pas
        // une écriture ajoutée ensuite : le champ sort alors d'ici, devient modifiable, et une remise à zéro le réaffecte.
        static readonly string[] JamaisReecrits =
        {
            "Arpendo.Carte.ProductionDeLaCarte::PassesDesTuiles",
            "Arpendo.Client.Carte.FondDeCarte::Surfaces",
            "Arpendo.Client.Carte.TeintesDesTuiles::Aplats",
            "Arpendo.Client.Carte.TeintesDesTuiles::Joueurs",
            "Arpendo.Client.Carte.TerritoireDeDemonstration::Proprietaires",
            "Arpendo.Client.Carte.VueDeLAttribution::Adresses",
            "Arpendo.Client.Partie.CurseurDeDuree::Durees",
            "Arpendo.Domaine.Carte.AretesCommunes`1::Decalages",
            "Arpendo.Domaine.Carte.CouleursDesTuiles::Jour",
            "Arpendo.Domaine.Carte.CouleursDesTuiles::Nuit",
            "Arpendo.Domaine.Carte.Espacement::Attentes",
            "Arpendo.Domaine.Compte.VerdictDuPseudo::CategoriesSansGlyphe",
            "Arpendo.Domaine.Partie.ScoreAffiche::Nombres",
            "Arpendo.Domaine.Partie.TempsRestant::Formats",
            "Arpendo.Domaine.Rapports.FiltrageSentry::Motifs",
        };

        [Test]
        public void Chaque_champ_statique_modifiable_est_remis_a_zero_a_l_entree_en_Play_Mode()
        {
            var remis = Methodes().Where(RemetAZero).SelectMany(ChampsEcrits).ToHashSet();
            var modifiables = Champs().Where(champ => !champ.IsInitOnly).Select(Nom).ToList();

            Assert.That(modifiables, Is.Not.Empty);
            Assert.That(modifiables, Is.SubsetOf(remis),
                "À réaffecter dans une méthode [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)].");
        }

        [Test]
        public void Chaque_champ_statique_en_lecture_seule_a_un_contenu_fige_ou_jamais_reecrit()
        {
            var reecrivables = Champs().Where(champ => champ.IsInitOnly && !EstFige(champ.FieldType)).Select(Nom);

            Assert.That(reecrivables, Is.SubsetOf(JamaisReecrits),
                "Un contenu qui change survit à l'entrée en Play Mode : un type figé, ou une ligne de JamaisReecrits.");
        }

        [Test]
        public void Chaque_abonnement_a_un_evenement_statique_a_son_desabonnement_dans_la_meme_classe()
        {
            var abonnements = Accesseurs("add_").ToHashSet();

            Assert.That(abonnements, Is.Not.Empty);
            Assert.That(abonnements, Is.SubsetOf(Accesseurs("remove_").ToHashSet()));
        }

        static IEnumerable<Assembly> Assemblies() => CompilationPipeline.GetAssemblies(AssembliesType.PlayerWithoutTestAssemblies)
            .Where(assembly => assembly.name.StartsWith("Arpendo."))
            .Select(assembly => Assembly.Load(assembly.name));

        // Hors des constantes, et des classes où le compilateur garde les fonctions anonymes sans capture.
        static IEnumerable<FieldInfo> Champs() => Assemblies()
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => !type.Name.StartsWith("<"))
            .SelectMany(type => type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            .Where(champ => !champ.IsLiteral);

        static string Nom(FieldInfo champ) => $"{champ.DeclaringType.FullName}::{champ.Name}";

        static IEnumerable<MethodDefinition> Methodes() => Assemblies()
            .SelectMany(assembly => ModuleDefinition.ReadModule(assembly.Location, new ReaderParameters { InMemory = true }).GetTypes())
            .SelectMany(type => type.Methods)
            .Where(methode => methode.HasBody);

        static bool RemetAZero(MethodDefinition methode) => TypeCache.GetMethodsWithAttribute<RuntimeInitializeOnLoadMethodAttribute>().Any(remise =>
            remise.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>().loadType == RuntimeInitializeLoadType.SubsystemRegistration &&
            remise.Name == methode.Name && remise.DeclaringType.FullName == Nom(methode.DeclaringType));

        // Les champs statiques qu'écrit la méthode, elle-même ou par un accesseur de sa classe.
        static IEnumerable<string> ChampsEcrits(MethodDefinition methode) => methode.Body.Instructions.SelectMany(instruction =>
            instruction.OpCode == OpCodes.Stsfld ? new[] { Nom((FieldReference)instruction.Operand) }
            : instruction.Operand is MethodDefinition { IsSetter: true, IsStatic: true } accesseur ? ChampsEcrits(accesseur)
            : Enumerable.Empty<string>());

        static string Nom(FieldReference champ) => $"{Nom(champ.DeclaringType)}::{champ.Name}";

        // Cecil sépare d'une barre une classe de celle qui l'englobe, .NET d'un plus.
        static string Nom(TypeReference type) => type.FullName.Replace('/', '+');

        // « Classe qui l'appelle : événement », pour chaque accesseur d'événement statique de ce préfixe. Un constructeur
        // statique ne s'exécute qu'une fois par domaine : son abonnement ne se double pas.
        static IEnumerable<string> Accesseurs(string prefixe) =>
            from methode in Methodes()
            where !(methode.IsConstructor && methode.IsStatic)
            from instruction in methode.Body.Instructions
            where instruction.OpCode == OpCodes.Call && instruction.Operand is MethodReference { HasThis: false } appelee && appelee.Name.StartsWith(prefixe)
            let accesseur = (MethodReference)instruction.Operand
            select $"{ClasseEnglobante(methode.DeclaringType).FullName} : {accesseur.DeclaringType.FullName}.{accesseur.Name.Substring(prefixe.Length)}";

        static TypeDefinition ClasseEnglobante(TypeDefinition type) => type.DeclaringType == null ? type : ClasseEnglobante(type.DeclaringType);

        // Rien, dans une valeur de ce type, ne change après sa création : ni ses champs, ni ce qu'ils portent. Une
        // structure en lecture seule est protégée par son champ statique, et une collection en lecture seule par son type.
        static bool EstFige(Type type)
        {
            if (type.IsPrimitive || type.IsEnum || type == typeof(string))
                return true;
            if (type.IsInterface)
                return type.Name.StartsWith("IReadOnly") && type.GetGenericArguments().All(EstFige);
            // Le type déclaré ne dit rien de ce qu'il porte.
            if (type == typeof(object) || type.IsAbstract)
                return false;
            return !type.IsArray && ChampsDInstance(type).All(champ => (type.IsValueType || champ.IsInitOnly) && (champ.FieldType == type || EstFige(champ.FieldType)));
        }

        static IEnumerable<FieldInfo> ChampsDInstance(Type type) => type == null
            ? Enumerable.Empty<FieldInfo>()
            : type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Concat(ChampsDInstance(type.BaseType));
    }
}
