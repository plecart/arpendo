using System;
using System.Collections.Generic;
using Arpendo.Client.Interface;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Compte
{
    /// <summary>
    /// L'écran Connexion (spec UX §4), dans le calque <see cref="Calque.Ecran"/> : le bloc de marque dans le
    /// tiers haut, le bouton de Google en bande basse et les deux liens juridiques sous lui. Il affiche
    /// l'état qu'on lui donne et n'en change pas de lui-même.
    /// </summary>
    public sealed class EcranDeConnexion : VisualElement
    {
        readonly BlocDeMarque _bloc;
        readonly ScrollView _defilement = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden };
        readonly Texte _message = new Texte(Texte.Corps);
        readonly Bouton _connexion;
        readonly Bouton[] _liens;

        /// <param name="textes">La table des textes (<see cref="Domaine.Interface.Textes"/>).</param>
        /// <param name="adresseDeConfidentialite">L'adresse de « Politique de confidentialité ».</param>
        /// <param name="adresseDesCgu">L'adresse de « CGU ».</param>
        /// <param name="ouvrir">Ouvre une adresse hors de l'application ; par défaut,
        /// <see cref="Application.OpenURL"/>.</param>
        public EcranDeConnexion(IReadOnlyDictionary<string, string> textes, string adresseDeConfidentialite, string adresseDesCgu, Action<string> ouvrir = null)
        {
            ouvrir ??= Application.OpenURL;
            _bloc = new BlocDeMarque(textes);
            _connexion = Bouton.Google(textes["connexionAction"]);
            _connexion.clicked += () => ConnexionDemandee?.Invoke();
            _liens = new[] { Bouton.Lien(textes["connexionLienConfidentialite"]), Bouton.Lien(textes["connexionLienCgu"]) };
            _liens[0].clicked += () => ouvrir(adresseDeConfidentialite);
            _liens[1].clicked += () => ouvrir(adresseDesCgu);

            AddToClassList("calque");
            AddToClassList("connexion");
            _defilement.AddToClassList("connexion__message");
            _defilement.Add(_message);
            var liens = Bloc("connexion__liens", _liens);
            var zone = new ZoneSure();
            foreach (var partie in new[] { Bloc("connexion__haut"), _bloc, Bloc("connexion__milieu", _defilement), _connexion, liens })
                zone.Add(partie);
            Add(zone);
            Afficher();
        }

        /// <summary>Le joueur a touché le bouton de Google.</summary>
        public event Action ConnexionDemandee;

        /// <summary>
        /// Affiche un état du bouton de connexion (spec UX §4) ; sans argument, l'état normal. Rien d'autre
        /// ne change ni ne bouge.
        /// </summary>
        /// <param name="enCours">Une connexion est en cours : l'indicateur, et le bouton désactivé.</param>
        /// <param name="horsLigne">Pas de réseau : le bouton désactivé.</param>
        /// <param name="message">Le message en ligne au-dessus du bouton, ou <c>null</c>.</param>
        public void Afficher(bool enCours = false, bool horsLigne = false, string message = null)
        {
            _connexion.EnCours = enCours;
            _connexion.Actif = !horsLigne;
            _message.text = message ?? "";
            _defilement.style.display = message == null ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>Ajoute à la hiérarchie d'accessibilité ce que l'écran affiche, de haut en bas.</summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            _bloc.AjouterA(hierarchie);
            Accessibilite.AjouterLeTexte(hierarchie, _message);
            _connexion.AjouterA(hierarchie);
            foreach (var lien in _liens)
                lien.AjouterA(hierarchie);
            _defilement.verticalScroller.valueChanged += _ => hierarchie.RefreshNodeFrames();
        }

        static VisualElement Bloc(string classe, params VisualElement[] contenu)
        {
            var bloc = new VisualElement { pickingMode = PickingMode.Ignore };
            bloc.AddToClassList(classe);
            foreach (var element in contenu)
                bloc.Add(element);
            return bloc;
        }
    }
}
