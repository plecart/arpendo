using System;
using System.Linq;
using Arpendo.Domaine.Carte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Carte
{
    /// <summary>
    /// Les couleurs et les largeurs de la couche des tuiles (spec UX §3.3). Ce fichier tourne par <c>dotnet test</c> et
    /// en EditMode : il s'en tient au sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class CouleursDesTuilesTests
    {
        // Les couleurs attendues, calculées en fractions exactes le 31 décembre 2026 par ce script, sans h3 ni paquet
        // (python -I). Une ligne par couleur, d'abord celle qui remplace une couleur manquante, le jour puis la nuit :
        // sol, rue, toit et mur ; le bord ; les quatre premiers là où passe le trait interne ; le tireté de nuit.
        //     from fractions import Fraction as F
        //     rvb = lambda h: [int(h[i:i + 2], 16) for i in (0, 2, 4)]
        //     mix = lambda c, h, p: [x + (y - x) * F(p, 100) for x, y in zip(c, rvb(h))]
        //     hexa = lambda *cs: " ".join("#" + "".join(f"{int(x + F(1, 2)):02X}" for x in c) for c in cs)
        //     papier, encre, craie, noir = "FDFBF6", "1A1D18", "EDEAE0", "101310"
        //     joueurs = "E9878A BD3216 A6841D 97C425 007559 56C4CA 3B6DF4 BE85F9 773B95 EB31A5".split()
        //     for sans, s, r, m, b, t in [("C7C3B5", (papier, 20), (papier, 18), (encre, 30), (encre, 42), (encre, 10)),
        //                                 ("3A403A", (noir, 25), (craie, 10), (noir, 44), (craie, 38), (noir, 22))]:
        //         for c in map(rvb, [sans, *joueurs]):
        //             a = [mix(c, *s), mix(mix(c, *s), *r), c, mix(c, *m)]
        //             print(hexa(*a), "|", hexa(mix(c, *b)), "|", hexa(*(mix(x, *t) for x in a[:2]), *a[2:]), "|", hexa(mix(c, craie, 36)))

        [TestCase(null, false, "#D2CEC2 #DAD6CB #C7C3B5 #939186", "#7E7D73", "#BFBCB1 #C6C4B9 #C7C3B5 #939186")]
        [TestCase(1, false, "#ED9EA0 #F0AFAF #E9878A #AB6768", "#925A5A", "#D89192 #DAA0A0 #E9878A #AB6768")]
        [TestCase(2, false, "#CA5A43 #D37763 #BD3216 #8C2C17", "#792917", "#B8543F #C16E5C #BD3216 #8C2C17")]
        [TestCase(3, false, "#B79C48 #C4AD68 #A6841D #7C651C", "#6B591B", "#A88F44 #B39F60 #A6841D #7C651C")]
        [TestCase(4, false, "#ABCF4F #BAD76D #97C425 #729221", "#637E20", "#9DBD49 #AAC464 #97C425 #729221")]
        [TestCase(5, false, "#339078 #57A38F #007559 #085B46", "#0B503E", "#30846F #519683 #007559 #085B46")]
        [TestCase(6, false, "#77CFD3 #8FD7D9 #56C4CA #449295", "#3D7E7F", "#6EBDC0 #84C4C6 #56C4CA #449295")]
        [TestCase(7, false, "#6289F4 #7E9EF5 #3B6DF4 #3155B2", "#2D4B98", "#5B7FDE #7491DF #3B6DF4 #3155B2")]
        [TestCase(8, false, "#CB9DF8 #D4AEF8 #BE85F9 #8D66B6", "#79599B", "#B990E2 #C19FE2 #BE85F9 #8D66B6")]
        [TestCase(9, false, "#9261A8 #A57DB6 #773B95 #5B3270", "#502E61", "#865B9A #9773A7 #773B95 #5B3270")]
        [TestCase(10, false, "#EF59B5 #F176C1 #EB31A5 #AC2B7B", "#93296A", "#D953A5 #DC6EB0 #EB31A5 #AC2B7B")]
        [TestCase(null, true, "#303530 #424741 #3A403A #282C28", "#7E8179", "#292D29 #373B36 #3A403A #282C28")]
        [TestCase(1, true, "#B36A6C #B97777 #E9878A #8A5454", "#EBADAB", "#8F5757 #936160 #E9878A #8A5454")]
        [TestCase(2, true, "#922A15 #9B3D29 #BD3216 #712413", "#CF7863", "#752514 #7C3423 #BD3216 #712413")]
        [TestCase(3, true, "#81681A #8B752E #A6841D #645217", "#C1AB67", "#685518 #705F27 #A6841D #645217")]
        [TestCase(4, true, "#759820 #81A033 #97C425 #5C761C", "#B8D26C", "#5F7B1C #68812B #97C425 #5C761C")]
        [TestCase(5, true, "#045D47 #1B6B56 #007559 #074A39", "#5AA18C", "#074C3B #195747 #007559 #074A39")]
        [TestCase(6, true, "#45989C #55A0A2 #56C4CA #377678", "#8FD2D2", "#397B7D #468182 #56C4CA #377678")]
        [TestCase(7, true, "#3057BB #4365BF #3B6DF4 #284590", "#7F9DEC", "#294895 #385398 #3B6DF4 #284590")]
        [TestCase(8, true, "#9369BF #9C75C2 #BE85F9 #715392", "#D0ABF0", "#765698 #7D609B #BE85F9 #715392")]
        [TestCase(9, true, "#5D3174 #6C447F #773B95 #4A295A", "#A47EB2", "#4C2A5E #573966 #773B95 #4A295A")]
        [TestCase(10, true, "#B42A80 #BA3D89 #EB31A5 #8B2463", "#EC77BB", "#902567 #95346F #EB31A5 #8B2463")]
        public void Une_tuile_possedee_a_ses_teintes_par_mode(int? colorId, bool sombre, string aplats, string bord, string internes)
        {
            string[] Aplats(bool sousLeTraitInterne) =>
                new[] { AplatDeTuile.Sol, AplatDeTuile.Rue, AplatDeTuile.Toit, AplatDeTuile.Mur }
                    .Select(aplat => CouleursDesTuiles.Aplat(aplat, colorId, sombre, sousLeTraitInterne)).ToArray();

            Assert.That(Aplats(sousLeTraitInterne: false), Is.EqualTo(aplats.Split(' ')));
            Assert.That(Aplats(sousLeTraitInterne: true), Is.EqualTo(internes.Split(' ')));
            Assert.That(CouleursDesTuiles.Bord(colorId, sombre), Is.EqualTo(bord));
        }

        [TestCase(1, "#E9878A", "#EAABA9")]
        [TestCase(2, "#BD3216", "#CE745F")]
        [TestCase(3, "#A6841D", "#C0A963")]
        [TestCase(4, "#97C425", "#B6D268")]
        [TestCase(5, "#007559", "#559F8A")]
        [TestCase(6, "#56C4CA", "#8CD2D2")]
        [TestCase(7, "#3B6DF4", "#7B9AED")]
        [TestCase(8, "#BE85F9", "#CFA9F0")]
        [TestCase(9, "#773B95", "#A17AB0")]
        [TestCase(10, "#EB31A5", "#EC74BA")]
        public void Le_tirete_est_a_ma_couleur_eclaircie_la_nuit(int maCouleur, string jour, string nuit)
        {
            Assert.That(CouleursDesTuiles.Tirete(maCouleur, sombre: false), Is.EqualTo(jour));
            Assert.That(CouleursDesTuiles.Tirete(maCouleur, sombre: true), Is.EqualTo(nuit));
        }

        [Test]
        public void Une_tuile_a_prendre_palit_vers_le_papier_le_jour_vers_ma_couleur_la_nuit()
        {
            Assert.That(CouleursDesTuiles.Paleur(7, sombre: false), Is.EqualTo(("#FDFBF6", 0.55)));
            Assert.That(CouleursDesTuiles.Paleur(7, sombre: true), Is.EqualTo(("#3B6DF4", 0.14)));
        }

        [Test]
        public void Le_cheveu_est_clair_le_jour_et_sombre_la_nuit()
        {
            Assert.That(CouleursDesTuiles.Cheveu(sombre: false), Is.EqualTo("#FDFBF6"));
            Assert.That(CouleursDesTuiles.Cheveu(sombre: true), Is.EqualTo("#101310"));
        }

        [Test]
        public void Les_traits_ont_les_largeurs_de_la_spec()
        {
            Assert.That(CouleursDesTuiles.LargeurDeMonBord, Is.EqualTo(3.6));
            Assert.That(CouleursDesTuiles.LargeurDuBordDUnAutre, Is.EqualTo(3));
            Assert.That(CouleursDesTuiles.LargeurDuCheveu, Is.EqualTo(0.7));
            Assert.That(CouleursDesTuiles.LargeurDuTraitInterne, Is.EqualTo(0.8));
            Assert.That(CouleursDesTuiles.LargeurDuTirete, Is.EqualTo(1.2));
            Assert.That(CouleursDesTuiles.LargeurDeLaPulsation, Is.EqualTo(11));
        }

        [TestCase(0)]
        [TestCase(11)]
        public void Hors_de_la_palette_il_n_y_a_pas_de_couleur(int colorId)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CouleursDesTuiles.Aplat(AplatDeTuile.Toit, colorId, sombre: false));
            Assert.Throws<ArgumentOutOfRangeException>(() => CouleursDesTuiles.Bord(colorId, sombre: false));
            Assert.Throws<ArgumentOutOfRangeException>(() => CouleursDesTuiles.Tirete(colorId, sombre: false));
            Assert.Throws<ArgumentOutOfRangeException>(() => CouleursDesTuiles.Paleur(colorId, sombre: false));
        }

        // Une surface ajoutée sans sa couleur lève ici.
        [Test]
        public void Aucun_aplat_n_est_sans_couleur()
        {
            var aplats = Enum.GetValues(typeof(AplatDeTuile)).Cast<AplatDeTuile>().ToList();

            Assert.That(aplats.Select(aplat => CouleursDesTuiles.Aplat(aplat, 1, sombre: false)), Is.Unique);
            Assert.Throws<ArgumentOutOfRangeException>(() => CouleursDesTuiles.Aplat((AplatDeTuile)aplats.Count, 1, sombre: false));
        }
    }
}
