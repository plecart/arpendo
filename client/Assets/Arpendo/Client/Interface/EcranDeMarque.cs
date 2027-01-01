using System.Collections.Generic;
using Arpendo.Domaine.Interface;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// La page verte que partagent l'attente du démarrage, son échec, la Connexion et la mise à jour (spec UX
    /// §2.1, §4, §11.2) : le relief et le signe, le nom, puis l'accroche ou un message, l'action, et ce que
    /// l'écran pose sous elle.
    /// </summary>
    /// <remarks>
    /// <para>Le relief, le signe et le nom ne bougent pas d'un écran à l'autre, ni d'un état à l'autre, ni avec
    /// l'échelle de police : la place du signe vient de l'écran, celle du nom d'une réserve, invisible et la même
    /// partout, où le plus long message et tout ce qui le suit sont composés à 100 %.</para>
    /// <para>L'action est à la même hauteur dans tous les états, tant que ce qui la précède tient dans la place du
    /// plus long message. Ce qui dépasse la réserve défile sous le nom, l'action comprise.</para>
    /// </remarks>
    public abstract class EcranDeMarque : Page
    {
        readonly Logotype _nom;
        readonly Texte[] _accroche;
        readonly Texte _texteDuMessage = new Texte(Texte.Corps);
        readonly Bloc _message;
        readonly ScrollView _defilement = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden };

        /// <param name="textes">La table des textes (<see cref="Domaine.Interface.Textes"/>).</param>
        /// <param name="action">L'action de l'écran.</param>
        /// <param name="accroche">Ce que l'écran dit hors d'un message, de haut en bas ; sans lui, l'accroche.</param>
        protected EcranDeMarque(IReadOnlyDictionary<string, string> textes, Bouton action, params Texte[] accroche)
        {
            ActionDeLaPage = action;
            _nom = new Logotype(textes["marqueNom"]);
            _accroche = accroche.Length > 0 ? accroche : new[] { new Texte(Texte.Corps, textes["marqueAccroche"]) };
            var icone = new Icone();
            icone.Montrer(IconeDeMessage.Avertissement);
            _texteDuMessage.CentrerSurLaPremiereLigne(icone);
            _message = new Bloc("ecran-de-marque__message", icone, _texteDuMessage);

            AddToClassList("page-verte");
            var signe = new Bloc("ecran-de-marque__signe", new Forme("ecran-de-marque__ombre"), new Forme("ecran-de-marque__lumiere"), new Signe());
            RegisterCallback<GeometryChangedEvent>(_ => Placer(signe));
            var dit = new Bloc("ecran-de-marque__dit", _accroche);
            dit.Add(_message);
            _defilement.AddToClassList("ecran-de-marque__defilement");
            _defilement.Add(dit);
            _defilement.Add(action);
            var zone = new ZoneSure(horsDesCoins: true);
            zone.AddToClassList("ecran-de-marque__zone");
            zone.Add(_nom);
            zone.Add(new Bloc("ecran-de-marque__sous-le-nom", Reserve(textes, dit), _defilement));
            Add(signe);
            Add(zone);
            AfficherLeMessage(null);
        }

        /// <summary>L'action de l'écran.</summary>
        protected Bouton ActionDeLaPage { get; }

        /// <summary>Ajoute à la hiérarchie d'accessibilité ce que l'écran affiche, de haut en bas.</summary>
        public virtual void AjouterA(AccessibilityHierarchy hierarchie)
        {
            Accessibilite.AjouterLeTexte(hierarchie, _nom);
            foreach (var texte in _accroche)
                Accessibilite.AjouterLeTexte(hierarchie, texte);
            Accessibilite.AjouterLeTexte(hierarchie, _texteDuMessage);
            ActionDeLaPage.AjouterA(hierarchie);
            _defilement.verticalScroller.valueChanged += _ => hierarchie.RefreshNodeFrames();
        }

        /// <summary>Pose un élément sous l'action et ceux qui y sont déjà.</summary>
        protected void PoserSousLAction(VisualElement element) => _defilement.Add(element);

        /// <summary>Met un autre texte, sans glyphe, à la place de l'accroche, qu'un avertissement remplace aussi.</summary>
        protected void EcrireLAccroche(string texte) => _accroche[0].text = texte;

        /// <summary>Met un avertissement à la place de l'accroche, ou la rend.</summary>
        /// <param name="message">Le message, ou <c>null</c>.</param>
        protected void AfficherLeMessage(string message)
        {
            _texteDuMessage.text = message ?? "";
            _message.style.display = message == null ? DisplayStyle.None : DisplayStyle.Flex;
            foreach (var texte in _accroche)
                texte.style.display = message == null ? DisplayStyle.Flex : DisplayStyle.None;
            // Il se lit en haut de ce qui défile, où l'action touchée n'était peut-être pas.
            if (message != null)
                _defilement.scrollOffset = Vector2.zero;
        }

        // Le centre et le côté du signe, en parts de l'écran (spec UX §4).
        void Placer(VisualElement signe)
        {
            var ecran = layout.size;
            var carre = Signe.Carre(new Vector2(0.58f * ecran.x, 0.31f * ecran.y), Mathf.Min(0.52f * ecran.x, 0.25f * ecran.y));
            (signe.style.left, signe.style.top, signe.style.width, signe.style.height) = (carre.x, carre.y, carre.width, carre.height);
        }

        // La réserve sous le nom : le plus long message, celui de la mise à jour, le bouton, la phrase d'acceptation et les
        // liens. La hauteur du message y devient la plus petite de ce que l'écran dit : l'action garde sa place.
        static Bloc Reserve(IReadOnlyDictionary<string, string> textes, VisualElement dit)
        {
            Texte Etalon(string style, string cle) => new Texte(style, textes[cle], fixe: true);

            var message = new Bloc("ecran-de-marque__dit", Etalon(Texte.Intertitre, "miseAJourTitre"), Etalon(Texte.Corps, "miseAJourCorps"));
            message.RegisterCallback<GeometryChangedEvent>(_ => dit.style.minHeight = message.layout.height);
            var phrase = Etalon(Texte.Etiquette, "connexionAcceptation");
            phrase.AddToClassList("connexion__phrase");
            return new Bloc("ecran-de-marque__reserve", message, new Bloc("ecran-de-marque__place-du-bouton"), phrase, new Bloc("ecran-de-marque__place-des-liens"));
        }
    }
}
