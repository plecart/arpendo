using System;
using System.Globalization;
using System.Linq;
using Arpendo.Domaine.Carte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Carte
{
    /// <summary>
    /// Le contour et les voisines d'une tuile, contre h3-py 4.5.1, la liaison Python du cœur C de H3 (ADR client-10
    /// et client-11). Ce fichier tourne par <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de
    /// NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class GrilleH3Tests
    {
        // Un centimètre au sol. Relevé le 30 décembre 2026 : 0 m d'écart sous .NET, 3 nm au plus sur un téléphone
        // ARM64 en IL2CPP.
        const double ToleranceEnMetres = 0.01;

        const double MetresParDegre = 111320;

        // Les tuiles des six positions publiques (PositionsPubliques.kt), et un pentagone. Par tuile : son index, ses
        // sommets dans l'ordre, « latitude,longitude », et ses voisines triées. Écrit le 30 décembre 2026 par :
        // uv run --no-project --with h3==4.5.1 python -I -c "import h3; [print(t, *(f'{la!r},{lo!r}' for la, lo in
        // h3.cell_to_boundary(t)), '|', *sorted(h3.grid_ring(t))) for t in ['8a1fb4662b17fff', '8a1fb46741affff',
        // '8a3968152af7fff', '8a754e64992ffff', '8a9b5dc4608ffff', '8abe0e35c097fff', h3.get_pentagons(10)[0]]]"
        static readonly TestCaseData[] SelonH3Py =
        {
            // place de la République, Paris
            new TestCaseData("8a1fb4662b17fff",
                "48.86803965795678,2.3630514837722445 48.867876115578255,2.3621492745697106 48.86723264799815,2.3619596142544905 " +
                "48.86675272890454,2.3626721499423504 48.866916273048666,2.3635743390893458 48.867559734520775,2.36376401260373",
                "8a1fb466284ffff 8a1fb4662b07fff 8a1fb4662b1ffff 8a1fb4662b37fff 8a1fb4662ba7fff 8a1fb4662baffff"),
            // tour Eiffel, Paris
            new TestCaseData("8a1fb46741affff",
                "48.85880491740105,2.2954197806604184 48.85864074099212,2.2945172898214086 48.85799689831138,2.2943282533775076 " +
                "48.85751723813996,2.2950416945384027 48.85768141629532,2.2959441653290633 48.85832525287563,2.2961332150068987",
                "8a1fb4674037fff 8a1fb4674117fff 8a1fb467411ffff 8a1fb4674187fff 8a1fb467418ffff 8a1fb46741a7fff"),
            // Vieux-Port, Marseille
            new TestCaseData("8a3968152af7fff",
                "43.29575335237895,5.373927514205737 43.295077783352035,5.373723035480993 43.29464849057382,5.374407155751499 " +
                "43.29489476432743,5.375295762133341 43.29557033534864,5.375500255604919 43.29599963062201,5.374816127947872",
                "8a3968152a1ffff 8a3968152a8ffff 8a3968152aaffff 8a3968152ac7fff 8a3968152ad7fff 8a3968152ae7fff"),
            // équateur et méridien d'origine
            new TestCaseData("8a754e64992ffff",
                "-0.0003110395176352933,9.806126222314894e-05 0.00026626290595554715,0.0003741973147521605 0.0007576327032710173,8.627706882816921e-05 " +
                "0.000671700987757139,-0.0004777735036915881 9.440443960641674e-05,-0.0007539067834208546 -0.00039696626844616504,-0.00046599226345802783",
                "8a754e649907fff 8a754e64990ffff 8a754e649927fff 8a754e649977fff 8a754e64d2d7fff 8a754e64d2dffff"),
            // près de l'antiméridien
            new TestCaseData("8a9b5dc4608ffff",
                "-16.500452343478194,179.9903168113241 -16.499982268779977,179.9908317676073 -16.49933573074739,179.99071657615355 " +
                "-16.499159269644366,179.99008643674588 -16.49962933969126,179.9895714860155 -16.500275875492473,179.98968666914",
                "8a9b5dc46087fff 8a9b5dc4609ffff 8a9b5dc460affff 8a9b5dc460d7fff 8a9b5dc460f7fff 8a9b5dc46727fff"),
            // Sydney Opera House
            new TestCaseData("8abe0e35c097fff",
                "-33.85692534014696,151.21589525652166 -33.856179888753026,151.2160055709213 -33.85572803067509,151.21528404704472 " +
                "-33.85602161813879,151.2144522057616 -33.856767067401364,151.2143418780231 -33.85721893133166,151.21506340490646",
                "8abe0e35c087fff 8abe0e35c09ffff 8abe0e35c0b7fff 8abe0e35c467fff 8abe0e35c46ffff 8abe0e35c54ffff"),
            // un pentagone
            new TestCaseData("8a0800000007fff",
                "64.69999735275726,10.535009942661112 64.69951595844509,10.535837785006152 64.69970366227061,10.537164904047005 " +
                "64.70030106997555,10.53715730445867 64.70048258430636,10.535825441165178",
                "8a0800000017fff 8a080000001ffff 8a0800000027fff 8a080000002ffff 8a0800000037fff"),
        };

        [TestCaseSource(nameof(SelonH3Py))]
        public void Le_contour_est_celui_de_h3_py_dans_le_meme_ordre(string tuile, string sommets, string voisines)
        {
            var attendus = sommets.Split(' ').Select(sommet => sommet.Split(',')
                .Select(degres => double.Parse(degres, CultureInfo.InvariantCulture)).ToArray()).ToArray();

            var contour = GrilleH3.Contour(Index(tuile));

            Assert.That(contour.Count, Is.EqualTo(attendus.Length));
            for (var rang = 0; rang < attendus.Length; rang++)
                Assert.That(EnMetres(contour[rang], attendus[rang][0], attendus[rang][1]), Is.LessThan(ToleranceEnMetres), $"sommet {rang}");
        }

        [TestCaseSource(nameof(SelonH3Py))]
        public void Les_voisines_sont_celles_de_h3_py(string tuile, string sommets, string voisines)
        {
            Assert.That(GrilleH3.Voisines(Index(tuile)), Is.EquivalentTo(voisines.Split(' ').Select(Index)));
        }

        [TestCase("0", Description = "rien")]
        [TestCase("871fb4662ffffff", Description = "la cellule parente, de résolution 7")]
        [TestCase("8b1fb4662b10fff", Description = "une cellule de résolution 11")]
        [TestCase("8a1fb4662b17ffe", Description = "un chiffre de trop")]
        [TestCase("ffffffffffffffff", Description = "tous les bits")]
        public void Ce_qui_n_est_pas_une_tuile_leve(string index)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GrilleH3.Contour(Index(index)));
            Assert.Throws<ArgumentOutOfRangeException>(() => GrilleH3.Voisines(Index(index)));
        }

        static ulong Index(string hexadecimal) => Convert.ToUInt64(hexadecimal, 16);

        static double EnMetres(PointDeCarte point, double latitude, double longitude)
        {
            var nord = (point.Latitude - latitude) * MetresParDegre;
            var est = (point.Longitude - longitude) * MetresParDegre * Math.Cos(latitude * Math.PI / 180);
            return Math.Sqrt(nord * nord + est * est);
        }
    }
}
