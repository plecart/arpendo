using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Client.Demarrage;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Demarrage;
using UnityEngine;

namespace Arpendo.Client.Compte
{
    /// <summary>
    /// Mène les Paramètres ouverts depuis le Menu (spec UX §8 et §8.3) : la feuille, les sorties de l'application, la
    /// déconnexion, et la suppression du compte derrière sa confirmation. Une session qui n'est plus le fait quitter la
    /// page : <see cref="SessionQuittee"/> dit pour quel écran.
    /// </summary>
    /// <remarks>
    /// Un seul envoi à la fois : pendant la déconnexion, ni la feuille ni ses lignes ne répondent ; pendant la suppression,
    /// la boîte non plus. Le nettoyage du téléphone est au relais (<see cref="RelaisAvecAdresse"/>).
    /// </remarks>
    public sealed class PiloteDesParametres
    {
        readonly Calques _calques;
        readonly IReadOnlyDictionary<string, string> _textes;
        readonly Configuration _configuration;
        readonly RelaisAvecAdresse _relais;
        readonly Action<string> _ouvrir;
        readonly Action _ouvrirLesReglages;
        readonly Func<string, string, bool> _ecrire;
        readonly Action<string> _annoncer;
        readonly VueDesParametres _vue;
        readonly FeuilleModale _feuille;
        readonly Modale _confirmation;
        string _sousSignaler = "";

        /// <param name="calques">La pile où s'ouvrent la feuille et la confirmation.</param>
        /// <param name="textes">La table des textes.</param>
        /// <param name="configuration">La configuration de la build : les adresses des trois pages.</param>
        /// <param name="relais">Le relais de la session, qui garde l'adresse du compte Google.</param>
        /// <param name="ouvrir">Ouvre une adresse hors de l'application ; par défaut,
        /// <see cref="Application.OpenURL"/>.</param>
        /// <param name="ouvrirLesReglages">Ouvre les réglages Android de l'application ; par défaut,
        /// <see cref="SortiesDAndroid.OuvrirLesReglages"/>.</param>
        /// <param name="ecrire">Ouvre un e-mail à une adresse, avec un objet, et rend faux sans application pour lui ; par
        /// défaut, <see cref="SortiesDAndroid.Ecrire"/>.</param>
        /// <param name="annoncer">Fait lire un message au lecteur d'écran ; par défaut,
        /// <see cref="Accessibilite.Annoncer"/>.</param>
        public PiloteDesParametres(Calques calques, IReadOnlyDictionary<string, string> textes, Configuration configuration, RelaisAvecAdresse relais,
            Action<string> ouvrir = null, Action ouvrirLesReglages = null, Func<string, string, bool> ecrire = null, Action<string> annoncer = null)
        {
            (_calques, _textes, _configuration, _relais) = (calques, textes, configuration, relais);
            _ouvrir = ouvrir ?? Application.OpenURL;
            _ouvrirLesReglages = ouvrirLesReglages ?? SortiesDAndroid.OuvrirLesReglages;
            _ecrire = ecrire ?? SortiesDAndroid.Ecrire;
            _annoncer = annoncer ?? Accessibilite.Annoncer;

            _vue = new VueDesParametres(textes, enPartie: false, Application.version);
            _vue.LigneTouchee += SurLaLigne;
            _feuille = new FeuilleModale(textes["parametresTitre"], _vue, _vue.AjouterA);
            _feuille.FermetureDemandee += _feuille.Fermer;
            var (supprimer, annuler) = (Bouton.DAction(textes["supprimerAction"]), Bouton.Texte(textes["annuler"]));
            _confirmation = new Modale(textes["supprimerTitre"], textes["supprimerCorps"], supprimer, annuler,
                new[] { textes["supprimerPseudo"], textes["supprimerCouleur"], textes["supprimerHexagones"], textes["supprimerReattribution"] },
                (textes["supprimerConsigne"], textes["supprimerMot"]), _annoncer);
            supprimer.clicked += Supprimer;
            annuler.clicked += _confirmation.Fermer;
            // Le second appui d'un double appui tomberait sur le voile de la feuille, ou sur « Annuler ».
            DoubleAppui.Ignorer(_feuille);
            DoubleAppui.Ignorer(_confirmation);
        }

