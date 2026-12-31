using System;
using System.Collections.Generic;
using Arpendo.Client.Interface;
using UnityEngine;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>
    /// Un système réglé par un test, à la place de celui du téléphone jusqu'à <see cref="Dispose"/>.
    /// Par défaut : mode clair, animations, police à 100 %, et l'écran de <see cref="PanneauDeRendu"/>,
    /// sûr jusqu'aux bords, clavier fermé, aux coins inconnus comme hors d'Android.
    /// </summary>
    public sealed class FauxSysteme : ISysteme, IDisposable
    {
        readonly ISysteme _precedent = Systeme.Courant;

        public bool ModeSombre { get; set; }

        public float EchelleDesAnimations { get; set; } = 1f;

        public float EchelleDePolice { get; set; } = 1f;

        public Vector2 TailleDeLEcran { get; set; } = new Vector2(PanneauDeRendu.Largeur, PanneauDeRendu.Hauteur);

        public Rect ZoneSure { get; set; } = new Rect(0f, 0f, PanneauDeRendu.Largeur, PanneauDeRendu.Hauteur);

        public float HauteurDuClavier { get; set; }

        public float? RayonDesCoins { get; set; }

        /// <summary>Ce que l'interface a demandé des barres du système, dans l'ordre ; la dernière demande est leur état.</summary>
        public List<(bool Visibles, bool HeureFoncee, bool BoutonsFonces)> Barres { get; } = new List<(bool, bool, bool)>();

        public void PoserLesBarres(bool visibles, bool heureFoncee, bool boutonsFonces) => Barres.Add((visibles, heureFoncee, boutonsFonces));

        /// <summary>Fait lire à l'interface les réglages du moment.</summary>
        public void Appliquer() => Systeme.Courant = this;

        public void Dispose() => Systeme.Courant = _precedent;
    }
}
