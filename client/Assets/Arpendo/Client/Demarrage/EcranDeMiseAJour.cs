using System;
using System.Collections.Generic;
using Arpendo.Client.Interface;
using UnityEngine;

namespace Arpendo.Client.Demarrage
{
    /// <summary>
    /// L'écran bloquant de la version minimale (spec UX §11.2), dans le calque
    /// <see cref="Calque.Bloquant"/> : sans retour ni fermeture, sa seule action ouvre la fiche du
    /// magasin. Si rien ne s'ouvre, il ne change pas, et l'action se touche encore.
    /// </summary>
    public sealed class EcranDeMiseAJour : EcranDeMarque
    {
        /// <param name="textes">La table des textes (<see cref="Domaine.Interface.Textes"/>).</param>
        /// <param name="ouvrir">Ouvre une adresse hors de l'application ; par défaut,
        /// <see cref="Application.OpenURL"/>.</param>
        public EcranDeMiseAJour(IReadOnlyDictionary<string, string> textes, Action<string> ouvrir = null)
            : base(textes, Bouton.DAction(textes["miseAJourAction"]), new Texte(Texte.Intertitre, textes["miseAJourTitre"]), new Texte(Texte.Corps, textes["miseAJourCorps"]))
        {
            ouvrir ??= Application.OpenURL;
            ActionDeLaPage.clicked += () => ouvrir(FicheDuMagasin);
        }

        /// <summary>
        /// La fiche du jeu sur Google Play, que l'application du magasin ouvre, ou à défaut un
        /// navigateur : https://developer.android.com/distribute/marketing-tools/linking-to-google-play
        /// </summary>
        public static string FicheDuMagasin => "https://play.google.com/store/apps/details?id=" + Application.identifier;
    }
}
