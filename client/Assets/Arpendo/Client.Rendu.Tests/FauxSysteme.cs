using System;
using Arpendo.Client.Interface;
using UnityEngine;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>
    /// Un système réglé par un test, à la place de celui du téléphone jusqu'à <see cref="Dispose"/>.
    /// Par défaut : mode clair, animations, police à
    /// 100 %, et l'écran de <see cref="PanneauDeRendu"/>, sûr jusqu'aux bords.
    /// </summary>
    public sealed class FauxSysteme : ISysteme, IDisposable
    {
        /// <summary>Un <c>uiMode</c> de jour, et un de nuit, tels qu'un téléphone les rend.</summary>
        public const int Jour = 0x11, DeNuit = 0x21;

        readonly ISysteme _precedent = Systeme.Courant;

        public int UiMode { get; set; } = Jour;

        public float EchelleDesAnimations { get; set; } = 1f;

        public float EchelleDePolice { get; set; } = 1f;

        public Vector2 TailleDeLEcran { get; } = new Vector2(PanneauDeRendu.Largeur, PanneauDeRendu.Hauteur);

        public Rect ZoneSure { get; set; } = new Rect(0f, 0f, PanneauDeRendu.Largeur, PanneauDeRendu.Hauteur);

        /// <summary>Fait lire à l'interface les réglages du moment.</summary>
        public void Appliquer() => Systeme.Courant = this;

        public void Dispose() => Systeme.Courant = _precedent;
    }
}
