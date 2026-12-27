using System;
using Arpendo.Domaine.Carte;
using UnityEngine;

namespace Arpendo.Client.Carte
{
    /// <summary>
    /// Pose la caméra principale sur la vue de la <see cref="CameraDeCarte"/>, le centre de la vue à l'origine
    /// du monde : aussitôt, puis à la fin de chaque image où la vue ou les proportions de l'écran ont changé.
    /// </summary>
    public sealed class SuiviDeLaVue : MonoBehaviour
    {
        /// <summary>Les mètres Mercator par unité du monde : l'échelle de l'échantillon MapboxComponents du SDK
        /// Mapbox 3.2.0.</summary>
        public const float Echelle = 1000f;

        // Les plans de coupe, en distances D de la caméra au centre de la vue. Sous 60°, le sol à l'écran va de
        // 0,75 D à 1,5 D de profondeur ; son point le plus loin est à 1,94 D de l'œil sur un écran carré, et le SDK
        // écarte les tuiles au-delà du plan lointain (UnityTileProvider). Serrés pour la précision de la
        // profondeur : les routes ne sont qu'à 0,0003 unité au-dessus de l'eau, vues de 1 252 unités au zoom 6.
        const float PlanProche = 0.5f;
        const float PlanLointain = 2f;

        CameraDeCarte _camera;
        Camera _oeil;
        Action<VueDeCarte> _montrer;
        VueDeCarte _posee;
        float _proportions;

        /// <summary>Prend la caméra principale, et la pose. À appeler une fois.</summary>
        /// <param name="camera">La caméra du domaine, dont la vue est suivie.</param>
        /// <param name="montrer">Reçoit chaque vue, une fois la caméra d'Unity posée ; <c>null</c> pour une carte
        /// sans tuiles.</param>
        public void Suivre(CameraDeCarte camera, Action<VueDeCarte> montrer = null)
        {
            (_camera, _oeil, _montrer) = (camera, Camera.main, montrer);
            _oeil.fieldOfView = (float)CameraDeCarte.ChampVertical;
            Poser();
        }

        void LateUpdate()
        {
            // Les proportions : le SDK tire ses tuiles de ce que voit la caméra d'Unity.
            if (!_camera.Vue.Equals(_posee) || _oeil.aspect != _proportions)
                Poser();
        }

        void Poser()
        {
            (_posee, _proportions) = (_camera.Vue, _oeil.aspect);
            var distance = (float)_camera.Distance / Echelle;
            var rotation = Quaternion.Euler((float)_camera.Inclinaison, (float)_posee.Orientation, 0f);
            _oeil.transform.SetPositionAndRotation(rotation * (Vector3.back * distance), rotation);
            (_oeil.nearClipPlane, _oeil.farClipPlane) = (PlanProche * distance, PlanLointain * distance);
            _montrer?.Invoke(_posee);
        }
    }
}
