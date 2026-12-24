namespace Arpendo.Domaine.Interface
{
    /// <summary>
    /// L'icône devant le message d'un champ de saisie (spec UX §4.1, « États du champ »). La vue en dérive le
    /// dessin et les couleurs ; l'indicateur d'une vérification n'en est pas une.
    /// </summary>
    public enum IconeDeMessage
    {
        /// <summary>Pas d'icône.</summary>
        Aucune,

        /// <summary>✓, en <c>accent</c>.</summary>
        Valide,

        /// <summary>✕, en <c>danger</c>.</summary>
        Erreur,

        /// <summary>⚠, en <c>warning</c>.</summary>
        Avertissement,
    }
}
