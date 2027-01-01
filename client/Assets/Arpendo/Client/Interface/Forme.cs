using System;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Une forme du dessin validé, d'une seule teinte, en maillage déjà triangulé (<c>Formes/</c>) : le relief de
    /// la page verte, la trame du signe vu de près. Elle se pose sur le carré du signe (<see cref="Signe"/>), en
    /// suit la taille, et en déborde. Un décor pour le lecteur d'écran.
    /// </summary>
    /// <remarks>
    /// Sa feuille de style lui donne son fichier, <c>--forme-maillage</c>, sa teinte, <c>--forme-teinte</c>, et
    /// son opacité, <c>--forme-opacite</c>, pleine par défaut. Le fichier est celui qu'écrit
    /// <c>Formes/Outils~/preparer_formes.py</c>, au format que dit <c>formes.py</c>, à côté. Elle ne se redessine que
    /// si sa taille, son fichier ou sa teinte change.
    /// </remarks>
    public sealed class Forme : VisualElement
    {
        /// <summary>Le nombre de sommets que <see cref="MeshGenerationContext.Allocate(int, int, Texture)"/> accepte.</summary>
        public const int SommetsAuPlus = ushort.MaxValue;

        // Le nombre de sommets et celui d'indices ouvrent le fichier ; tout y tient en mots de 4 octets.
        const int MotsDEnTete = 2;

        static readonly CustomStyleProperty<TextAsset> Fichier = new CustomStyleProperty<TextAsset>("--forme-maillage");
        static readonly CustomStyleProperty<Color> Teinte = new CustomStyleProperty<Color>("--forme-teinte");
        static readonly CustomStyleProperty<float> Opacite = new CustomStyleProperty<float>("--forme-opacite");

        (TextAsset Fichier, Color Teinte) _dessin;

        /// <param name="classe">La classe USS, qui donne son fichier et sa teinte.</param>
        public Forme(string classe)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("forme");
            AddToClassList(classe);
            generateVisualContent += Dessiner;
            RegisterCallback<CustomStyleResolvedEvent>(resolu => Suivre(resolu.customStyle));
        }

        /// <summary>
        /// Les places d'une forme, x puis y de chaque sommet, en côtés du carré du signe, et ses indices, trois par
        /// triangle. Rien n'est copié : les deux tableaux lisent le fichier.
        /// </summary>
        /// <exception cref="FormatException">Le fichier n'est pas une forme, ou elle ne se dessine pas d'un
        /// seul maillage.</exception>
        public static (NativeArray<float> Places, NativeArray<int> Indices) Lire(TextAsset fichier) => Lire(fichier, 0);

        /// <summary>La forme qui finit un fichier, derrière les <paramref name="debut"/> premiers mots.</summary>
        /// <exception cref="FormatException">Comme pour <see cref="Lire(TextAsset)"/>.</exception>
        internal static (NativeArray<float> Places, NativeArray<int> Indices) Lire(TextAsset fichier, int debut)
        {
            var mots = Mots(fichier);
            debut += MotsDEnTete;
            if (mots.Length < debut)
                throw MalFormee(fichier, $"{mots.Length} mots");
            var (sommets, indices) = (mots[debut - 2], mots[debut - 1]);
            if (sommets < 3 || sommets > SommetsAuPlus || indices < 3 || indices % 3 != 0)
                throw MalFormee(fichier, $"{sommets} sommets et {indices} indices");
            if (mots.Length != debut + 2L * sommets + indices)
                throw MalFormee(fichier, $"{mots.Length} mots pour {sommets} sommets et {indices} indices");
            var rangs = mots.GetSubArray(debut + 2 * sommets, indices);
            if (rangs.Any(rang => rang < 0 || rang >= sommets))
                throw MalFormee(fichier, "un indice hors des sommets");
            return (fichier.GetData<float>().GetSubArray(debut, 2 * sommets), rangs);
        }

        /// <summary>Le fichier en mots de 4 octets, un au moins.</summary>
        /// <exception cref="FormatException">Il est vide, ou un mot est coupé.</exception>
        internal static NativeArray<int> Mots(TextAsset fichier) =>
            fichier.dataSize > 0 && fichier.dataSize % sizeof(int) == 0 ? fichier.GetData<int>() : throw MalFormee(fichier, $"{fichier.dataSize} octets");

        internal static FormatException MalFormee(TextAsset fichier, string raison) =>
            new FormatException($"La forme « {fichier.name} » est mal formée : {raison}.");

        /// <summary>Dessine une forme sur un carré du signe de côté <paramref name="cote"/>, ses triangles dans leur
        /// ordre, chaque sommet à sa teinte.</summary>
        internal static void Dessiner(MeshGenerationContext contexte, float cote, NativeArray<float> places, NativeArray<int> indices, Func<int, Color> teinte)
        {
            if (!(cote > 0f))
                return;
            var maillage = contexte.Allocate(places.Length / 2, indices.Length);
            for (var i = 0; i < places.Length; i += 2)
                maillage.SetNextVertex(new Vertex { position = new Vector3(places[i] * cote, places[i + 1] * cote, Vertex.nearZ), tint = teinte(i / 2) });
            foreach (var indice in indices)
                maillage.SetNextIndex((ushort)indice);
        }

        void Suivre(ICustomStyle style)
        {
            if (!style.TryGetValue(Fichier, out var fichier))
                throw new InvalidOperationException($"« {string.Join(" ", GetClasses())} » : aucun fichier de forme à {Fichier.name}.");
            style.TryGetValue(Teinte, out var teinte);
            if (style.TryGetValue(Opacite, out var opacite))
                teinte.a = opacite;
            if ((fichier, teinte).Equals(_dessin))
                return;
            // Un fichier mal formé se dit ici, et non à chaque dessin.
            Lire(fichier);
            _dessin = (fichier, teinte);
            MarkDirtyRepaint();
        }

        void Dessiner(MeshGenerationContext contexte)
        {
            if (_dessin.Fichier == null)
                return;
            var (places, indices) = Lire(_dessin.Fichier);
            Dessiner(contexte, contentRect.width, places, indices, _ => _dessin.Teinte);
        }
    }
}
