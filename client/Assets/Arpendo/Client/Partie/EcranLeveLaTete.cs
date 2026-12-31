using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Interface;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// « Lève la tête », l'avertissement de sécurité (spec UX §6) : une page verte, l'horizon du haut de l'écran jusqu'au
    /// titre, puis les deux règles, « Jouer » et le lien vers les conditions d'utilisation. Elle affiche l'état qu'on lui
    /// donne et n'en change pas d'elle-même.
    /// </summary>
    /// <remarks>
    /// <para>L'horizon prend la place que le texte laisse, un quart de l'écran au moins : au-delà, le texte défile sous
    /// lui.</para>
    /// <para>La place du message, entre les règles et le bouton, est gardée tant qu'il ne paraît pas : le titre ne bouge à
    /// aucune échelle de police.</para>
    /// <para>De jour, son ciel est pâle : elle fonce la barre d'état d'Android tant qu'elle est affichée.</para>
    /// </remarks>
    public sealed class EcranLeveLaTete : VisualElement
    {
        // Le corps du titre, en part de la largeur de l'écran (spec UX §1.2), et de sa hauteur ; puis, en parts de la
        // hauteur, le vide au-dessus des règles et celui qui les sépare du bouton : le dessin validé
        // (documents/audit-visuel/directions/g/style.css, .alerte .nom et .deux-regles).
        const float CorpsEnLargeur = 0.27f, CorpsEnHauteur = 0.145f, AvantLesRegles = 0.03f, ApresLesRegles = 0.04f;

        // Le vide entre l'image et le titre, en part de la hauteur (spec UX §6).
        const float SousLImage = 0.03f;

        readonly Horizon _horizon = new Horizon();
        readonly Texte _titre;
        readonly string[] _lignes;
        readonly LigneDeMessage[] _regles;
        readonly Bloc _placeDesRegles;
        readonly Bloc _ecart;
        readonly LigneDeMessage _message = new LigneDeMessage(Texte.Corps);
        readonly Bouton _jouer;
        readonly Bouton _lien;
        readonly ScrollView _defilement = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden };
        readonly string _titreALire;

        /// <param name="textes">La table des textes (<see cref="Textes"/>).</param>
        /// <param name="adresseDesCgu">L'adresse des conditions d'utilisation.</param>
        /// <param name="ouvrir">Ouvre une adresse hors de l'application ; par défaut,
        /// <see cref="Application.OpenURL"/>.</param>
        public EcranLeveLaTete(IReadOnlyDictionary<string, string> textes, string adresseDesCgu, Action<string> ouvrir = null)
        {
            AddToClassList("calque");
            AddToClassList("page-verte");

            // Deux lignes, coupées après le premier mot : seul, le repli mettrait « la » sur la première.
            _titreALire = textes["avertissementTitre"];
            _lignes = _titreALire.Split(new[] { ' ' }, 2);
            _titre = new Texte(Texte.Geant, string.Join("\n", _lignes));
            _regles = new[] { Regle(textes["avertissementVolant"], Icone.Volant), Regle(textes["avertissementLieuPrive"], Icone.Maison) };
            _placeDesRegles = new Bloc("leve__regles", _regles.Select(regle => new Bloc("leve__regle", regle)).ToArray());
            var place = new LigneDeMessage(Texte.Corps);
            place.Afficher(textes["attenteServeurInjoignable"], IconeDeMessage.Avertissement);
            place.AddToClassList("leve__place-du-message");
            _message.AddToClassList("leve__message");
            _ecart = new Bloc("leve__ecart", place, _message);
            _jouer = Bouton.DAction(textes["jouer"]);
            _jouer.clicked += () => JouerDemande?.Invoke();
            _lien = Bouton.Lien(textes["avertissementLien"], Texte.Etiquette);
            _lien.AddToClassList("leve__lien");
            _lien.clicked += () => (ouvrir ?? Application.OpenURL)(adresseDesCgu);
            _message.AmenerEnVue(_message);

            _titre.AddToClassList("leve__titre");
            _defilement.contentContainer.AddToClassList("leve__colonne");
            foreach (var element in new VisualElement[] { _titre, _placeDesRegles, _ecart, _jouer, _lien })
                _defilement.Add(element);
            var zone = new ZoneSure(enHaut: false, horsDesCoins: true);
            zone.AddToClassList("leve__zone");
            zone.Add(_defilement);
            Add(_horizon);
            Add(zone);

            foreach (var element in new VisualElement[] { this, _titre })
                element.RegisterCallback<GeometryChangedEvent>(_ => Placer());
            Systeme.Suivre(this, () => Systeme.Courant.FoncerLaBarreDEtat(!Systeme.Courant.ModeSombre));
            RegisterCallback<DetachFromPanelEvent>(_ => Systeme.Courant.FoncerLaBarreDEtat(false));
        }

        /// <summary>Le joueur a touché « Jouer ».</summary>
        public event Action JouerDemande;

        /// <summary>Le message affiché, ou une chaîne vide.</summary>
        public string Message => _message.Message;

        /// <summary>Affiche un état de la page.</summary>
        /// <param name="enCours">L'entrée est en cours : l'indicateur dans « Jouer ».</param>
        /// <param name="message">Le message au-dessus de « Jouer », ou une chaîne vide.</param>
        public void Afficher(bool enCours = false, string message = "")
        {
            _jouer.EnCours = enCours;
            _message.Afficher(message, message.Length > 0 ? IconeDeMessage.Avertissement : IconeDeMessage.Aucune);
        }

        /// <summary>Ramène le texte en haut.</summary>
        public void RevenirEnHaut() => _defilement.scrollOffset = Vector2.zero;

        /// <summary>Ajoute à la hiérarchie d'accessibilité ce que la page affiche, de haut en bas.</summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            // Sans sa coupure.
            Accessibilite.Ajouter(hierarchie, _titre, AccessibilityRole.StaticText, () => _titreALire);
            foreach (var regle in _regles)
                regle.AjouterA(hierarchie);
            _message.AjouterA(hierarchie);
            _jouer.AjouterA(hierarchie);
            _lien.AjouterA(hierarchie);
            _defilement.verticalScroller.valueChanged += _ => hierarchie.RefreshNodeFrames();
        }

        // Une règle se lit comme un message, son icône devant.
        static LigneDeMessage Regle(string texte, string glyphe)
        {
            var regle = new LigneDeMessage(Texte.Corps);
            regle.Afficher(texte, glyphe, "leve__icone");
            return regle;
        }

        void Placer()
        {
            var ecran = layout.size;
            (_horizon.style.marginBottom, _placeDesRegles.style.marginTop, _ecart.style.minHeight) = (SousLImage * ecran.y, AvantLesRegles * ecran.y, ApresLesRegles * ecran.y);
            var place = _titre.contentRect.width;
            if (place > 0f)
                _titre.Ajuster(Mathf.Min(CorpsEnLargeur * ecran.x, CorpsEnHauteur * ecran.y), place, _lignes);
        }
    }
}
