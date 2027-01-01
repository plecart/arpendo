using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Une page sur le signe vu de près (spec UX §4, « La place du signe »), dans le calque
    /// <see cref="Calque.Ecran"/> : sa tête sur l'hexagone, qui ne bouge pas, et dessous, ce qui défile quand il ne
    /// tient plus au-dessus du bas de la page, ou du clavier.
    /// </summary>
    public abstract class EcranDuSigne : Page
    {
        // La marge du bas, clavier fermé : celle du dessin validé
        // (documents/audit-visuel/directions/g/style.css, .pseudo .bas et .accueil .ensemble).
        const float BasEnDp = 34f, BasEnPart = 0.05f;

        readonly VisualElement _tete;
        readonly Bloc _bas = new Bloc("ecran-du-signe__bas");
        readonly ZoneSure _dessous = new ZoneSure(suitLeClavier: true, enHaut: false, horsDesCoins: true);

        /// <param name="textes">La table des textes (<see cref="Domaine.Interface.Textes"/>).</param>
        /// <param name="tete">La tête de la page, de la classe <c>tete</c>.</param>
        /// <param name="haut">Le haut de ce qui défile, en part de la hauteur de l'écran ; il descend avec le signe.</param>
        /// <param name="dansLOeuf">Un dessin entre l'anneau et l'œuf du signe (<see cref="SigneDePres.PoserDansLOeuf"/>), ou
        /// <c>null</c>.</param>
        protected EcranDuSigne(IReadOnlyDictionary<string, string> textes, VisualElement tete, float haut, VisualElement dansLOeuf = null)
        {
            AddToClassList("ecran-du-signe");
            _tete = tete;
            var signe = new SigneDePres(textes);
            if (dansLOeuf != null)
                signe.PoserDansLOeuf(dansLOeuf);
            var surLHexagone = new ZoneSure();
            surLHexagone.AddToClassList("calque");
            surLHexagone.Add(tete);
            Defilement.AddToClassList("ecran-du-signe__defilement");
            Defilement.contentContainer.AddToClassList("ecran-du-signe__colonne");
            _dessous.AddToClassList("calque");
            _dessous.Add(Defilement);
            Add(signe);
            Add(surLHexagone);
            Add(_dessous);
            signe.PoserDessous(Defilement, haut);
            foreach (var element in new[] { this, Defilement.contentViewport })
                element.RegisterCallback<GeometryChangedEvent>(_ => _bas.style.height = Mathf.Max(0f, Mathf.Max(BasEnDp, BasEnPart * layout.height) - _dessous.BasAuRepos));
        }

        /// <summary>De jour, <c>surface</c> est pâle.</summary>
        public override bool BasPale => !Systeme.Courant.ModeSombre;

        /// <summary>Ce qui défile sous le signe.</summary>
        protected ScrollView Defilement { get; } = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden };

        /// <summary>La hauteur visible de <see cref="Defilement"/> clavier fermé, qu'il le soit ou non.</summary>
        protected float HauteurAuRepos => layout.height - Defilement.resolvedStyle.marginTop - _dessous.BasAuRepos;

        /// <summary>Ramène en haut ce qui défile.</summary>
        public void RevenirEnHaut() => Defilement.scrollOffset = Vector2.zero;

        /// <summary>Ajoute à la hiérarchie d'accessibilité ce que la page affiche, de haut en bas.</summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            foreach (var texte in _tete.Query<Texte>().ToList())
                Accessibilite.AjouterLeTexte(hierarchie, texte);
            AjouterCeQuiDefileA(hierarchie);
            // Chaque nœud reste sur ce qui défile.
            Defilement.verticalScroller.valueChanged += _ => hierarchie.RefreshNodeFrames();
        }

        /// <summary>Ajoute à la hiérarchie d'accessibilité ce que la page a posé par <see cref="Remplir"/>, de haut en
        /// bas.</summary>
        protected abstract void AjouterCeQuiDefileA(AccessibilityHierarchy hierarchie);

        /// <summary>Pose ce qui défile, de haut en bas, au-dessus de la marge du bas.</summary>
        protected void Remplir(params VisualElement[] contenu)
        {
            foreach (var element in contenu)
                Defilement.Add(element);
            Defilement.Add(_bas);
        }

        /// <summary>
        /// Laisse le focus à la saisie pendant un appui ailleurs. Sinon le clavier se fermerait, et le bouton touché, qui
        /// bouge avec lui, ne serait plus sous le doigt au relâchement : Clickable y perd l'appui (sources d'Unity
        /// 6000.3, PointerDownEvent.PostDispatch et Clickable.ProcessUpEvent).
        /// </summary>
        protected void GarderLeFocus(PointerDownEvent appui) => focusController.IgnoreEvent(appui);
    }
}
