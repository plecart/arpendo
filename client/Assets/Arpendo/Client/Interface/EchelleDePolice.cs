using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// La taille de police du système appliquée à un texte : UI Toolkit ne suit pas l'échelle de
    /// police d'Android, que la spec UX §1.2 veut suivie jusqu'à 200 % sans troncature. La taille
    /// que l'USS donne au texte est multipliée par <see cref="ISysteme.EchelleDePolice"/>, à chaud.
    /// </summary>
    /// <remarks>
    /// Le texte ne doit pas avoir de hauteur fixe, qui le tronquerait : une hauteur minimale.
    /// </remarks>
    public static class EchelleDePolice
    {
        // La taille posée par le C# couvre celle de l'USS : la règle qui donne font-size la redit ici.
        static readonly CustomStyleProperty<float> TailleDeLUss = new CustomStyleProperty<float>("--taille-du-texte");

        /// <summary>
        /// Fait suivre à <paramref name="texte"/> l'échelle de police du système, le temps qu'il est
        /// dans un panneau. Sa taille de base est le <c>--taille-du-texte</c> de la règle qui le vise, qu'une
        /// classe peut changer ; sans elle, il garde sa taille.
        /// </summary>
        /// <param name="texte">Le texte.</param>
        /// <param name="fixe">Vrai pour le garder à 100 %, quel que soit le réglage du système.</param>
        public static void Suivre(VisualElement texte, bool fixe = false)
        {
            var taille = 0f;

            void Appliquer()
            {
                if (taille > 0f)
                    texte.style.fontSize = fixe ? taille : taille * Systeme.Courant.EchelleDePolice;
            }

            texte.RegisterCallback<CustomStyleResolvedEvent>(resolu =>
            {
                if (resolu.customStyle.TryGetValue(TailleDeLUss, out taille))
                    Appliquer();
            });
            Systeme.Suivre(texte, Appliquer);
        }
    }
}
