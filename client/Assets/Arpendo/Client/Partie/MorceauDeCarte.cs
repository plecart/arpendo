using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Carte;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Carte;
using Unity.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// Le morceau de carte de la page des couleurs (spec UX §5.3) : un quartier de Paris entre l'anneau et l'œuf du
    /// signe vu de près, dont trois tuiles prennent la couleur choisie. Il se pose sur le carré du signe, comme
    /// <see cref="Forme"/>, et suit le mode à chaud. Un décor, pour le toucher comme pour le lecteur d'écran, qui lit
    /// les pastilles.
    /// </summary>
    /// <remarks>
    /// Sa feuille de style lui donne son fichier, <c>--morceau-maillage</c>, celui qu'écrit
    /// <c>Formes/Outils~/preparer_quartier.py</c>, qui en dit le format. Le fichier ne porte que des surfaces ; leurs
    /// teintes sont celles de la carte du jeu, <see cref="CouleursDuFond"/> et <see cref="CouleursDesTuiles"/>.
    /// </remarks>
    public sealed class MorceauDeCarte : VisualElement
    {
        /// <summary>Ce que montre une couche du fichier, qui en porte le rang : l'ordre est celui de
        /// <c>preparer_quartier.py</c>. « Possédé » : dans les trois tuiles.</summary>
        public enum Surface
        {
            /// <summary>Le sol, sous tout le reste.</summary>
            Sol,

            /// <summary>L'eau.</summary>
            Eau,

            /// <summary>Les rues.</summary>
            Route,

            /// <summary>Les murs hors des trois tuiles.</summary>
            Mur,

            /// <summary>Les toits hors des trois tuiles.</summary>
            Toit,

            /// <summary>Le sol des trois tuiles.</summary>
            SolPossede,

            /// <summary>Leurs rues.</summary>
            RuePossedee,

            /// <summary>Le trait entre deux d'entre elles, au sol.</summary>
            TraitAuSol,

            /// <summary>Le même, dans la rue.</summary>
            TraitDansLaRue,

            /// <summary>Le bord de leur ensemble.</summary>
            Bord,

            /// <summary>Le cheveu qui finit ce bord.</summary>
            Cheveu,

            /// <summary>Leurs murs.</summary>
            MurPossede,

            /// <summary>Leurs toits.</summary>
            ToitPossede,
        }

        static readonly CustomStyleProperty<TextAsset> Fichier = new CustomStyleProperty<TextAsset>("--morceau-maillage");

        TextAsset _fichier;
        int? _colorId;

        /// <summary>Le morceau de carte, sans couleur choisie : les trois tuiles sont libres.</summary>
        public MorceauDeCarte()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("morceau-de-carte");
            generateVisualContent += Dessiner;
            RegisterCallback<CustomStyleResolvedEvent>(resolu => Suivre(resolu.customStyle));
            Systeme.Suivre(this, MarkDirtyRepaint);
        }

        /// <summary>Le <c>color_id</c> choisi, ou <c>null</c>.</summary>
        public int? ColorId
        {
            get => _colorId;
            set
            {
                if (value == _colorId)
                    return;
                _colorId = value;
                MarkDirtyRepaint();
            }
        }

        /// <summary>
        /// Les couches d'un morceau de carte, dans l'ordre où elles se dessinent, chacune avec le nombre de ses sommets, qui
        /// se suivent ; puis la forme qu'elles se partagent (<see cref="Forme.Lire(TextAsset)"/>).
        /// </summary>
        /// <exception cref="FormatException">Le fichier n'est pas un morceau de carte, ou il ne se dessine pas d'un
        /// seul maillage.</exception>
        public static ((Surface Surface, int Sommets)[] Couches, NativeArray<float> Places, NativeArray<int> Indices) Lire(TextAsset fichier)
        {
            var mots = Forme.Mots(fichier);
            var nombre = mots[0];
            if (nombre < 1 || nombre > (mots.Length - 1) / 2)
                throw Forme.MalFormee(fichier, $"{nombre} couches");
            var couches = Enumerable.Range(0, nombre).Select(rang => (Surface: (Surface)mots[1 + 2 * rang], Sommets: mots[2 + 2 * rang])).ToArray();
            var (places, indices) = Forme.Lire(fichier, 1 + 2 * nombre);
            if (couches.Any(couche => !Enum.IsDefined(typeof(Surface), couche.Surface) || couche.Sommets < 3) || couches.Sum(couche => (long)couche.Sommets) != places.Length / 2)
                throw Forme.MalFormee(fichier, $"des couches [{string.Join(", ", couches)}] pour {places.Length / 2} sommets");
            return (couches, places, indices);
        }

        /// <summary>
        /// La teinte d'une surface. Sans couleur choisie, les trois tuiles sont libres : leurs immeubles ont les teintes du
        /// fond, et ce que leur territoire peint au sol est transparent.
        /// </summary>
        /// <param name="surface">La surface.</param>
        /// <param name="colorId">Le <c>color_id</c> choisi, ou <c>null</c>.</param>
        /// <param name="sombre">Vrai pour le mode sombre.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="colorId"/> n'est pas dans la palette, ou
        /// <paramref name="surface"/> n'a pas de teinte.</exception>
        public static Color Teinte(Surface surface, int? colorId, bool sombre)
        {
            Color DuFond(SurfaceDuFond fond) => FondDeCarte.Couleur(CouleursDuFond.Hexadecimale(fond, sombre));
            Color DeLaTuile(AplatDeTuile aplat, bool trait = false) => FondDeCarte.Couleur(CouleursDesTuiles.Aplat(aplat, colorId, sombre, trait));

            return surface switch
            {
                Surface.Sol => DuFond(SurfaceDuFond.Sol),
                Surface.Eau => DuFond(SurfaceDuFond.Eau),
                Surface.Route => DuFond(SurfaceDuFond.Route),
                Surface.Mur => DuFond(SurfaceDuFond.Mur),
                Surface.Toit => DuFond(SurfaceDuFond.ToitLibre),
                Surface.MurPossede => colorId == null ? DuFond(SurfaceDuFond.Mur) : DeLaTuile(AplatDeTuile.Mur),
                Surface.ToitPossede => colorId == null ? DuFond(SurfaceDuFond.ToitLibre) : DeLaTuile(AplatDeTuile.Toit),
                _ when colorId == null => Color.clear,
                Surface.SolPossede => DeLaTuile(AplatDeTuile.Sol),
                Surface.RuePossedee => DeLaTuile(AplatDeTuile.Rue),
                Surface.TraitAuSol => DeLaTuile(AplatDeTuile.Sol, trait: true),
                Surface.TraitDansLaRue => DeLaTuile(AplatDeTuile.Rue, trait: true),
                Surface.Bord => FondDeCarte.Couleur(CouleursDesTuiles.Bord(colorId, sombre)),
                Surface.Cheveu => FondDeCarte.Couleur(CouleursDesTuiles.Cheveu(sombre)),
                _ => throw new ArgumentOutOfRangeException(nameof(surface), surface, "Cette surface n'a pas de teinte."),
            };
        }

        void Suivre(ICustomStyle style)
        {
            if (!style.TryGetValue(Fichier, out var fichier))
                throw new InvalidOperationException($"« {string.Join(" ", GetClasses())} » : aucun fichier à {Fichier.name}.");
            if (fichier == _fichier)
                return;
            // Un fichier mal formé se dit ici, et non à chaque dessin.
            Lire(fichier);
            _fichier = fichier;
            MarkDirtyRepaint();
        }

        void Dessiner(MeshGenerationContext contexte)
        {
            if (_fichier == null)
                return;
            var (couches, places, indices) = Lire(_fichier);
            var teintes = couches.SelectMany(couche => Enumerable.Repeat(Teinte(couche.Surface, _colorId, Systeme.Courant.ModeSombre), couche.Sommets)).ToArray();
            Forme.Dessiner(contexte, contentRect.width, places, indices, sommet => teintes[sommet]);
        }
    }
}
