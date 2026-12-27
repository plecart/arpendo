using System;
using Arpendo.Client.Carte;
using Arpendo.Domaine.Carte;
using UnityEngine;

namespace Arpendo.Client
{
    /// <summary>
    /// La carte retenue quand aucune n'est enregistrée, c'est-à-dire sans le SDK Mapbox (ADR
    /// client-03, décision 3) : un plan uni, au-dessus duquel la caméra suit la vue. Le projet s'ouvre et
    /// l'interface se travaille sans SDK ni jeton.
    /// </summary>
    public sealed class CarteAbsente : ICarte
    {
        // Le plan de CreatePrimitive mesure 10 unités de côté : agrandi mille fois, il emplit l'écran vu du
        // plus loin, 1 252 unités au zoom 6.
        const float Agrandissement = 1000f;

        /// <summary><c>null</c> : un plan uni n'a pas de données à attribuer.</summary>
        public Texture2D Logo => null;

        /// <summary>Crée le plan à l'origine, et la caméra principale au-dessus, qui suit la vue.</summary>
        /// <param name="camera">La caméra dont la vue est suivie.</param>
        /// <param name="jetonCourant">Ignoré : un plan uni n'a pas de tuiles.</param>
        public void Afficher(CameraDeCarte camera, Func<string> jetonCourant)
        {
            var plan = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plan.name = nameof(CarteAbsente);
            plan.transform.localScale = Vector3.one * Agrandissement;
            plan.AddComponent<SuiviDeLaVue>().Suivre(camera);
        }
    }
}
