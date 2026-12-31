using System;
using System.Collections.Generic;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Partie;
using UnityEngine;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// La feuille du parcours d'entrée en partie, par-dessus l'Accueil : le choix de la couleur (spec UX §5.3),
    /// puis l'avertissement « Lève la tête » (§6). Elle montre la page et l'état qu'on lui donne, et n'en change
    /// pas d'elle-même.
    /// </summary>
    public sealed class FeuilleDuParcours
    {
        readonly IReadOnlyDictionary<string, string> _textes;
        readonly ContenuDeFeuille _couleur;
        readonly ContenuDeFeuille _leveLaTete;
        readonly ApercuDeLaCouleur _apercu = new ApercuDeLaCouleur();
        readonly GrilleDesCouleurs _grille;
        readonly ActionEtMessage _suite;
        readonly ActionEtMessage _jouer;
        readonly FeuilleModale _feuille;

        /// <param name="textes">La table des textes (<see cref="Domaine.Interface.Textes"/>).</param>
        /// <param name="adresseDesCgu">L'adresse des conditions d'utilisation.</param>
        /// <param name="ouvrir">Ouvre une adresse hors de l'application ; par défaut,
        /// <see cref="Application.OpenURL"/>.</param>
        public FeuilleDuParcours(IReadOnlyDictionary<string, string> textes, string adresseDesCgu, Action<string> ouvrir = null)
        {
            _textes = textes;
            _grille = new GrilleDesCouleurs(textes);
            _grille.CouleurTouchee += colorId => CouleurTouchee?.Invoke(colorId);
            _grille.ReessayerDemande += () => ReessayerDemande?.Invoke();
            _grille.AddToClassList("parcours__grille");
            // Le message sous le bouton prend sa place au corps : la grille reste en vue.
            _suite = new ActionEtMessage(Bouton.DAction(textes["couleurSuivant"]), enVue: _grille);
            _jouer = new ActionEtMessage(Bouton.DAction(textes["jouer"]));
            foreach (var action in new[] { _suite, _jouer })
                action.Bouton.clicked += () => SuiteDemandee?.Invoke();
            _couleur = new ContenuDeFeuille(textes["couleurTitre"], new Bloc("parcours__couleur", _apercu, _grille), _suite, hierarchie =>
            {
                _grille.AjouterA(hierarchie);
                _suite.AjouterA(hierarchie);
            });
            _leveLaTete = LeveLaTete(() => (ouvrir ?? Application.OpenURL)(adresseDesCgu));
            _feuille = new FeuilleModale(_couleur);
            _feuille.FermetureDemandee += () => RetourDemande?.Invoke();
        }

        /// <summary>Le joueur a touché une couleur disponible : son <c>color_id</c>.</summary>
        public event Action<int> CouleurTouchee;

        /// <summary>« Réessayer », à la place de la grille.</summary>
        public event Action ReessayerDemande;

        /// <summary>Le bouton de la page affichée : « Suivant » ou « Jouer ».</summary>
        public event Action SuiteDemandee;

        /// <summary>Le glissement, le voile ou le retour Android ; jamais si la feuille n'est pas annulable.</summary>
        public event Action RetourDemande;

        /// <summary>Ouvre la feuille sur une page, passe à l'autre sans la refermer, ou la ferme sur
        /// l'Accueil.</summary>
        /// <param name="calques">La pile où elle s'ouvre.</param>
        /// <param name="page">La page.</param>
        /// <param name="annulable">Le joueur peut revenir en arrière.</param>
        public void Montrer(Calques calques, PageDEntree page, bool annulable)
        {
            _feuille.Annulable = annulable;
            if (page == PageDEntree.Accueil)
            {
                _feuille.Fermer();
                return;
            }
            _feuille.Montrer(page == PageDEntree.LeveLaTete ? _leveLaTete : _couleur);
            _feuille.Ouvrir(calques);
        }

        /// <summary>Affiche un état du choix de la couleur (spec UX §5.3).</summary>
        /// <param name="etat">L'état de la grille.</param>
        /// <param name="prises">Les <c>color_id</c> pris.</param>
        /// <param name="choisie">Le <c>color_id</c> choisi, ou <c>null</c>.</param>
        /// <param name="messageDeLaGrille">Le message de la grille, ou une chaîne vide.</param>
        /// <param name="jouer">Vrai si le bouton dit « Jouer », faux pour « Suivant ».</param>
        /// <param name="actif">Le bouton est actif.</param>
        /// <param name="enCours">L'entrée est en cours : l'indicateur dans le bouton.</param>
        /// <param name="messageDeJouer">Le message sous le bouton, ou une chaîne vide.</param>
        public void AfficherLaCouleur(EtatDeLaGrille etat, IReadOnlyCollection<int> prises, int? choisie, string messageDeLaGrille = "",
            bool jouer = false, bool actif = false, bool enCours = false, string messageDeJouer = "")
        {
            _apercu.ColorId = choisie;
            _grille.Afficher(etat, prises, choisie, messageDeLaGrille);
            _suite.Bouton.Libelle = _textes[jouer ? "jouer" : "couleurSuivant"];
            _suite.Bouton.Actif = actif;
            _suite.Bouton.EnCours = enCours;
            _suite.Message = messageDeJouer;
        }

        /// <summary>Affiche un état de « Lève la tête » (spec UX §6).</summary>
        /// <param name="enCours">L'entrée est en cours : l'indicateur dans « Jouer ».</param>
        /// <param name="messageDeJouer">Le message sous « Jouer », ou une chaîne vide.</param>
        public void AfficherLeveLaTete(bool enCours, string messageDeJouer)
        {
            _jouer.Bouton.EnCours = enCours;
            _jouer.Message = messageDeJouer;
        }

        /// <summary>Ferme la feuille et la retire aussitôt, sans attendre sa sortie : l'écran dessous change.</summary>
        public void Retirer()
        {
            _feuille.Fermer();
            _feuille.RemoveFromHierarchy();
        }

        ContenuDeFeuille LeveLaTete(Action lire)
        {
            var regles = new[] { new Texte(Texte.Corps, _textes["avertissementVolant"]), new Texte(Texte.Corps, _textes["avertissementLieuPrive"]) };
            var lien = Bouton.Texte(_textes["avertissementLien"]);
            lien.clicked += lire;
            return new ContenuDeFeuille(_textes["avertissementTitre"], new Bloc("parcours__avertissement", regles[0], regles[1], lien), _jouer, hierarchie =>
            {
                foreach (var regle in regles)
                    Accessibilite.AjouterLeTexte(hierarchie, regle);
                lien.AjouterA(hierarchie);
                _jouer.AjouterA(hierarchie);
            });
        }
    }
}
