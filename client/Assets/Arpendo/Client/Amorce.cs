using UnityEngine;

namespace Arpendo.Client
{
    /// <summary>
    /// La seule racine de composition (ADR client-02, décision 4.2) : elle construit le graphe en
    /// code au démarrage de <c>Jeu.unity</c>, sans <c>UnityEvent</c> câblé dans l'inspecteur. Elle
    /// choisit la carte, puis l'affiche sur la vue de départ ; dans une build de développement, elle
    /// monte par-dessus le banc de saisie, et, sur Android, le banc de connexion.
    /// </summary>
    public sealed class Amorce : MonoBehaviour
    {
        // Place de la République, zoom 16, inclinaison 30° : la vue de l'essai 3
        // (documents/refonte/essais/COMPTE-RENDU-TELEPHONE.md, phase A, « Rues à une position
        // fixe »), aux coordonnées de l'essai 1 (COMPTE-RENDU.md, point 1). Issue #156, décision 10 ;
        // la position du joueur la remplacera avec son issue.
        static readonly VueDeCarte VueDeDepart = new VueDeCarte(48.86745, 2.36350, zoom: 16f, inclinaison: 30f);

        /// <summary>La carte retenue au démarrage, ou <c>null</c> avant lui.</summary>
        public ICarte Carte { get; private set; }

        void Start()
        {
            Carte = Cartes.Choisir(Cartes.Fabrique);
            Carte.Afficher(VueDeDepart);
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
            // Le banc de saisie de #158, dans les seules builds de développement : ni en release, ni
            // en Play Mode, quel que soit le réglage de build de l'éditeur.
            GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement.Add(new Banc.BancDeSaisie());
#endif
            // PROVISOIRE, comme le banc de connexion : ni en release, ni dans l'éditeur, où Pont
            // n'existe pas.
            if (Debug.isDebugBuild && Application.platform == RuntimePlatform.Android)
                gameObject.AddComponent<Banc.BancDeConnexion>();
        }
    }
}
