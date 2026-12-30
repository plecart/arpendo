using System.Collections.Generic;
using Arpendo.Client;
using Arpendo.Client.Carte;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Partie;
using UnityEngine;

namespace Arpendo.Carte
{
    /// <summary>
    /// La couche des tuiles (spec UX §3.3) : un maillage par paquet de <see cref="Territoires"/>, au plan du sol, reconstruit
    /// à la fin de l'image où il a changé. Elle suit la vue de la caméra, et ne fait rien quand rien ne change. Ses
    /// couleurs viennent de <see cref="TeintesDesTuiles"/>.
    /// </summary>
    public sealed class CoucheDesTuiles : MonoBehaviour
    {
        sealed class Morceau
        {
            public PaquetDeTuiles Paquet;
            public Mesh Maillage;
            public Transform Place;
        }

        // Le rang d'aucun joueur.
        const int Personne = -1;

        readonly Territoires _territoires = new Territoires();
        readonly HashSet<ulong> _aReconstruire = new HashSet<ulong>();
        readonly Dictionary<ulong, Morceau> _morceaux = new Dictionary<ulong, Morceau>();
        CameraDeCarte _camera;
        Camera _oeil;
        Material[] _materiaux;
        (VueDeCarte, double, int) _vueSuivie;

        /// <summary>Prend la caméra dont la couche suit la vue, et ses matériaux. À appeler une fois, avant sa première
        /// image.</summary>
        /// <param name="camera">La caméra du domaine.</param>
        /// <param name="materiaux"><see cref="ReglagesCarte.Tuiles"/>.</param>
        public void Suivre(CameraDeCarte camera, Material[] materiaux) =>
            (_camera, _oeil, _materiaux) = (camera, Camera.main, materiaux);

        /// <summary>Remplace ma couleur et toutes les tuiles, comme <see cref="Territoires.Remplacer"/>.</summary>
        public void Remplacer(int? maCouleur, IEnumerable<EtatDeTuile> ensemble)
        {
            Demander(_territoires.Remplacer(maCouleur, ensemble));
            Shader.SetGlobalInteger("_Moi", maCouleur is int moi && PaletteDesJoueurs.Contient(moi) ? moi : Personne);
        }

        /// <summary>Change des tuiles, comme <see cref="Territoires.Changer"/>.</summary>
        public void Changer(IEnumerable<EtatDeTuile> changements) => Demander(_territoires.Changer(changements));

        void Demander(IReadOnlyCollection<ulong> paquets)
        {
            if (paquets.Count == 0)
                return;
            _aReconstruire.UnionWith(paquets);
            RythmeDuRendu.Reveiller();
        }

        void LateUpdate()
        {
            var vue = (_camera.Vue, _camera.Hauteur, _oeil.pixelHeight);
            if (_aReconstruire.Count == 0 && vue.Equals(_vueSuivie))
                return;

            foreach (var paquet in _aReconstruire)
                Reconstruire(paquet);
            _aReconstruire.Clear();
            Placer();
            _vueSuivie = vue;
        }

        void Reconstruire(ulong index)
        {
            var paquet = _territoires.Paquet(index);
            _morceaux.TryGetValue(index, out var morceau);
            if (paquet.Tuiles.Count == 0)
            {
                if (morceau != null)
                    Retirer(index, morceau);
                return;
            }

            if (morceau == null)
                _morceaux.Add(index, morceau = Creer());
            morceau.Paquet = paquet;
            MaillageDeTuiles.Remplir(morceau.Maillage, paquet);
        }

        Morceau Creer()
        {
            var objet = new GameObject("Paquet", typeof(MeshFilter), typeof(MeshRenderer));
            objet.transform.SetParent(transform, worldPositionStays: false);
            var maillage = new Mesh();
            objet.GetComponent<MeshFilter>().sharedMesh = maillage;
            // Plus de matériaux que de sous-maillages : chacun de ceux en trop redessine le dernier, les tuiles possédées.
            objet.GetComponent<MeshRenderer>().sharedMaterials = _materiaux;
            return new Morceau { Maillage = maillage, Place = objet.transform };
        }

        void Retirer(ulong index, Morceau morceau)
        {
            _morceaux.Remove(index);
            Destroy(morceau.Place.gameObject);
            Destroy(morceau.Maillage);
        }

        // Le centre de la vue est à l'origine du monde (SuiviDeLaVue) : c'est la couche qui bouge.
        void Placer()
        {
            foreach (var morceau in _morceaux.Values)
            {
                var (est, nord) = morceau.Paquet.DepuisLeCentre(_camera.Vue.Centre);
                morceau.Place.localPosition = new Vector3((float)(est / SuiviDeLaVue.Echelle), 0f, (float)(nord / SuiviDeLaVue.Echelle));
            }

            var pixelsParDp = _oeil.pixelHeight / _camera.Hauteur * EstompageDesTraits.Part(_camera.Vue, _camera.Hauteur);
            Shader.SetGlobalFloat("_PixelsParDp", (float)pixelsParDp);
        }

        void OnDestroy()
        {
            foreach (var morceau in _morceaux.Values)
                Destroy(morceau.Maillage);
        }
    }
}
