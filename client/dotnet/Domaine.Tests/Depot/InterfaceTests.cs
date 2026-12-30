using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Interface;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Depot
{
    /// <summary>
    /// Les gardes des fichiers de l'interface, sous <c>client/Assets/</c> : les jetons USS (ADR
    /// client-07, « Jetons d'interface » et « Mouvement »), la copie du signe (« Signe ») et l'UXML
    /// sans texte en dur (« Les 9 textes »). Chacune échoue sur un fichier ou un dossier absent ; une
    /// garde de jetons, sur une feuille qui ne déclare rien ; celle du signe, sur un original vide.
    /// </summary>
    public class InterfaceTests
    {
        // Le chemin de `segments` sous `client/Assets/Arpendo/Client/Interface/`, où vivent les
        // fichiers que ces gardes lisent.
        static string DansLInterface(params string[] segments) =>
            Racine.Chemin(new[] { "client", "Assets", "Arpendo", "Client", "Interface" }.Concat(segments).ToArray());

        // Les variables `--nom: valeur;` d'une feuille USS, commentaires retirés. Ce n'est pas un
        // analyseur USS : il suffit aux feuilles de jetons, qui ne déclarent que des variables.
        static Dictionary<string, string> Variables(string uss) =>
            Regex.Matches(Regex.Replace(uss, @"/\*.*?\*/", "", RegexOptions.Singleline), @"(--[\w-]+)\s*:\s*([^;]*);")
                .ToDictionary(declaration => declaration.Groups[1].Value, declaration => declaration.Groups[2].Value.Trim());

        static Dictionary<string, string> Feuille(string nom) =>
            Variables(File.ReadAllText(DansLInterface("Jetons", nom)));

        // ─── La saisie ──────────────────────────────────────────────────────────────────────────────────

        static IEnumerable<string> EcrituresDirectes(string source) =>
            Regex.Matches(source, @"\bSaisie\.(SetValueWithoutNotify\([^;]*\)|(value|text) = )").Select(ecriture => ecriture.Value);

        // Une écriture qui ne passe pas par ChampDeSaisie.Remplacer laisse au clavier logiciel l'ancien texte, qui
        // revient dans la saisie. La seule autre est le filtre du code, qui se rejoue.
        [Test]
        public void L_application_ne_remplace_une_saisie_que_par_la_methode_commune()
        {
            var ecritures = Directory.EnumerateFiles(Racine.Chemin("client", "Assets", "Arpendo", "Client"), "*.cs", SearchOption.AllDirectories)
                .SelectMany(fichier => EcrituresDirectes(File.ReadAllText(fichier)).Select(ecriture => $"{Path.GetFileName(fichier)} : {ecriture}"));

            Assert.That(ecritures, Is.EquivalentTo(new[] { "ChampDeSaisie.cs : Saisie.SetValueWithoutNotify(saisie)", "ChampDuCode.cs : Saisie.SetValueWithoutNotify(code)" }));
        }

        [TestCase("Saisie.SetValueWithoutNotify(code);", 1)]
        [TestCase("Saisie.SetValueWithoutNotify(\"\");", 1)]
        [TestCase("Ecran.Champ.Saisie.SetValueWithoutNotify(_choix.Texte);", 1)]
        [TestCase("Saisie.SetValueWithoutNotify(texte.Trim());", 1)]
        [TestCase("Champ.Saisie.value = \"\";", 1)]
        [TestCase("Saisie.text = texte;", 1)]
        [TestCase("if (Saisie.value == texte) return Saisie.value;", 0)]
        public void Une_ecriture_directe_se_voit_quel_que_soit_son_argument(string source, int ecritures)
        {
            Assert.That(EcrituresDirectes(source).Count(), Is.EqualTo(ecritures));
        }

        // ─── Les thèmes et le palier ────────────────────────────────────────────────────────────────────

        // Ne voit pas une variable retirée des deux thèmes à la fois : c'est la relecture de la spec
        // UX §1.5 qui la voit.
        [Test]
        public void Les_deux_themes_declarent_les_memes_variables()
        {
            var clair = Feuille("Clair.uss").Keys;

            Assert.That(clair, Is.Not.Empty);
            Assert.That(Feuille("Sombre.uss").Keys, Is.EquivalentTo(clair));
        }

        // Une mesure mal nommée n'y remplacerait rien, sans un mot.
        [Test]
        public void Le_grand_palier_ne_redeclare_que_des_mesures_communes()
        {
            var grand = Feuille("GrandPalier.uss").Keys;

            Assert.That(grand, Is.Not.Empty);
            Assert.That(grand.Except(Feuille("Commun.uss").Keys), Is.Empty);
        }

        // Un jeton de taille est sans unité, pour le C# (EchelleDePolice) : font-size l'ignore sans un mot, et la
        // règle ferait croire à une taille qui n'y est pas.
        [Test]
        public void Aucune_feuille_ne_donne_un_jeton_de_taille_a_font_size()
        {
            var feuilles = Directory.GetFiles(DansLInterface(), "*.uss", SearchOption.AllDirectories);

            Assert.That(feuilles, Is.Not.Empty);
            Assert.That(feuilles.Where(feuille => Regex.IsMatch(File.ReadAllText(feuille), @"(?m)^\s*font-size:\s*var\(--type-")), Is.Empty);
        }

        [Test]
        public void Une_variable_en_commentaire_n_est_pas_declaree()
        {
            var uss = ":root {\n    --a: 1px; /* --b: 2px; */\n    /*\n    --c: 3px;\n    */\n}";

            Assert.That(Variables(uss).Keys, Is.EquivalentTo(new[] { "--a" }));
        }

        // La couche des tuiles est peinte par un shader, qui ne lit pas l'USS.
        [TestCase("Clair.uss", false)]
        [TestCase("Sombre.uss", true)]
        public void Une_tuile_sans_couleur_connue_est_a_la_couleur_outline(string feuille, bool sombre)
        {
            Assert.That(CouleursDesTuiles.Aplat(AplatDeTuile.Toit, null, sombre), Is.EqualTo(Feuille(feuille)["--outline"]));
        }

        // ─── Le mouvement ───────────────────────────────────────────────────────────────────────

        // Les transitions d'interface : chaque variable `--motion-*` de Commun.uss, et la constante
        // de `Mouvement` qu'elle recopie.
        static readonly Dictionary<string, string> Recopies = new Dictionary<string, string>
        {
            ["--motion-press-entree"] = nameof(Mouvement.PressEntreeMs),
            ["--motion-press-sortie"] = nameof(Mouvement.PressSortieMs),
            ["--motion-press-echelle"] = nameof(Mouvement.EchelleDAppui),
            ["--motion-fast"] = nameof(Mouvement.FastMs),
            ["--motion-base-entree"] = nameof(Mouvement.BaseEntreeMs),
            ["--motion-base-sortie"] = nameof(Mouvement.BaseSortieMs),
        };

        // Les constantes qui n'animent pas l'interface : la carte, la caméra, et un plafond.
        static readonly string[] HorsInterface =
        {
            nameof(Mouvement.MapMs), nameof(Mouvement.PulsationMs), nameof(Mouvement.CameraMs), nameof(Mouvement.ProfondeurDAppuiMaxDp),
        };

        static Dictionary<string, object> Constantes() =>
            typeof(Mouvement).GetFields(BindingFlags.Public | BindingFlags.Static).Where(champ => champ.IsLiteral)
                .ToDictionary(champ => champ.Name, champ => champ.GetRawConstantValue());

        // Ce qui sépare les variables `--motion-*` des constantes d'interface : une variable sans
        // constante, une constante sans variable, une valeur qui diffère.
        static IEnumerable<string> Ecarts(IReadOnlyDictionary<string, string> variables, IReadOnlyDictionary<string, object> constantes)
        {
            var mouvement = variables.Where(variable => variable.Key.StartsWith("--motion-"))
                .ToDictionary(variable => variable.Key, variable => variable.Value);
            foreach (var nom in mouvement.Keys.Except(Recopies.Keys))
            {
                yield return $"{nom} : aucune constante";
            }
            foreach (var nom in constantes.Keys.Except(HorsInterface).Except(Recopies.Values))
            {
                yield return $"{nom} : aucune variable";
            }
            foreach (var (variable, constante) in Recopies)
            {
                if (!mouvement.TryGetValue(variable, out var ecrite) || !constantes.TryGetValue(constante, out var valeur))
                {
                    yield return $"{variable} ou {constante} : absente";
                }
                else if (Nombre(ecrite) != Convert.ToSingle(valeur, CultureInfo.InvariantCulture))
                {
                    yield return $"{variable} = {ecrite}, {constante} = {valeur}";
                }
            }
        }

        // Une durée USS en millisecondes, `120ms`, ou un nombre nu, `0.98`.
        static float Nombre(string valeur) =>
            float.Parse(valeur.EndsWith("ms") ? valeur[..^2] : valeur, CultureInfo.InvariantCulture);

        // Ne voit pas une durée fausse des deux côtés à la fois : aucun test ne compare un jeton à la
        // spec (PRD #4, « Décisions de test »).
        [Test]
        public void Les_variables_de_mouvement_recopient_les_constantes_d_interface()
        {
            var variables = Feuille("Commun.uss");

            Assert.That(variables.Keys.Where(nom => nom.StartsWith("--motion-")), Is.Not.Empty);
            Assert.That(Ecarts(variables, Constantes()), Is.Empty);
        }

        [Test]
        public void Toutes_les_durees_tombent_a_zero_quand_les_animations_sont_coupees()
        {
            var durees = Feuille("Commun.uss").Where(variable => variable.Value.EndsWith("ms")).Select(variable => variable.Key);

            Assert.That(durees, Is.Not.Empty);
            Assert.That(Feuille("SansAnimation.uss"), Is.EquivalentTo(durees.ToDictionary(nom => nom, _ => "0ms")));
        }

        // La valeur qui diffère se dérive de la constante, que le test ne recopie pas.
        [Test]
        public void Signale_une_valeur_qui_differe_et_une_orpheline_de_chaque_cote()
        {
            var autre = Mouvement.FastMs + 1;
            var variables = Feuille("Commun.uss");
            variables["--motion-fast"] = $"{autre}ms";
            variables["--motion-glisse"] = "200ms";
            var constantes = Constantes();
            constantes["GlisseMs"] = 200;

            Assert.That(Ecarts(variables, constantes), Is.EquivalentTo(new[]
            {
                $"--motion-fast = {autre}ms, FastMs = {Mouvement.FastMs}",
                "--motion-glisse : aucune constante",
                "GlisseMs : aucune variable",
            }));
        }

        // ─── Le signe ───────────────────────────────────────────────────────────────────────────

        [Test]
        public void Le_signe_du_client_est_celui_de_l_identite_octet_pour_octet()
        {
            var original = File.ReadAllBytes(Racine.Chemin("documents", "assets", "signe-arpendo.svg"));
            var copie = DansLInterface("Images", "signe-arpendo.svg");

            Assert.That(original, Is.Not.Empty);
            Assert.That(File.ReadAllBytes(copie), Is.EqualTo(original));
        }

        // Le mode sombre teinte un dessin blanc : la teinte d'UI Toolkit multiplie la couleur du dessin.
        [Test]
        public void Le_signe_blanc_est_celui_de_l_identite_a_la_couleur_pres()
        {
            var original = File.ReadAllText(Racine.Chemin("documents", "assets", "signe-arpendo.svg"));

            Assert.That(original, Does.Contain("#123D1E"));
            Assert.That(File.ReadAllText(DansLInterface("Images", "signe-arpendo-blanc.svg")), Is.EqualTo(original.Replace("#123D1E", "#FFFFFF")));
        }

        // ─── L'UXML ─────────────────────────────────────────────────────────────────────────────

        // Les attributs qui affichent un texte. L'ADR nomme `text` ; le principe est « aucun texte
        // en dur », qui vaut aussi pour `label` et `tooltip`.
        static readonly string[] AttributsDeTexte = { "text", "label", "tooltip" };

        static IEnumerable<string> TextesEnDur(string uxml) =>
            XDocument.Parse(uxml).Descendants().SelectMany(element => element.Attributes()
                .Where(attribut => AttributsDeTexte.Contains(attribut.Name.LocalName) && attribut.Value.Length > 0)
                .Select(attribut => $"{element.Name.LocalName} {attribut.Name.LocalName}=\"{attribut.Value}\""));

        // Le dossier `client/Assets/` absent fait échouer le parcours ; aucun `.uxml` n'y est
        // aujourd'hui une population vide, et non un échec : les vues viendront sous cette garde.
        [Test]
        public void Aucun_uxml_du_client_ne_porte_de_texte_en_dur()
        {
            var assets = Racine.Chemin("client", "Assets");
            var textes = Directory.EnumerateFiles(assets, "*.uxml", SearchOption.AllDirectories)
                .SelectMany(uxml => TextesEnDur(File.ReadAllText(uxml)).Select(texte => $"{Path.GetRelativePath(assets, uxml)} : {texte}"));

            Assert.That(textes, Is.Empty);
        }

        [Test]
        public void Laisse_un_uxml_dont_les_textes_sont_vides()
        {
            var uxml = "<ui:UXML xmlns:ui=\"UnityEngine.UIElements\"><ui:Label name=\"titre\" text=\"\" /></ui:UXML>";

            Assert.That(TextesEnDur(uxml), Is.Empty);
        }

        [TestCase("text")]
        [TestCase("label")]
        [TestCase("tooltip")]
        public void Refuse_un_attribut_de_texte_non_vide(string attribut)
        {
            var uxml = $"<ui:UXML xmlns:ui=\"UnityEngine.UIElements\"><ui:VisualElement><ui:Button {attribut}=\"Jouer\" /></ui:VisualElement></ui:UXML>";

            Assert.That(TextesEnDur(uxml), Is.EqualTo(new[] { $"Button {attribut}=\"Jouer\"" }));
        }
    }
}
