using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Arpendo.Client.Partie;
using NUnit.Framework;
using UnityEngine;

namespace Arpendo.Client.Tests.Partie
{
    /// <summary>Le tracé de l'horizon et son cadrage (spec UX §6).</summary>
    public class HorizonTests
    {
        // Celui du dessin validé, nombre par nombre.
        [Test]
        public void Le_trace_est_celui_du_dessin_valide()
        {
            var dessin = File.ReadAllText(Path.Combine(Application.dataPath, "../../documents/audit-visuel/directions/g/etats/leve.js"));
            float[] Nombres(string motif) => Regex.Matches(dessin, motif).Cast<Match>().SelectMany(trouve => Regex.Matches(trouve.Groups[1].Value, @"[\d.]+").Cast<Match>())
                .Select(nombre => float.Parse(nombre.Value, CultureInfo.InvariantCulture)).ToArray();

            Assert.That(Nombres(@"const VILLAGE = \[(.*)\];"), Is.EqualTo(Horizon.Village.SelectMany(maison => new[] { maison.X, maison.Y, maison.Largeur, maison.Toit })));
            Assert.That(Nombres(@"colline\(""[\w-]+"", ([^)]*)\)"), Is.EqualTo(Horizon.Collines.SelectMany(colline => new[] { colline.Y, colline.Ampleur, colline.Longueur, colline.Phase })));
            Assert.That(Nombres(@"soleil\((\d[^)]*)\)"), Is.EqualTo(new[] { Horizon.Soleil.Centre.x, Horizon.Soleil.Centre.y, Horizon.Soleil.Rayon }));
            Assert.That(Nombres(@"viewBox=""0 0 ([^""]*)"""), Is.EqualTo(new[] { Horizon.Cadre.x, Horizon.Cadre.y }));
        }

        // Le cadre, de 460 × 480, couvre toujours la place : centré, ou posé sur son bas.
        [TestCase(460f, 240f, 1f, 0f, -120f, -240f)]
        [TestCase(230f, 480f, 1f, -115f, 0f, 0f)]
        [TestCase(920f, 480f, 2f, 0f, -240f, -480f)]
        public void Il_se_rogne_sans_se_deformer(float largeur, float hauteur, float echelle, float x, float yCentre, float yAuBas)
        {
            Assert.That(Horizon.Cadrer(new Vector2(largeur, hauteur), auBas: false), Is.EqualTo((echelle, new Vector2(x, yCentre))));
            Assert.That(Horizon.Cadrer(new Vector2(largeur, hauteur), auBas: true), Is.EqualTo((echelle, new Vector2(x, yAuBas))));
        }
    }
}