        /// <summary>La feuille est fermée, et le joueur a quitté l'Accueil : l'écran Connexion, avec ce qu'il y apprend, ou
        /// celui de la mise à jour.</summary>
        public event Action<ArretDuDemarrage> SessionQuittee;

        /// <summary>Ouvre les Paramètres sur leur état de départ, sans requête.</summary>
        /// <param name="pseudo">Le pseudo du joueur.</param>
        public void Ouvrir(string pseudo)
        {
            _sousSignaler = "";
            _feuille.Annulable = true;
            // D'abord : hors d'un panneau, un texte qui change n'atteint pas le lecteur d'écran (Accessibilite).
            _feuille.Ouvrir(_calques);
            _vue.Identifier(pseudo, _relais.Adresse);
            _vue.Afficher();
        }

        /// <summary>Ferme la feuille et sa confirmation : la page dessous n'est plus là. Sans effet sur une feuille
        /// fermée.</summary>
        public void Fermer()
        {
            _confirmation.Fermer();
            _feuille.Fermer();
        }

        void SurLaLigne(LigneDesParametres ligne)
        {
            switch (ligne)
            {
                case LigneDesParametres.Permissions:
                    _ouvrirLesReglages();
                    break;
                case LigneDesParametres.Confidentialite:
                    _ouvrir(_configuration.AdresseDeConfidentialite);
                    break;
                case LigneDesParametres.Conditions:
                    _ouvrir(_configuration.AdresseDesCgu);
                    break;
                case LigneDesParametres.Signaler:
                    Signaler();
                    break;
                case LigneDesParametres.SuppressionParLeWeb:
                    _ouvrir(_configuration.AdresseDeSuppression);
                    break;
                case LigneDesParametres.Deconnexion:
                    SeDeconnecter();
                    break;
                case LigneDesParametres.Suppression:
                    _confirmation.Ouvrir(_calques);
                    break;
            }
        }

        // Sans application d'e-mail, l'adresse s'affiche, jusqu'à la fermeture de la feuille.
        void Signaler()
        {
            var adresse = _textes["contactAdresse"];
            if (_ecrire(adresse, _textes["parametresSignaler"]))
                return;
            _sousSignaler = string.Format(_textes["parametresSansEmail"], adresse);
            _vue.Afficher(_sousSignaler);
            _annoncer(_sousSignaler);
        }

        async void SeDeconnecter()
        {
            _feuille.Annulable = false;
            _vue.Afficher(_sousSignaler, deconnexionEnCours: true);
            if (await Reponse("déconnexion", _relais.SeDeconnecter) is Fait)
            {
                Quitter(ArretDuDemarrage.Connexion);
                return;
            }
            var echec = _textes["parametresDeconnexionEchec"];
            _vue.Afficher(_sousSignaler, echecDeDeconnexion: echec);
            _feuille.Annulable = true;
            _annoncer(echec);
        }

        async void Supprimer()
        {
            _confirmation.EnCours = true;
            var issue = LectureDeLaSuppression.Lire(await Reponse("suppression du compte", _relais.SupprimerCompte));
            _confirmation.EnCours = false;
            if (issue.Arret != null)
                Quitter(issue.Arret);
            else
                _confirmation.Echec = _textes[issue.Message];
        }

        void Quitter(ArretDuDemarrage arret)
        {
            Fermer();
            SessionQuittee?.Invoke(arret);
        }

        // Une exception est une absence de réponse.
        static async Task<ReponseDuRelais> Reponse(string contexte, Func<Task<ReponseDuRelais>> appel)
        {
            try
            {
                return await appel();
            }
            catch (Exception exception)
            {
                Journal.Consigner(contexte, exception);
                return null;
            }
        }
    }
}
