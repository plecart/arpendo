using System;
using System.Globalization;
using Arpendo.Domaine.Partie;

namespace Arpendo.Domaine.Carte
{
    /// <summary>Une surface d'une tuile possédée, d'une seule teinte (spec UX §3.2 et §3.3).</summary>
    public enum AplatDeTuile
    {
        /// <summary>Le sol, eau comprise.</summary>
        Sol,

        /// <summary>Les routes et les chemins.</summary>
        Rue,

        /// <summary>Le toit d'un bâtiment.</summary>
        Toit,

        /// <summary>Le mur d'un bâtiment.</summary>
        Mur,
    }

    /// <summary>
    /// Les couleurs et les largeurs de la couche des tuiles (spec UX §3.3). Les teintes d'un joueur se tirent de
    /// <see cref="PaletteDesJoueurs"/> par mélange, sans copie. Les couleurs sont sous la forme <c>#RRVVBB</c>.
    /// </summary>
    /// <remarks>
    /// Le mélange est linéaire en sRVB, comme dans la maquette (<c>documents/audit-visuel/directions/g/carte_g.py</c>,
    /// <c>STYLES</c>), d'où viennent aussi les parts que la spec ne chiffre pas : les murs, et le tireté de nuit.
    /// </remarks>
    public static class CouleursDesTuiles
    {
        /// <summary>La largeur du bord de mon territoire, en dp.</summary>
        public const double LargeurDeMonBord = 3.6;

        /// <summary>La largeur du bord du territoire d'un autre, en dp.</summary>
        public const double LargeurDuBordDUnAutre = 3;

        /// <summary>La largeur du cheveu qui finit un bord, en dp.</summary>
        public const double LargeurDuCheveu = 0.7;

        /// <summary>La largeur du trait entre deux tuiles d'un même joueur, en dp.</summary>
        public const double LargeurDuTraitInterne = 0.5;

        /// <summary>La largeur du tireté d'une tuile à prendre, en dp.</summary>
        public const double LargeurDuTirete = 1.7;

        /// <summary>La largeur du bord d'une tuile capturée, au plus fort de sa pulsation, en dp : celle de la maquette
        /// (<c>BORD_QUI_PULSE</c>), à régler à l'arrêt visuel de #215.</summary>
        public const double LargeurDeLaPulsation = 8;

        const string Papier = "#FDFBF6";
        const string Encre = "#1A1D18";
        const string Craie = "#EDEAE0";
        const string Noir = "#101310";

        static readonly Style Jour = new Style
        {
            SansCouleur = "#C7C3B5",
            Sol = (Papier, 0.20m),
            Rue = (Papier, 0.18m),
            Mur = (Encre, 0.20m),
            Bord = (Encre, 0.42m),
            TraitInterne = (Encre, 0.10m),
            Tirete = (Craie, 0),
            Cheveu = Papier,
        };

        static readonly Style Nuit = new Style
        {
            SansCouleur = "#3A403A",
            Sol = (Noir, 0.25m),
            Rue = (Craie, 0.10m),
            Mur = (Noir, 0.32m),
            Bord = (Craie, 0.38m),
            TraitInterne = (Noir, 0.22m),
            Tirete = (Craie, 0.36m),
            Cheveu = Noir,
        };

        /// <summary>La teinte d'une surface.</summary>
        /// <param name="aplat">La surface.</param>
        /// <param name="colorId">Le <c>color_id</c> du propriétaire ; <c>null</c> si la couleur manque : <c>outline</c>
        /// (§1.5) la remplace.</param>
        /// <param name="sombre">Vrai pour le mode sombre.</param>
        /// <param name="sousLeTraitInterne">Vrai sous le trait qui sépare deux tuiles d'un même joueur.</param>
        /// <returns>La couleur.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="colorId"/> n'est pas dans la palette, ou
        /// <paramref name="aplat"/> n'a pas de couleur.</exception>
        public static string Aplat(AplatDeTuile aplat, int? colorId, bool sombre, bool sousLeTraitInterne = false)
        {
            var style = StyleDe(sombre);
            var joueur = style.CouleurDe(colorId);
            var teinte = aplat switch
            {
                AplatDeTuile.Sol => joueur.Meler(style.Sol),
                AplatDeTuile.Rue => joueur.Meler(style.Sol).Meler(style.Rue),
                AplatDeTuile.Toit => joueur,
                AplatDeTuile.Mur => joueur.Meler(style.Mur),
                _ => throw new ArgumentOutOfRangeException(nameof(aplat), aplat, "Cette surface n'a pas de couleur."),
            };
            return (sousLeTraitInterne ? teinte.Meler(style.TraitInterne) : teinte).EnHexadecimal();
        }

