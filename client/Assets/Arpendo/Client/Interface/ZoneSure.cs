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
    /// le suit la relit à chaque image, par JNI. Seules la page sur le signe (<see cref="EcranDuSigne"/>), la
    /// feuille et la boîte modale qui a un mot à écrire, qui peuvent porter une saisie, le demandent : le bandeau reste en
    /// place d'un écran à l'autre, et une boîte sans champ, qui ferme le clavier en s'ouvrant, descendrait avec lui. Le
    /// clavier d'une vue au-dessus d'elle ne la déplace pas. Le sien ouvert, elle porte la classe <c>zone-sure--clavier</c>, pour la feuille de style de l'écran.
    /// </remarks>
    public sealed class ZoneSure : VisualElement
    {
        const int ImageMs = 16;
        const string ClasseDuClavier = "zone-sure--clavier";

        // La règle des coins arrondis (spec UX §2.3), en dp.
        const float EcartAuCoin = 8f, EcartAuBas = 30f, RayonParDefaut = 48f;

        // Le plus petit retrait latéral du contenu : --space-4, de Jetons/Commun.uss.
        const float RetraitLateral = 16f;

        readonly bool _enHaut;
        readonly bool _enBas;
        readonly bool _horsDesCoins;
        float _clavier;
        // Le clavier s'est ouvert pour un champ d'ici ; il l'est jusqu'à sa fermeture, le focus parti avant lui.
        bool _leSien;

        /// <summary>Un cadre vide.</summary>
        /// <param name="suitLeClavier">Vrai pour garder le contenu au-dessus du clavier logiciel qui sert l'un de ses champs :
        /// celui d'une vue au-dessus ne le déplace pas.</param>
        /// <param name="enHaut">Faux pour un parent qui ne touche pas le haut de l'écran : pas de marge en
        /// haut.</param>
        /// <param name="enBas">Faux pour un contenu dont la place compte déjà la marge du bas : pas de marge en
        /// bas.</param>
        /// <param name="horsDesCoins">Vrai pour un contenu posé au bas de l'écran, à <c>--space-4</c> au moins de ses côtés :
        /// la marge du bas l'écarte aussi des coins arrondis, même barre du système masquée.</param>
        public ZoneSure(bool suitLeClavier = false, bool enHaut = true, bool enBas = true, bool horsDesCoins = false)
        {
            _enHaut = enHaut;
            _enBas = enBas;
            _horsDesCoins = horsDesCoins;
            pickingMode = PickingMode.Ignore;
            AddToClassList("zone-sure");
            RegisterCallback<GeometryChangedEvent>(_ => Appliquer());
            Systeme.Suivre(this, Appliquer);
            if (suitLeClavier)
                schedule.Execute(SuivreLeClavier).Every(ImageMs);
        }

        /// <summary>La marge du bas clavier fermé, qu'il le soit ou non, en unités du panneau ; 0 sans marge en bas.</summary>
        public float BasAuRepos { get; private set; }

        /// <summary>Les marges qui ramènent l'écran à sa zone sûre, en unités du panneau. Fonction pure.</summary>
        /// <param name="zone">La zone sûre en pixels, origine en bas à gauche (<see cref="ISysteme.ZoneSure"/>).</param>
        /// <param name="ecran">La taille de l'écran, en pixels.</param>
        /// <param name="clavier">Ce que le clavier couvre en bas de l'écran, en pixels, 0 s'il est fermé.</param>
        /// <param name="pixelsParUnite">Les pixels par unité du panneau, au-dessus de 0.</param>
        public static (float Haut, float Droite, float Bas, float Gauche) Marges(Rect zone, Vector2 ecran, float clavier, float pixelsParUnite) =>
            ((ecran.y - zone.yMax) / pixelsParUnite, (ecran.x - zone.xMax) / pixelsParUnite, Mathf.Max(zone.yMin, clavier) / pixelsParUnite, zone.xMin / pixelsParUnite);

        /// <summary>
        /// La zone hors des encoches, privée aussi de ce que couvrent les barres du système : <see cref="Screen.safeArea"/> ne
        /// compte que les encoches (Unity 6000.3.30f1, <c>ScreenManagerAndroid::GetSafeArea</c>, désassemblé le 31 décembre
        /// 2026). Fonction pure.
        /// </summary>
        /// <param name="horsDesEncoches">La zone hors des encoches, en pixels, origine en bas à gauche.</param>
        /// <param name="ecran">La taille de l'écran, en pixels.</param>
        /// <param name="barres">Ce que les barres couvrent à chaque bord, en pixels.</param>
        public static Rect HorsDesBarres(Rect horsDesEncoches, Vector2 ecran, (int Gauche, int Haut, int Droite, int Bas) barres) => Rect.MinMaxRect(
            Mathf.Max(horsDesEncoches.xMin, barres.Gauche), Mathf.Max(horsDesEncoches.yMin, barres.Bas),
            Mathf.Min(horsDesEncoches.xMax, ecran.x - barres.Droite), Mathf.Min(horsDesEncoches.yMax, ecran.y - barres.Haut));

        /// <summary>
        /// La marge du bas, en dp, qui garde un contenu à 30 dp du bord et à 8 dp de l'arc des coins (spec UX
        /// §2.3) : son coin bas reste dans le cercle du coin de l'écran, réduit de 8 dp. Fonction pure.
        /// </summary>
        /// <param name="retrait">L'écart du contenu au bord latéral de l'écran, en dp, 8 au moins : plus près du
        /// côté, la marge rendue ne suffit plus.</param>
        /// <param name="rayon">Le rayon des coins, en dp ; <c>null</c> s'il est inconnu, compté 48.</param>
        public static float MargeHorsDesCoins(float retrait, float? rayon)
        {
            var duCoin = rayon ?? RayonParDefaut;
            var portee = Mathf.Max(0f, duCoin - EcartAuCoin);
            var versLeCote = Mathf.Max(0f, duCoin - retrait);
            return Mathf.Max(EcartAuBas, duCoin - Mathf.Sqrt(Mathf.Max(0f, portee * portee - versLeCote * versLeCote)));
        }

        void SuivreLeClavier()
        {
            var clavier = Systeme.Courant.HauteurDuClavier;
            _leSien = clavier > 0f && (_leSien || (focusController?.focusedElement is VisualElement champ && Contains(champ)));
            if (!_leSien)
                clavier = 0f;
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
            // Sur Android, la zone sûre se lit par JNI : une fois par mise en page.
            var (zone, ecran) = (systeme.ZoneSure, systeme.TailleDeLEcran);
            (float Haut, float Droite, float Bas, float Gauche) Avec(float clavier) => Marges(zone, ecran, clavier, pixelsParUnite);
            var coins = _horsDesCoins ? MargeHorsDesCoins(RetraitLateral, systeme.RayonDesCoins / pixelsParUnite) : 0f;
            var marges = Avec(_clavier);
            BasAuRepos = _enBas ? Mathf.Max(Avec(0f).Bas, coins) : 0f;
            (style.paddingTop, style.paddingRight, style.paddingBottom, style.paddingLeft) =
                (_enHaut ? marges.Haut : 0f, marges.Droite, _enBas ? Mathf.Max(marges.Bas, coins) : 0f, marges.Gauche);
        }
    }
}
