using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Partie;
using UnityEngine;

namespace Arpendo.Client.Carte
{
    /// <summary>
    /// Le personnage du joueur (spec UX §3.4.1), au point suivi par la caméra, même quand elle est libre : face à elle à tout
    /// angle, à la même taille à l'écran à tout zoom. Sa forme vient de son prefab, produit par
    /// <c>Arpendo.Editeur.ProductionDuPersonnage</c>, qui la mesure en dp.
    /// </summary>
    // Après SuiviDeLaVue, qui pose la caméra d'Unity à la fin de la même image.
    [DefaultExecutionOrder(1)]
    public sealed class Personnage : MonoBehaviour
    {
        // Le rang d'une couleur qui manque, dans les couleurs que pose TeintesDesTuiles : outline.
        const int SansCouleur = 0;

        static readonly int Joueur = Shader.PropertyToID("_Joueur");

        CameraDeCarte _camera;
        Camera _oeil;

        /// <summary>Un personnage sans couleur, sur la vue de la caméra principale.</summary>
        /// <param name="camera">La caméra du domaine, dont le point suivi est sa place.</param>
        public static Personnage Creer(CameraDeCarte camera)
        {
            var personnage = Instantiate(Resources.Load<Personnage>(nameof(Personnage)));
            (personnage._camera, personnage._oeil) = (camera, Camera.main);
            return personnage;
        }

        /// <summary>Lui donne la couleur d'un joueur, autant de fois qu'elle change.</summary>
        /// <param name="colorId">Son <c>color_id</c> ; hors de la palette, <c>outline</c> (spec UX §1.5) la remplace, comme
        /// pour une tuile.</param>
        public void Teindre(int colorId)
        {
            var teinte = new MaterialPropertyBlock();
            teinte.SetInteger(Joueur, PaletteDesJoueurs.Contient(colorId) ? colorId : SansCouleur);
            GetComponent<Renderer>().SetPropertyBlock(teinte);
            RythmeDuRendu.Reveiller();
        }

        // Le centre de la vue est à l'origine du monde (SuiviDeLaVue).
        void LateUpdate()
        {
            var (est, nord) = _camera.PointSuiviDepuisLeCentre;
            var place = new Vector3((float)(est / SuiviDeLaVue.Echelle), 0f, (float)(nord / SuiviDeLaVue.Echelle));
            var oeil = _oeil.transform;
            transform.SetPositionAndRotation(place, oeil.rotation);

            // Une unité du prefab fait un dp à l'écran, à la profondeur où il se tient.
            var profondeur = Vector3.Dot(place - oeil.position, oeil.forward);
            var hauteurVue = 2f * profondeur * Mathf.Tan(_oeil.fieldOfView / 2f * Mathf.Deg2Rad);
            transform.localScale = Vector3.one * (hauteurVue / (float)_camera.Hauteur);
        }
    }
}
