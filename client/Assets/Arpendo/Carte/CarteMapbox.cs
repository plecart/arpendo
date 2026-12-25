using System;
using Arpendo.Client;
using Mapbox.BaseModule.Data.Vector2d;
using Mapbox.BaseModule.Map;
using UnityEngine;

namespace Arpendo.Carte
{
    /// <summary>
    /// La carte du SDK Mapbox derrière <see cref="ICarte"/> (ADR client-03, décision 3), avec les
    /// couches de <see cref="ReglagesCarte"/> : routes, eau et bâti. Elle se construit par le code, sans
    /// scène ni échantillon du SDK (issue #156, décision 6).
    /// </summary>
    public sealed class CarteMapbox : ICarte
    {
        // L'échelle du monde et les plans de coupe de la caméra : ceux de l'échantillon
        // MapboxComponents du SDK 3.2.0 (Map.unity), que l'essai 3 a pris tels quels.
        const float Echelle = 1000f;
        const float PlanDeCoupeProche = 0.01f;
        const float PlanDeCoupeLointain = 80f;

        // Avant le chargement de la première scène, donc avant le Start d'Amorce.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Enregistrer() => Cartes.Enregistrer(() => new CarteMapbox());

        /// <inheritdoc />
        public Texture2D Logo { get; private set; }

        /// <summary>
        /// Crée la carte sous un objet <c>Carte</c>, avec la caméra du SDK sur la caméra principale.
        /// La carte s'initialise ensuite, dans une coroutine du SDK.
        /// </summary>
        /// <param name="vue">La vue de départ.</param>
        /// <param name="jetonCourant">Le jeton des tuiles, relu à chaque requête ; <c>null</c> dans
        /// l'éditeur : le SDK prend alors le fichier de jeton du poste, et sans lui s'arrête à sa
        /// lecture, sans tuiles.</param>
        /// <exception cref="InvalidOperationException">Les réglages de la carte manquent.</exception>
        public void Afficher(VueDeCarte vue, Func<string> jetonCourant)
        {
            var reglages = Resources.Load<ReglagesCarte>(nameof(ReglagesCarte));
            if (reglages == null)
                throw new InvalidOperationException(
                    "Réglages de la carte introuvables : rejouer Arpendo.Carte.ProductionDeLaCarte.Produire().");
            Logo = reglages.Logo;

            var camera = Camera.main;
            camera.nearClipPlane = PlanDeCoupeProche;
            camera.farClipPlane = PlanDeCoupeLointain;

            var objet = new GameObject("Carte");
            objet.SetActive(false);
            objet.AddComponent<ModuleDesCouches>().Couches = reglages.Couches;
            var carte = objet.AddComponent<CarteDuSdk>();
            var centre = new LatitudeLongitude(vue.Latitude, vue.Longitude).ToString();
            carte.Regler(new MapInformation(centre, vue.Inclinaison, Echelle, vue.Zoom), reglages.Sol, jetonCourant);
            objet.AddComponent<CameraDeCarte>().Regler(carte, camera, reglages.DistanceDeLaCamera);
            objet.SetActive(true);
        }
    }
}
