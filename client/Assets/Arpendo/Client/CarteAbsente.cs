using System;
using UnityEngine;

namespace Arpendo.Client
{
    /// <summary>
    /// La carte retenue quand aucune n'est enregistrée, c'est-à-dire sans le SDK Mapbox (ADR
    /// client-03, décision 3) : un plan uni, vu sous l'inclinaison de la vue. Le projet s'ouvre et
    /// l'interface se travaille sans SDK ni jeton.
    /// </summary>
    public sealed class CarteAbsente : ICarte
    {
        // Le plan de CreatePrimitive mesure 10 m de côté : agrandi cent fois, il emplit l'écran
        // jusqu'à l'horizon, vu d'une caméra à 10 m de son centre.
        const float Agrandissement = 100f;
        const float DistanceDeLaCamera = 10f;

        /// <summary><c>null</c> : un plan uni n'a pas de données à attribuer.</summary>
        public Texture2D Logo => null;

        /// <summary>
        /// Crée le plan à l'origine et oriente la caméra principale vers lui sous
        /// <see cref="VueDeCarte.Inclinaison"/> ; le centre et le zoom n'ont pas de sens sur un plan
        /// uni.
        /// </summary>
        /// <param name="vue">La vue de départ.</param>
        /// <param name="jetonCourant">Ignoré : un plan uni n'a pas de tuiles.</param>
        public void Afficher(VueDeCarte vue, Func<string> jetonCourant)
        {
            var plan = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plan.name = nameof(CarteAbsente);
            plan.transform.localScale = Vector3.one * Agrandissement;
            var camera = Camera.main.transform;
            camera.rotation = Quaternion.Euler(vue.Inclinaison, 0f, 0f);
            camera.position = camera.rotation * new Vector3(0f, 0f, -DistanceDeLaCamera);
        }
    }
}
