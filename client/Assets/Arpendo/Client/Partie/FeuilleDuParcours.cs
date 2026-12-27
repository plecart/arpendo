using System;
using System.Collections.Generic;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Partie;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// La feuille du parcours d'entrée en partie, par-dessus l'Accueil : l'avertissement « Joue prudemment »
    /// (spec UX §6), puis le choix de la couleur (§5.3). Elle montre l'étape et l'état qu'on lui donne, et n'en
    /// change pas d'elle-même.
    /// </summary>
    public sealed class FeuilleDuParcours
    {
        readonly ContenuDeFeuille _avertissement;
        readonly ContenuDeFeuille _couleur;
        readonly ApercuDeLaCouleur _apercu = new ApercuDeLaCouleur();
        readonly GrilleDesCouleurs _grille;
        readonly ActionEtMessage _entrer;
        readonly FeuilleModale _feuille;

        /// <param name="textes">La table des textes (<see cref="Domaine.Interface.Textes"/>).</param>
        /// <param name="adresseDesCgu">L'adresse des conditions d'utilisation.</param>
        /// <param name="ouvrir">Ouvre une adresse hors de l'application ; par défaut,
        /// <see cref="Application.OpenURL"/>.</param>
        public FeuilleDuParcours(IReadOnlyDictionary<string, string> textes, string adresseDesCgu, Action<string> ouvrir = null)
        {
            _grille = new GrilleDesCouleurs(textes);
            _grille.CouleurTouchee += colorId => CouleurTouchee?.Invoke(colorId);
            _grille.ReessayerDemande += () => ReessayerDemande?.Invoke();
            _grille.AddToClassList("parcours__grille");
            _entrer = new ActionEtMessage(Bouton.DAction(textes["couleurAction"]));
            _entrer.Bouton.clicked += () => EntrerDemande?.Invoke();
            _avertissement = Avertissement(textes, () => (ouvrir ?? Application.OpenURL)(adresseDesCgu));
            _couleur = new ContenuDeFeuille(textes["couleurTitre"], new Bloc("parcours__couleur", _apercu, _grille), _entrer, hierarchie =>
            {
                _grille.AjouterA(hierarchie);
                _entrer.AjouterA(hierarchie);
            });
            // Le message sous « Entrer dans la partie » prend sa place au corps : la grille reste en vue.
            _entrer.RegisterCallback<GeometryChangedEvent>(_ => _entrer.schedule.Execute(MontrerLaGrille));
            _feuille = new FeuilleModale(_avertissement);
            _feuille.FermetureDemandee += () => FermetureDemandee?.Invoke();
        }

        /// <summary>« J'ai compris ».</summary>
        public event Action AvertissementCompris;

        /// <summary>Le joueur a touché une couleur disponible : son <c>color_id</c>.</summary>
        public event Action<int> CouleurTouchee;

        /// <summary>« Réessayer », à la place de la grille.</summary>
        public event Action ReessayerDemande;

        /// <summary>« Entrer dans la partie ».</summary>
        public event Action EntrerDemande;

        /// <summary>Le glissement, le voile ou le retour Android ; jamais si la feuille n'est pas annulable.</summary>
        public event Action FermetureDemandee;

        /// <summary>Ouvre la feuille sur une étape, passe à l'autre sans la refermer, ou la ferme.</summary>
        /// <param name="calques">La pile où elle s'ouvre.</param>
        /// <param name="etape">L'étape.</param>
        /// <param name="annulable">Le joueur peut demander à la fermer.</param>
        public void Montrer(Calques calques, FeuilleDEntree etape, bool annulable)
        {
            _feuille.Annulable = annulable;
            if (etape == FeuilleDEntree.Fermee)
            {
                _feuille.Fermer();
                return;
            }
            _feuille.Montrer(etape == FeuilleDEntree.Avertissement ? _avertissement : _couleur);
            _feuille.Ouvrir(calques);
        }

        /// <summary>Affiche un état du choix de la couleur (spec UX §5.3).</summary>
        /// <param name="etat">L'état de la grille.</param>
        /// <param name="prises">Les <c>color_id</c> pris.</param>
        /// <param name="choisie">Le <c>color_id</c> choisi, ou <c>null</c>.</param>
        /// <param name="messageDeLaGrille">Le message de la grille, ou une chaîne vide.</param>
        /// <param name="peutEntrer">« Entrer dans la partie » est actif.</param>
        /// <param name="enCours">L'entrée est en cours : l'indicateur dans « Entrer dans la partie ».</param>
        /// <param name="messageDEntrer">Le message sous « Entrer dans la partie », ou une chaîne vide.</param>
        public void AfficherLaCouleur(EtatDeLaGrille etat, IReadOnlyCollection<int> prises, int? choisie, string messageDeLaGrille = "",
            bool peutEntrer = false, bool enCours = false, string messageDEntrer = "")
        {
            _apercu.ColorId = choisie;
            _grille.Afficher(etat, prises, choisie, messageDeLaGrille);
            _entrer.Bouton.Actif = peutEntrer;
            _entrer.Bouton.EnCours = enCours;
            _entrer.Message = messageDEntrer;
        }

        /// <summary>Ferme la feuille et la retire aussitôt, sans attendre sa sortie : l'écran dessous change.</summary>
        public void Retirer()
        {
            _feuille.Fermer();
            _feuille.RemoveFromHierarchy();
        }

        ContenuDeFeuille Avertissement(IReadOnlyDictionary<string, string> textes, Action lire)
        {
            var corps = new Texte(Texte.Corps, textes["avertissementCorps"]);
            var lien = Bouton.Texte(textes["avertissementLien"]);
            lien.clicked += lire;
            var compris = Bouton.DAction(textes["avertissementAction"]);
            compris.clicked += () => AvertissementCompris?.Invoke();
            return new ContenuDeFeuille(textes["avertissementTitre"], new Bloc("parcours__avertissement", corps, lien), compris, hierarchie =>
            {
                Accessibilite.AjouterLeTexte(hierarchie, corps);
                lien.AjouterA(hierarchie);
                compris.AjouterA(hierarchie);
            });
        }

        void MontrerLaGrille()
        {
            if (_entrer.Message.Length > 0)
                _grille.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(_grille);
        }
    }
}
