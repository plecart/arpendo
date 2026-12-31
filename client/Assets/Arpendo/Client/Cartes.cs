using System;
using UnityEngine;

namespace Arpendo.Client
{
    /// <summary>
    /// Le point d'enregistrement de la carte (ADR client-03, décision 3). <c>Arpendo.Carte</c>,
    /// compilée seulement avec le SDK Mapbox, y dépose sa fabrique au chargement
    /// (<c>RuntimeInitializeOnLoadMethod</c>) ; <see cref="EcranJeu"/> y choisit la carte.
    /// </summary>
    public static class Cartes
    {
        /// <summary>La fabrique enregistrée, ou <c>null</c> si aucune ne l'est.</summary>
        public static Func<ICarte> Fabrique { get; private set; }

        /// <summary>Enregistre la fabrique de la carte, à la place de la précédente.</summary>
        /// <param name="fabrique">Crée la carte, sans l'afficher.</param>
        public static void Enregistrer(Func<ICarte> fabrique) => Fabrique = fabrique;

        /// <summary>Choisit la carte. Sans effet de bord hors de la fabrique.</summary>
        /// <param name="fabrique">La fabrique enregistrée, ou <c>null</c>.</param>
        /// <returns>La carte que crée <paramref name="fabrique"/>, ou <see cref="CarteAbsente"/> sans
        /// fabrique.</returns>
        public static ICarte Choisir(Func<ICarte> fabrique) => fabrique != null ? fabrique() : new CarteAbsente();

#if UNITY_EDITOR
        // L'éditeur entre en Play Mode sans recharger le domaine (client/README.md, « Réglages du projet »).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RemettreAZero() => Fabrique = null;
#endif
    }
}
