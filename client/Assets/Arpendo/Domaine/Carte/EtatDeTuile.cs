using Arpendo.Domaine.Partie;

namespace Arpendo.Domaine.Carte
{
    /// <summary>Ce que devient une tuile : possédée, avec une couleur ou sans, ou libre.</summary>
    public readonly struct EtatDeTuile
    {
        EtatDeTuile(ulong tuile, bool possedee, int? colorId)
        {
            Tuile = tuile;
            EstPossedee = possedee;
            ColorId = colorId;
        }

        /// <summary>L'index H3 de la tuile.</summary>
        public ulong Tuile { get; }

        /// <summary>Vrai si la tuile a un propriétaire.</summary>
        public bool EstPossedee { get; }

        /// <summary>Le <c>color_id</c> du propriétaire ; <c>null</c> pour une tuile libre, ou dont la couleur
        /// manque.</summary>
        public int? ColorId { get; }

        /// <summary>Une tuile possédée.</summary>
        /// <param name="tuile">Son index H3.</param>
        /// <param name="colorId">Le <c>color_id</c> du propriétaire ; absent ou hors de la palette, la tuile est
        /// possédée, sans couleur.</param>
        /// <returns>Son état.</returns>
        public static EtatDeTuile Possedee(ulong tuile, int? colorId) =>
            new EtatDeTuile(tuile, true, colorId is int recu && PaletteDesJoueurs.Contient(recu) ? colorId : null);

        /// <summary>Une tuile libre.</summary>
        /// <param name="tuile">Son index H3.</param>
        /// <returns>Son état.</returns>
        public static EtatDeTuile Libre(ulong tuile) => new EtatDeTuile(tuile, false, null);
    }
}
