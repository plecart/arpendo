using System;
using System.Collections.Generic;

namespace Arpendo.Domaine.Carte
{
    /// <summary>Le trait que porte un côté d'une tuile dessinée (spec UX §3.3).</summary>
    public enum TraitDeTuile
    {
        /// <summary>Rien : d'une tuile à prendre à une tuile possédée, dont le bord est déjà tracé.</summary>
        Rien,

        /// <summary>Le trait presque invisible entre deux tuiles d'un même joueur.</summary>
        Interne,

        /// <summary>Le bord d'un territoire, face à un autre joueur ou à une tuile libre.</summary>
        Bord,

        /// <summary>Le tireté d'une tuile à prendre, face à une tuile libre, elle-même à prendre ou non.</summary>
        Tirete,
    }

    /// <summary>Une tuile à dessiner : possédée, ou à prendre.</summary>
    public sealed class TuileDessinee
    {
        internal TuileDessinee(
            ulong tuile, bool aPrendre, int? colorId, IReadOnlyList<(float Est, float Nord)> sommets, IReadOnlyList<TraitDeTuile> traits)
        {
            Tuile = tuile;
            APrendre = aPrendre;
            ColorId = colorId;
            Sommets = sommets;
            Traits = traits;
        }

        /// <summary>L'index H3 de la tuile.</summary>
        public ulong Tuile { get; }

        /// <summary>Vrai pour une tuile libre qui touche mon territoire ; faux pour une tuile possédée.</summary>
        public bool APrendre { get; }

        /// <summary>Le <c>color_id</c> du propriétaire ; <c>null</c> si la couleur manque, ou si la tuile est à
        /// prendre.</summary>
        public int? ColorId { get; }

        /// <summary>Les sommets, dans l'ordre du contour, en mètres Mercator depuis
        /// <see cref="PaquetDeTuiles.Origine"/> : six, ou cinq pour un pentagone.</summary>
        public IReadOnlyList<(float Est, float Nord)> Sommets { get; }

        /// <summary>Le trait de chaque côté ; le premier va du premier sommet au deuxième.</summary>
        public IReadOnlyList<TraitDeTuile> Traits { get; }
    }

    /// <summary>Les tuiles à dessiner ensemble, dans un seul maillage.</summary>
    public sealed class PaquetDeTuiles
    {
        internal PaquetDeTuiles(PointDeCarte origine, IReadOnlyList<TuileDessinee> tuiles)
        {
            Origine = origine;
            Tuiles = tuiles;
        }

        /// <summary>Le point d'où se mesurent les sommets : l'un d'eux. Il peut changer d'une reconstruction à l'autre.
        /// Sans tuile, il ne veut rien dire.</summary>
        public PointDeCarte Origine { get; }

        /// <summary>Les tuiles, possédées et à prendre ; aucune quand le paquet s'est vidé.</summary>
        public IReadOnlyList<TuileDessinee> Tuiles { get; }

        /// <summary>L'origine, vue du centre de la caméra, par le plus court chemin en longitude.</summary>
        /// <param name="centre">Le centre de la vue.</param>
        /// <returns>Le décalage, en mètres Mercator.</returns>
        public (double Est, double Nord) DepuisLeCentre(PointDeCarte centre) => PointMercator.De(centre).Vers(PointMercator.De(Origine));
    }
}
