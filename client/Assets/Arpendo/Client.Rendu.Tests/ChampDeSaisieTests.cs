using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Compte;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>
    /// Les champs de saisie, mis en page (spec UX §1.7, §1.9) : le trait de chacun, le message, et le champ du code avec
    /// sa flèche. La ligne du pseudo est à l'écran qui la dimensionne (<see cref="EcranDuPseudoTests"/>).
    /// </summary>
    public class ChampDeSaisieTests : TestsDeRendu
    {
        // Les couleurs du mode clair (spec UX §1.5) : on-surface, accent, danger, warning, stroke.
        const string Encre = "1A1D18", Accent = "123D1E", Danger = "B3261E", Alerte = "7A4F00", Trait = "5C6157";

        static readonly CustomStyleProperty<Color> CouleurDuContour = new CustomStyleProperty<Color>("--pointe-contour");

        ChampDuCode _code;

        [SetUp]
        public void Poser()
        {
            _code = new ChampDuCode(Textes.Fr) { style = { marginLeft = 20f, marginRight = 20f } };
            Calques[Calque.Ecran].Add(_code);
        }

        LigneDeMessage Ligne => _code.Q<LigneDeMessage>();

        Icone Icone => Ligne.Q<Icone>();

        Label Message => _code.Q<Label>(className: "message__texte");

        TextElement Texte => _code.Saisie.Q<TextElement>(className: "unity-text-element--inner-input-field-component");

        Pointe Contour => _code.Saisie.Q<Pointe>();

        VisualElement[] Traits => _code.Query(className: "champ__trait").ToList().ToArray();

        Rect Coller => _code.Q(className: "champ__coller").worldBound;

        [UnityTest]
        public IEnumerator Chaque_sorte_de_message_a_son_icone_a_sa_couleur()
        {
            foreach (var (sorte, glyphe, couleur) in new[] { (IconeDeMessage.Erreur, Interface.Icone.Invalide, Danger), (IconeDeMessage.Avertissement, Interface.Icone.Avertissement, Alerte) })
            {
                _code.Afficher("Message", sorte);
                yield return MiseEnPage();
                Assert.That((Icone.text, Couleur(Icone), Couleur(Message)), Is.EqualTo((glyphe, couleur, Encre)), sorte.ToString());
                Assert.That(Icone.layout.size, Is.EqualTo(new Vector2(24f, 24f)));
                Assert.That(Message.worldBound.xMin, Is.EqualTo(Icone.worldBound.xMax + 4f), "space-1, sur la même ligne");
            }
        }

        [UnityTest]
        public IEnumerator Sans_message_la_ligne_ne_prend_aucune_place_et_sans_icone_le_message_est_au_bord()
        {
            yield return MiseEnPage();
            Assert.That(_code.layout.height, Is.EqualTo(60f));
            _code.Afficher("Aide");
            yield return MiseEnPage();
            Assert.That((Message.worldBound.x, _code.layout.height), Is.EqualTo((20f, 60f + 8f + 18f)));
        }

        [UnityTest]
        public IEnumerator L_icone_est_centree_sur_la_premiere_ligne_du_message([Values(1f, 2f)] float police)
        {
            _code.Afficher(Textes.Fr["pseudoAide"], IconeDeMessage.Avertissement);
            yield return Regler(systeme => systeme.EchelleDePolice = police);
            var ligne = 18f * police;
            Assert.That(Message.layout.height, Is.GreaterThanOrEqualTo(2f * ligne - 0.5f), "plusieurs lignes");
            Assert.That(Icone.worldBound.center.y, Is.EqualTo(Message.worldBound.yMin + ligne / 2f).Within(0.5f));
        }

        // Le code, un contour ; le pseudo, un trait de 3 dp sous sa ligne : de la même épaisseur dans tous les états (spec UX §1.9).
        [UnityTest]
        public IEnumerator Le_trait_dit_le_focus_et_le_refus_sans_rien_deplacer([Values] bool pseudo, [Values] bool refus)
        {
            var duPseudo = new ChampDuPseudo(Textes.Fr);
            var champ = pseudo ? (ChampDeSaisie)duPseudo : _code;
            Calques[Calque.Ecran].Add(duPseudo);
            duPseudo.Dimensionner(360f);
            champ.Saisie.value = "K7M";
            var icone = refus ? IconeDeMessage.Erreur : IconeDeMessage.Aucune;
            duPseudo.Afficher("Message", icone);
            _code.Afficher("Message", icone);
            yield return MiseEnPage();
            var trait = champ.Q(className: "champ__contour");
            var texte = champ.Saisie.Q(className: TextField.inputUssClassName).Q<TextElement>();
            string Teinte() => ColorUtility.ToHtmlStringRGB(!pseudo && trait.customStyle.TryGetValue(CouleurDuContour, out var teinte) ? teinte : trait.resolvedStyle.borderBottomColor);
            var places = (trait.worldBound, champ.Saisie.worldBound, texte.worldBound);
            Assert.That((Teinte(), trait.resolvedStyle.borderBottomWidth), Is.EqualTo((refus ? Danger : Trait, pseudo ? 3f : 0f)));

            champ.Saisie.Focus();
            yield return MiseEnPage();
            Assert.That((Teinte(), trait.resolvedStyle.borderBottomWidth), Is.EqualTo((refus ? Danger : Accent, pseudo ? 3f : 0f)));
            Assert.That((trait.worldBound, champ.Saisie.worldBound, texte.worldBound), Is.EqualTo(places));
        }

        // Une panne ne refuse rien : le contour reste celui du repos (décision 7 de #251).
        [UnityTest]
        public IEnumerator Une_panne_laisse_le_contour_au_repos()
        {
            _code.Afficher("Pas de réseau.", IconeDeMessage.Avertissement);
            yield return MiseEnPage();
            Contour.customStyle.TryGetValue(CouleurDuContour, out var teinte);
            Assert.That(ColorUtility.ToHtmlStringRGB(teinte), Is.EqualTo(Trait));
        }

        // La pointe du champ entre de 16 ou 18 dp dans la flèche, moins les 4 dp qui les séparent ; les deux cibles sont à 8 dp (spec UX §1.9).
        [UnityTest]
        public IEnumerator La_fleche_s_emboite_a_4_dp_de_la_pointe_et_les_cibles_sont_a_8_dp([Values(360, 461)] int largeur)
        {
            Redimensionner(new Vector2Int(largeur, 800));
            yield return Regler(_ => { });
            var (avancee, hauteur) = largeur == 360 ? (16f, 60f) : (18f, 66f);
            var (champ, fleche, saisie) = (Contour.worldBound, _code.Fleche.worldBound, _code.Saisie.worldBound);
            Assert.That((champ.height, fleche.height, champ.y), Is.EqualTo((hauteur, hauteur, fleche.y)));
            Assert.That((champ.x, fleche.xMax), Is.EqualTo((20f, largeur - 20f)));
            Assert.That(fleche.x + avancee - champ.xMax, Is.EqualTo(4f), "du bout du champ au creux de la flèche");
            Assert.That(champ.xMax - avancee - saisie.xMax, Is.EqualTo(4f), "les 4 derniers dp du champ ne se touchent pas");
            Assert.That((fleche.x - saisie.xMax, fleche.x - Coller.xMax), Is.EqualTo((8f, 8f)));
            Assert.That(Coller.center.y, Is.EqualTo(champ.center.y));
        }

        // Le code en entier, tapé ou non : la flèche ne descend pas à la sixième lettre (spec UX §1.2, « Un repli se mesure »).
        [UnityTest]
        public IEnumerator La_fleche_passe_dessous_quand_le_code_n_a_plus_sa_place_a_cote([Values(1f, 1.3f, 1.5f, 2f)] float echelle, [ValueSource(nameof(Tailles))] Vector2Int taille, [Values] bool tape)
        {
            _code.Saisie.value = tape ? "WWWWWW" : "";
            Redimensionner(taille);
            yield return Regler(systeme => systeme.EchelleDePolice = echelle);
            var (champ, fleche) = (Contour.worldBound, _code.Fleche.worldBound);
            var dessous = echelle >= 1.5f && taille.x == 360 || echelle == 2f && taille.x == 411;
            Assert.That(fleche.y, Is.EqualTo(dessous ? champ.yMax + 8f : champ.y));
            Assert.That(fleche.xMax, Is.EqualTo(taille.x - 20f), "à droite");
        }

        // Dessous, la flèche ne suffit pas toujours : à 200 %, la ligne d'un petit écran ne porte pas le code entier.
        [UnityTest]
        public IEnumerator Le_code_finit_avant_coller_et_ne_rapetisse_que_de_ce_qu_il_faut([Values(320, 360, 411)] int largeur, [Values(1f, 1.3f, 1.5f, 2f)] float echelle, [Values] bool tape)
        {
            _code.Saisie.value = tape ? "WWWWWW" : "";
            Redimensionner(new Vector2Int(largeur, 800));
            yield return Regler(systeme => systeme.EchelleDePolice = echelle);
            var corps = Texte.resolvedStyle.fontSize;
            var vide = Coller.xMin - (Texte.worldBound.x + (6f * 0.90f - 0.30f) * corps);
            Assert.That(vide, Is.GreaterThanOrEqualTo(0f));
            Assert.That(corps, Is.LessThanOrEqualTo(24f * echelle));
            Assert.That(corps < 24f * echelle, Is.EqualTo(echelle == 2f && largeur < 411), "là seulement");
            if (corps < 24f * echelle)
                Assert.That(vide, Is.LessThan(Pixel), "pas plus petit qu'il ne faut");
            Assert.That(Traits[5].worldBound.width, Is.EqualTo(0.56f * corps).Within(Pixel), "les traits à la taille des lettres");

            yield return Regler(systeme => systeme.EchelleDePolice = 1f);
            Assert.That(Texte.resolvedStyle.fontSize, Is.EqualTo(24f), "la place revenue, sa taille aussi");
        }

        // Une fenêtre plus étroite que « Coller » et ses marges.
        [UnityTest]
        public IEnumerator Sans_aucune_place_le_code_garde_sa_taille()
        {
            Redimensionner(new Vector2Int(100, 800));
            yield return Regler(_ => { });
            Assert.That(Texte.resolvedStyle.fontSize, Is.EqualTo(24f));
        }

        [UnityTest]
        public IEnumerator Chaque_lettre_prend_la_place_de_son_trait([Values(1f, 2f)] float echelle)
        {
            yield return Regler(systeme => systeme.EchelleDePolice = echelle);
            Assert.That(Traits.Length, Is.EqualTo(6));
            Assert.That(Traits.Select(trait => trait.visible), Is.All.True);
            var corps = Texte.resolvedStyle.fontSize;
            Assert.That((Mathf.Round(Traits[0].worldBound.height), ColorUtility.ToHtmlStringRGB(Traits[0].resolvedStyle.backgroundColor)), Is.EqualTo((2f * echelle, Trait)));

            _code.Saisie.value = "K7MQ";
            yield return MiseEnPage();
            Assert.That(Traits.Select(trait => trait.visible), Is.EqualTo(new[] { false, false, false, false, true, true }));
            // Le milieu de chaque trait, sous celui de sa lettre.
            for (var rang = 0; rang < 6; rang++)
                Assert.That(Traits[rang].worldBound.center.x, Is.EqualTo(Texte.worldBound.x + (rang * 0.90f + 0.30f) * corps).Within(1.5f), $"trait {rang}");

            _code.Code = "";
            Assert.That(Traits.Select(trait => trait.visible), Is.All.True);
        }

        // Collé clavier ouvert, le code se corrige par sa fin. La frappe d'avant, filtrée ou non, n'y
        // ramène pas le curseur.
        [UnityTest]
        public IEnumerator Un_code_remis_met_le_curseur_a_sa_fin([Values("K", "k")] string frappe)
        {
            yield return MiseEnPage();
            _code.Saisie.Focus();
            _code.Saisie.value = frappe;
            _code.Code = "K7MP2Q";
            yield return MiseEnPage();
            Assert.That((_code.Saisie.cursorIndex, _code.Saisie.selectIndex), Is.EqualTo((6, 6)));
        }

        [UnityTest]
        public IEnumerator Le_lecteur_d_ecran_lit_la_valeur_affichee_et_non_la_frappe_brute()
        {
            var hierarchie = new AccessibilityHierarchy();
            _code.AjouterA(hierarchie);
            _code.Saisie.value = "k7m";
            yield return null;
            Assert.That((_code.Saisie.value, hierarchie.rootNodes[0].value), Is.EqualTo(("K7M", "K7M")));
        }

        // À longueur égale, le filtre ne touche pas à la sélection.
        [UnityTest]
        public IEnumerator Une_majuscule_garde_la_selection()
        {
            yield return Poser("K7M", 3, 1);
            _code.Saisie.value = "k7q";
            Assert.That((_code.Code, _code.Saisie.cursorIndex, _code.Saisie.selectIndex), Is.EqualTo(("K7Q", 3, 1)));
        }

        // Un tiret tapé après « K7 », puis une lettre de trop dans un code complet.
        [UnityTest]
        public IEnumerator Un_caractere_ecarte_au_milieu_laisse_le_curseur_a_sa_place([Values] bool refus)
        {
            yield return Poser(refus ? "K7MP2Q" : "K7M", 3, 3);
            _code.Saisie.value = refus ? "K7XMP2Q" : "K7-M";
            Assert.That((_code.Code, _code.Saisie.cursorIndex, _code.Saisie.selectIndex), Is.EqualTo((refus ? "K7MP2Q" : "K7M", 2, 2)));
        }

        IEnumerator Poser(string code, int curseur, int selection)
        {
            yield return MiseEnPage();
            _code.Saisie.Focus();
            _code.Saisie.value = code;
            yield return MiseEnPage();
            _code.Saisie.SelectRange(curseur, selection);
        }

        // ─── L'accord avec le clavier logiciel ──────────────────────────────────────────────────────────

        // Un clavier ouvert, que le relevé rend au champ toutes les 100 ms, coupé à sa longueur maximale comme le fait
        // Unity ; les textes que le champ y écrit.
        string _clavier;
        readonly List<string> _ecrits = new List<string>();

        IVisualElementScheduledItem Ouvrir(ChampDeSaisie champ, string clavier)
        {
            _clavier = clavier;
            _ecrits.Clear();
            champ.Saisie.LireLeClavier = () => _clavier;
            champ.Saisie.EcrireAuClavier = texte => _ecrits.Add(_clavier = texte);
            void Relever() => champ.Saisie.value = champ.Saisie.maxLength < 0 ? _clavier : _clavier.Substring(0, Mathf.Min(_clavier.Length, champ.Saisie.maxLength));
            Relever();
            return champ.Saisie.schedule.Execute(Relever).Every(100);
        }

        static readonly (bool Pseudo, string Avant, string Clavier, string Ecrit)[] Frappes =
        {
            (false, "", "ld", null),
            (false, "K7MP2Q", "k7mp2q", null),
            (false, "K7", "K7-", "K7"),
            (false, "K7MP2Q", "K7XMP2Q", "K7MP2Q"),
            (true, "", "Alexandre", null),
            (true, "", "ABCDEFGHIJKLMNOPQ", "ABCDEFGHIJKLMNOP"),
        };

        // Au clavier resterait sinon un caractère invisible, qu'effacer toucherait d'abord.
        [UnityTest]
        public IEnumerator Le_texte_retenu_ne_s_ecrit_au_clavier_qu_une_fois_et_d_une_autre_longueur([ValueSource(nameof(Frappes))] (bool Pseudo, string Avant, string Clavier, string Ecrit) cas)
        {
            var champ = cas.Pseudo ? new ChampDuPseudo(Textes.Fr) : (ChampDeSaisie)_code;
            Calques[Calque.Ecran].Add(champ);
            champ.Saisie.value = cas.Avant;
            yield return MiseEnPage();
            Ouvrir(champ, cas.Clavier);
            yield return Attendre(0.3f);
            Assert.That(_ecrits, Is.Empty, "pas avant le délai");
            yield return Attendre(1.5f);
            Assert.That(_ecrits, Is.EqualTo(cas.Ecrit == null ? new string[0] : new[] { cas.Ecrit }));
        }

        [UnityTest]
        public IEnumerator Une_frappe_repousse_l_ecriture_au_clavier()
        {
            yield return MiseEnPage();
            Ouvrir(_code, "K7-");
            yield return Attendre(0.3f);
            _clavier = "K7-M";
            yield return Attendre(0.3f);
            Assert.That(_ecrits, Is.Empty);
            yield return Attendre(0.6f);
            Assert.That(_ecrits, Is.EqualTo(new[] { "K7M" }));
        }

        [UnityTest]
        public IEnumerator Un_clavier_revenu_a_la_longueur_du_texte_ne_recoit_rien()
        {
            yield return MiseEnPage();
            Ouvrir(_code, "K7-");
            yield return Attendre(0.3f);
            _clavier = "K7";
            yield return Attendre(1f);
            Assert.That(_ecrits, Is.Empty);
        }

        // Une frappe entre le dernier relevé et la fin du délai, ou un toucher du champ.
        [UnityTest]
        public IEnumerator Une_frappe_pas_encore_relevee_n_est_pas_ecrasee([Values] bool toucher)
        {
            yield return MiseEnPage();
            Ouvrir(_code, "K7-").Pause();
            _clavier = "K7-M";
            if (toucher)
                Doigt.Poser(_code.panel, _code.Saisie.worldBound.center);
            yield return Attendre(1f);
            Assert.That(_ecrits, Is.Empty);
        }

        [UnityTest]
        public IEnumerator Un_code_remis_annule_l_ecriture_en_attente()
        {
            yield return MiseEnPage();
            Ouvrir(_code, "K7-");
            _code.Code = "K7MP2Q";
            yield return Attendre(1f);
            Assert.That(_ecrits, Is.EqualTo(new[] { "K7MP2Q" }));
        }

        // Unity copie au clavier la place touchée, qui est celle du texte affiché : les deux textes sont les mêmes d'abord,
        // casse comprise, sans quoi le relevé déplacerait la sélection sous le doigt.
        [UnityTest]
        public IEnumerator Un_toucher_accorde_le_clavier_avant_d_y_poser_le_curseur([Values("K7-M", "k7m")] string clavier)
        {
            yield return MiseEnPage();
            Ouvrir(_code, clavier);
            Doigt.Poser(_code.panel, _code.Saisie.worldBound.center);
            Assert.That(_ecrits, Is.EqualTo(new[] { "K7M" }));
            Doigt.Lever(_code.panel, _code.Saisie.worldBound.center);
            Doigt.Poser(_code.panel, _code.Saisie.worldBound.center);
            Assert.That(_ecrits.Count, Is.EqualTo(1), "rien à accorder");
        }

        // Une suggestion du clavier, à la casse près : le pseudo la garde.
        [UnityTest]
        public IEnumerator Un_toucher_n_annule_pas_une_majuscule_du_pseudo_pas_encore_relevee()
        {
            var pseudo = new ChampDuPseudo(Textes.Fr);
            Calques[Calque.Ecran].Add(pseudo);
            pseudo.Dimensionner(360f);
            yield return MiseEnPage();
            Ouvrir(pseudo, "alex").Pause();
            _clavier = "Alex";
            Doigt.Poser(pseudo.panel, pseudo.Saisie.worldBound.center);
            Assert.That(_ecrits, Is.Empty);
        }

        // type-mono (spec UX §1.2, §1.7) : 24 / 30, tout caractère à la même chasse, de 0,60 em plus 0,30 em d'interlettrage.
        [UnityTest]
        public IEnumerator Le_code_se_saisit_en_chasse_fixe_interlettree([Values(1f, 2f)] float police)
        {
            // Assez large pour qu'il ne rapetisse pas.
            Redimensionner(Tailles[2]);
            yield return Regler(systeme => systeme.EchelleDePolice = police);
            float Largeur(string texte) => Texte.MesurerSurUneLigne(texte).x;

            Assert.That((Texte.resolvedStyle.fontSize, Texte.MesurerSurUneLigne("K").y), Is.EqualTo((24f * police, 30f * police)));
            Assert.That(Largeur("WWWWWW"), Is.EqualTo(Largeur("JJJJJJ")));
            Assert.That(Largeur("K7MP2Q") - Largeur("K7M"), Is.EqualTo(3f * 0.90f * 24f * police).Within(1.5f));
        }
    }
}
