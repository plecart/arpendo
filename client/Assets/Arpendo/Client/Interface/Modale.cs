using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Domaine.Interface;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// La boîte modale, composant unique de la spec UX §2.6 : un titre s'il en faut un, un corps, des conséquences et un
    /// mot à écrire s'il y en a, une action et, sous elle, son annulation s'il y en a une, sur un voile qui bloque
    /// l'écran dessous et ne la ferme pas quand on le touche.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Ouverte, elle est seule offerte au lecteur d'écran, et elle garde le focus, donc le retour Android
    /// (<see cref="Calques.Offrir"/>). Le retour vaut l'annulation ; sans elle, il ne fait rien. Une boîte ne
    /// change pas de texte, hors son échec : une par ouverture, s'il en change. Trop haute, tout son contenu défile.
    /// </para>
    /// <para>
    /// Avec un mot à écrire, l'action attend qu'il le soit, et la boîte se centre au-dessus du clavier. Toucher la boîte
    /// ailleurs que le champ lui laisse le focus : le clavier, en se fermant, ôterait le bouton de sous le doigt.
    /// </para>
    /// </remarks>
    public sealed class Modale : VisualElement
    {
        readonly AccessibilityHierarchy _hierarchie = new AccessibilityHierarchy();
        readonly OuvertureAnimee _ouverture;
        readonly ScrollView _defilement = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden };
        readonly ChampDuMot _champ;
        readonly Bouton _action;
        readonly LigneDeMessage _echec = new LigneDeMessage();
        readonly Bouton _annulation;
        readonly Action<string> _annoncer;
        Calques _calques;

        /// <param name="titre">Le titre, ou <c>null</c>.</param>
        /// <param name="corps">Le texte.</param>
        /// <param name="action">Le bouton du haut. Comme l'annulation, il ne ferme pas la boîte de lui-même.</param>
        /// <param name="annulation">Le bouton du bas, que le retour Android appuie, ou <c>null</c>.</param>
        /// <param name="consequences">Ce que l'action entraîne, une puce chacune, ou <c>null</c>.</param>
        /// <param name="saisieRequise">Le mot sans lequel l'action reste désactivée, et la consigne au-dessus du champ, où
        /// <c>{0}</c> tient sa place ; ou <c>null</c>. Ils se lisent comme du texte enrichi : jamais un texte de
        /// joueur.</param>
        /// <param name="annoncer">Fait lire un échec au lecteur d'écran ; par défaut,
        /// <see cref="Accessibilite.Annoncer"/>.</param>
        public Modale(string titre, string corps, Bouton action, Bouton annulation = null, IReadOnlyList<string> consequences = null,
            (string Consigne, string Mot)? saisieRequise = null, Action<string> annoncer = null)
        {
            (_action, _annulation, _annoncer) = (action, annulation, annoncer ?? Accessibilite.Annoncer);
            focusable = true;
            RegisterCallback<NavigationCancelEvent>(_ => SurLeRetour());
            AddToClassList("calque");
            AddToClassList("modale");
            _defilement.contentContainer.AddToClassList("modale__contenu");
            _defilement.verticalScroller.valueChanged += _ => _hierarchie.RefreshNodeFrames();
            // Le temps de sa sortie.
            DoigtsPoses.Ignorer(this, () => !_ouverture.Ouverte);

            if (titre != null)
                AjouterLeTexte(Texte.Intertitre, titre).AddToClassList("modale__titre");
            AjouterLeTexte(Texte.Corps, corps);
            if (consequences != null)
                _defilement.Add(new Bloc("modale__consequences", consequences.Select(Consequence).ToArray()));
            if (saisieRequise is var (consigne, mot))
                _champ = AjouterLeChamp(consigne, mot);
            AjouterLAction();
            if (annulation != null)
                AjouterLAnnulation();

            var zone = new ZoneSure(suitLeClavier: _champ != null);
            zone.Add(new Bloc("modale__centre", new Bloc("modale__boite", _defilement)));
            Add(zone);
            _ouverture = new OuvertureAnimee(this);
            _ouverture.Finie += SurLaFin;
        }

        /// <summary>
        /// Vrai le temps de l'action que l'appui a lancée (<see cref="Bouton.EnCours"/>) : ni les boutons, ni le champ, ni
        /// le retour Android ne répondent. L'échec de l'envoi précédent s'efface.
        /// </summary>
        public bool EnCours
        {
            get => _action.EnCours;
            set
            {
                if (value)
                {
                    Echec = "";
                    _champ?.FermerLeClavier();
                }
                _action.EnCours = value;
                // Au tour suivant, une fois la perte du focus traitée : désactivée, la saisie est en lecture seule pour Unity, qui
                // n'en ferme plus le clavier (sources d'Unity 6000.3, TouchScreenTextEditor.HandleEventBubbleUp).
                _champ?.Saisie.schedule.Execute(() => _champ.Saisie.SetEnabled(!EnCours));
                if (_annulation != null)
                    _annulation.Actif = !value;
            }
        }

        /// <summary>
        /// Pourquoi l'action a échoué, ou une chaîne vide : il s'écrit entre les deux boutons d'une boîte qui a une
        /// annulation, et s'annonce. La frappe, le nouvel envoi et l'ouverture l'effacent.
        /// </summary>
        public string Echec
        {
            get => _echec.Message;
            set
            {
                _echec.Afficher(value, IconeDeMessage.Avertissement);
                if (value.Length > 0)
                    _annoncer(value);
            }
        }

        /// <summary>
        /// Ouvre la boîte dans <paramref name="calques"/>, champ vide et sans échec ; sans effet si elle est ouverte.
        /// </summary>
        public void Ouvrir(Calques calques)
        {
            if (_ouverture.Ouverte)
                return;
            _calques = calques;
            Echec = "";
            _champ?.Vider();
            AttendreLeMot();
            _defilement.scrollOffset = Vector2.zero;
            calques[Calque.Modale].Add(this);
            _ouverture.Ouvrir();
            calques.Offrir(Calque.Modale, _hierarchie, this);
        }

        /// <summary>
        /// Ferme le clavier et la boîte, puis la retire de son calque ; sans effet si elle est fermée. Dès
        /// l'appel, rien n'y répond plus.
        /// </summary>
        public void Fermer()
        {
            if (!_ouverture.Ouverte)
                return;
            _champ?.FermerLeClavier();
            DoigtsPoses.Annuler(this);
            _calques.Offrir(Calque.Modale, null);
            _ouverture.Fermer();
        }

        Texte AjouterLeTexte(string style, string contenu)
        {
            var texte = new Texte(style, contenu);
            _defilement.Add(texte);
            Accessibilite.AjouterLeTexte(_hierarchie, texte);
            return texte;
        }

        VisualElement Consequence(string consequence)
        {
            var (puce, texte) = (new SurfaceHexagonale("modale__puce"), new Texte(Texte.Corps, consequence));
            // Au milieu de la première ligne, à toute échelle de police.
            texte.RegisterCallback<GeometryChangedEvent>(_ => puce.style.top = texte.HauteurDeLigne / 2f);
            Accessibilite.AjouterLeTexte(_hierarchie, texte);
            return new Bloc("modale__consequence", puce, texte);
        }

        ChampDuMot AjouterLeChamp(string consigne, string mot)
        {
            var (affichee, lue) = (new Texte(Texte.Corps, string.Format(consigne, $"<b>{mot}</b>")) { enableRichText = true }, string.Format(consigne, mot));
            affichee.AddToClassList("modale__consigne");
            _defilement.Add(affichee);
            // Le lecteur d'écran lirait les balises.
            Accessibilite.Ajouter(_hierarchie, affichee, AccessibilityRole.StaticText, () => lue);

            var champ = new ChampDuMot(lue, mot);
            champ.Frappe += () =>
            {
                Echec = "";
                AttendreLeMot();
            };
            _defilement.RegisterCallback<PointerDownEvent>(appui =>
            {
                if (!champ.Saisie.Contains((VisualElement)appui.target))
                    focusController.IgnoreEvent(appui);
            }, TrickleDown.TrickleDown);
            champ.Saisie.RegisterCallback<FocusInEvent>(_ => MontrerLeChamp());
            // Le clavier s'ouvre après le focus.
            _defilement.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => MontrerLeChamp());
            _defilement.Add(champ);
            champ.AjouterA(_hierarchie);
            return champ;
        }

        void AjouterLAction()
        {
            _action.AddToClassList("modale__action");
            _defilement.Add(_action);
            _action.AjouterA(_hierarchie);
        }

        void AjouterLAnnulation()
        {
            _echec.AmenerEnVue(_echec);
            _defilement.Add(new Bloc("modale__ecart", _echec));
            _echec.AjouterA(_hierarchie);
            _defilement.Add(_annulation);
            _annulation.AjouterA(_hierarchie);
        }

        void AttendreLeMot()
        {
            if (_champ != null)
                _action.Actif = _champ.Confirme;
        }

        // Le bas de la boîte, où sont les deux boutons, et le haut du champ s'il n'y tient pas avec eux.
        void MontrerLeChamp()
        {
            if (_champ.Saisie.focusController?.focusedElement != _champ.Saisie)
                return;
            var debordement = _defilement.contentContainer.layout.height - _defilement.contentViewport.layout.height;
            _defilement.scrollOffset = new Vector2(0f, Mathf.Clamp(debordement, 0f, _champ.layout.y));
        }

        void SurLeRetour()
        {
            if (_ouverture.Ouverte)
                _annulation?.Appuyer();
        }

        void SurLaFin()
        {
            _hierarchie.RefreshNodeFrames();
            if (!_ouverture.Ouverte)
                RemoveFromHierarchy();
        }
    }
}
