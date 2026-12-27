using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Le cadre où vit tout ce qui se lit ou se touche, hors des encoches et des barres du système (spec
    /// UX §2.3) : il remplit son parent, au bord de l'écran, et ses marges intérieures en écartent son
    /// contenu.
    /// </summary>
    /// <remarks>
    /// Le clavier logiciel ne redimensionne pas la fenêtre et Unity ne signale pas sa hauteur : la zone qui
    /// le suit la relit à chaque image, par JNI. Seule la vue qui porte une saisie le demande : le bandeau
    /// reste en place d'un écran à l'autre, et la boîte modale, qui ferme le clavier en s'ouvrant,
    /// descendrait avec lui. Clavier ouvert, elle porte la classe <c>zone-sure--clavier</c>, pour la feuille de
    /// style de l'écran.
    /// </remarks>
    public sealed class ZoneSure : VisualElement
    {
        const int ImageMs = 16;
        const string ClasseDuClavier = "zone-sure--clavier";

        readonly bool _enHaut;
        float _clavier;

        /// <summary>Un cadre vide.</summary>
        /// <param name="suitLeClavier">Vrai pour garder le contenu au-dessus du clavier logiciel.</param>
        /// <param name="enHaut">Faux pour un parent qui ne touche pas le haut de l'écran : pas de marge en
        /// haut.</param>
        public ZoneSure(bool suitLeClavier = false, bool enHaut = true)
        {
            _enHaut = enHaut;
            pickingMode = PickingMode.Ignore;
            AddToClassList("zone-sure");
            RegisterCallback<GeometryChangedEvent>(_ => Appliquer());
            Systeme.Suivre(this, Appliquer);
            if (suitLeClavier)
                schedule.Execute(SuivreLeClavier).Every(ImageMs);
        }

        /// <summary>Les marges qui ramènent l'écran à sa zone sûre, en unités du panneau. Fonction pure.</summary>
        /// <param name="zone">La zone sûre en pixels, origine en bas à gauche (<see cref="Screen.safeArea"/>).</param>
        /// <param name="ecran">La taille de l'écran, en pixels.</param>
        /// <param name="clavier">Ce que le clavier couvre en bas de l'écran, en pixels, 0 s'il est fermé.</param>
        /// <param name="pixelsParUnite">Les pixels par unité du panneau, au-dessus de 0.</param>
        public static (float Haut, float Droite, float Bas, float Gauche) Marges(Rect zone, Vector2 ecran, float clavier, float pixelsParUnite) =>
            ((ecran.y - zone.yMax) / pixelsParUnite, (ecran.x - zone.xMax) / pixelsParUnite, Mathf.Max(zone.yMin, clavier) / pixelsParUnite, zone.xMin / pixelsParUnite);

        void SuivreLeClavier()
        {
            var clavier = Systeme.Courant.HauteurDuClavier;
            if (clavier == _clavier)
                return;
            _clavier = clavier;
            EnableInClassList(ClasseDuClavier, clavier > 0f);
            Appliquer();
        }

        void Appliquer()
        {
            var pixelsParUnite = Ecran.PixelsParUnite(this);
            if (pixelsParUnite <= 0f)
                return;
            var systeme = Systeme.Courant;
            var marges = Marges(systeme.ZoneSure, systeme.TailleDeLEcran, _clavier, pixelsParUnite);
            (style.paddingTop, style.paddingRight, style.paddingBottom, style.paddingLeft) =
                (_enHaut ? marges.Haut : 0f, marges.Droite, marges.Bas, marges.Gauche);
        }
    }
}
