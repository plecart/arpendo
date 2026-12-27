using System;

namespace Arpendo.Domaine.Carte
{
    /// <summary>La garde des nombres reçus : une vue calculée d'un <c>NaN</c> ne s'en remettrait pas.</summary>
    internal static class Mesure
    {
        /// <summary>La valeur, si elle est finie.</summary>
        /// <param name="valeur">La valeur reçue.</param>
        /// <param name="nom">Le nom du paramètre qui la porte.</param>
        /// <exception cref="ArgumentOutOfRangeException">Elle est infinie ou <c>NaN</c>.</exception>
        public static double Finie(double valeur, string nom) =>
            double.IsFinite(valeur) ? valeur : throw new ArgumentOutOfRangeException(nom, valeur, "Un nombre fini est attendu.");
    }
}