        /// <summary>Le bord d'un territoire.</summary>
        /// <param name="colorId">Le <c>color_id</c> du propriétaire, ou <c>null</c>, comme pour un aplat.</param>
        /// <param name="sombre">Vrai pour le mode sombre.</param>
        /// <returns>La couleur.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="colorId"/> n'est pas dans la palette.</exception>
        public static string Bord(int? colorId, bool sombre)
        {
            var style = StyleDe(sombre);
            return style.CouleurDe(colorId).Meler(style.Bord).EnHexadecimal();
        }

        /// <summary>Le cheveu qui finit un bord, du côté du voisin.</summary>
        /// <param name="sombre">Vrai pour le mode sombre.</param>
        /// <returns>La couleur.</returns>
        public static string Cheveu(bool sombre) => StyleDe(sombre).Cheveu;

        /// <summary>Le voile qui pâlit une tuile à prendre.</summary>
        /// <param name="maCouleur">Mon <c>color_id</c>.</param>
        /// <param name="sombre">Vrai pour le mode sombre.</param>
        /// <returns>La couleur, et son opacité, de 0 à 1.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="maCouleur"/> n'est pas dans la
        /// palette.</exception>
        public static (string Couleur, double Opacite) Paleur(int maCouleur, bool sombre)
        {
            var mienne = PaletteDesJoueurs.Hexadecimale(maCouleur);
            return sombre ? (mienne, 0.14) : (Papier, 0.55);
        }

        /// <summary>Le tireté qui borde une tuile à prendre.</summary>
        /// <param name="maCouleur">Mon <c>color_id</c>.</param>
        /// <param name="sombre">Vrai pour le mode sombre.</param>
        /// <returns>La couleur.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="maCouleur"/> n'est pas dans la
        /// palette.</exception>
        public static string Tirete(int maCouleur, bool sombre)
        {
            var style = StyleDe(sombre);
            return style.CouleurDe(maCouleur).Meler(style.Tirete).EnHexadecimal();
        }

        static Style StyleDe(bool sombre) => sombre ? Nuit : Jour;

        // Les mélanges d'un mode : ce qui se mêle à la couleur, et sa part.
        sealed class Style
        {
            public string SansCouleur, Cheveu;
            public (string Vers, decimal Part) Sol, Rue, Mur, Bord, TraitInterne, Tirete;

            public Teinte CouleurDe(int? colorId) =>
                Teinte.Lire(colorId is int connue ? PaletteDesJoueurs.Hexadecimale(connue) : SansCouleur);
        }

        // Une couleur en cours de mélange, arrondie à la fin seulement ; en decimal, pour que les demis tombent juste.
        readonly struct Teinte
        {
            readonly decimal rouge, vert, bleu;

            Teinte(decimal rouge, decimal vert, decimal bleu) => (this.rouge, this.vert, this.bleu) = (rouge, vert, bleu);

            public static Teinte Lire(string hexadecimale)
            {
                var valeur = int.Parse(hexadecimale.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                return new Teinte(valeur >> 16, valeur >> 8 & 0xFF, valeur & 0xFF);
            }

            public Teinte Meler((string Vers, decimal Part) melange)
            {
                var (vers, part) = (Lire(melange.Vers), melange.Part);
                return new Teinte(rouge + (vers.rouge - rouge) * part, vert + (vers.vert - vert) * part, bleu + (vers.bleu - bleu) * part);
            }

            public string EnHexadecimal() => $"#{Octet(rouge):X2}{Octet(vert):X2}{Octet(bleu):X2}";

            static int Octet(decimal canal) => (int)Math.Round(canal, MidpointRounding.AwayFromZero);
        }
    }
}
