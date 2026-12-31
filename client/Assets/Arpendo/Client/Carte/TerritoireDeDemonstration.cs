#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Domaine.Carte;
using UnityEngine;

namespace Arpendo.Client.Carte
{
    /// <summary>
    /// Un territoire d'exemple autour de la vue de départ, et des captures qui s'y rejouent, pour l'arrêt visuel de #215 :
    /// dans l'éditeur et la build de développement, jamais en production. #230, qui branche les vraies tuiles, le retire :
    /// ce fichier, son test, son appel dans <see cref="EcranJeu"/>, son paragraphe de <c>client/README.md</c>, et l'accès
    /// d'<c>Arpendo.Client.Tests</c> au domaine (<c>Domaine/AssemblyInfo.cs</c>), qui ne sert qu'à ce test.
    /// </summary>
    public static class TerritoireDeDemonstration
    {
        /// <summary>Mon <c>color_id</c>, le bleu.</summary>
        public const int Moi = 7;

        /// <summary>Les tuiles qui se capturent, dans l'ordre : une à prendre, une d'un autre, une au cœur de mon
        /// territoire.</summary>
        public const ulong APrendre = 0x8a1fb4662b27fff, AUnAutre = 0x8a1fb4662a37fff, AuCoeur = 0x8a1fb4662b17fff;

        // En secondes : assez pour que le rendu se repose entre deux.
        const float Intervalle = 5f;

        // Les tuiles de chaque couleur, écrites le 30 décembre 2026 par la commande qui suit ; None : sans couleur.
        // uv run --no-project --with h3==4.5.1 python -I -c "import h3; c = '8a1fb4662b17fff'; i, j =
        // h3.cell_to_local_ij(c, c); [print(k, *(h3.local_ij_to_cell(c, i + a, j + b) for a, b in v)) for k, v in {
        // 1: [(4, 0), (5, 0)], 2: [(-1, 2), (-2, 1)], 3: [(-1, -2), (-2, -2), (-1, -3)], 4: [(0, -2), (0, -3)],
        // 5: [(-2, -1), (-3, -1)], 6: [(2, -3), (2, -4)], 7: [(0, 0), (1, 0), (1, 1), (0, 1), (-1, 0), (-1, -1), (0, -1)],
        // 8: [(3, -1), (4, -1)], 9: [(2, 0), (3, 0)], 10: [(2, 1), (3, 1)], None: [(1, -3)]}.items()]"
        static readonly (int? ColorId, ulong[] Tuiles)[] Proprietaires =
        {
            (1, new ulong[] { 0x8a1fb46604a7fff, 0x8a1fb466058ffff }),
            (2, new ulong[] { 0x8a1fb4662b97fff, 0x8a1fb4662b9ffff }),
            (3, new ulong[] { 0x8a1fb4662b0ffff, 0x8a1fb4662a27fff, 0x8a1fb4662b77fff }),
            (4, new ulong[] { 0x8a1fb4662b2ffff, 0x8a1fb46604dffff }),
            (5, new ulong[] { AUnAutre, 0x8a1fb4662a17fff }),
            (6, new ulong[] { 0x8a1fb46604e7fff, 0x8a1fb4660457fff }),
            (Moi, new ulong[]
            {
                AuCoeur, 0x8a1fb4662b37fff, 0x8a1fb466284ffff, 0x8a1fb4662ba7fff, 0x8a1fb4662baffff, 0x8a1fb4662b1ffff, 0x8a1fb4662b07fff,
            }),
            (8, new ulong[] { 0x8a1fb46604affff, 0x8a1fb4660417fff }),
            (9, new ulong[] { 0x8a1fb466049ffff, 0x8a1fb4660487fff }),
            (10, new ulong[] { 0x8a1fb466286ffff, 0x8a1fb4660497fff }),
            (null, new ulong[] { 0x8a1fb46604c7fff }),
        };

        /// <summary>Les tuiles possédées au départ.</summary>
        public static IReadOnlyList<EtatDeTuile> Depart { get; } =
            Proprietaires.SelectMany(proprietaire => proprietaire.Tuiles.Select(tuile => EtatDeTuile.Possedee(tuile, proprietaire.ColorId))).ToArray();

        /// <summary>Montre le territoire, puis y rejoue sans fin : les trois captures, la dernière après une perte sans
        /// animation, et le retour au départ, sans animation non plus. Une coroutine.</summary>
        /// <param name="carte">La carte affichée.</param>
        public static IEnumerator Rejouer(ICarte carte)
        {
            var etapes = new Action[]
            {
                () => carte.RemplacerLesTuiles(Moi, Depart),
                () => carte.CapturerLaTuile(APrendre),
                () => carte.CapturerLaTuile(AUnAutre),
                () => carte.ChangerLesTuiles(new[] { EtatDeTuile.Possedee(AuCoeur, 5) }),
                () => carte.CapturerLaTuile(AuCoeur),
            };
            while (true)
            {
                foreach (var etape in etapes)
                {
                    etape();
                    yield return new WaitForSecondsRealtime(Intervalle);
                }
            }
        }
    }
}
#endif
