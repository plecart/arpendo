using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Client.Carte;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Client.Reseau;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Partie;
using Arpendo.Domaine.Reseau;
using UnityEngine;

namespace Arpendo.Client
{
    /// <summary>
    /// L'écran Jeu : son cadre dès l'entrée en partie, puis la carte, son habillage et le personnage au premier jeton de
    /// carte. Session perdue, il se fige sous son bandeau (<see cref="SessionEnPartie"/>), puis se retire et rend la main à
    /// la séquence de démarrage ; il revient avec la partie relue. La carte, son jeton, le personnage et le rythme du rendu
    /// ne se créent qu'une fois.
    /// </summary>
    /// <remarks>
    /// Son objet n'est actif que tant qu'il est affiché : le pilote du jeton et le rythme du rendu, qu'il porte, s'arrêtent
    /// avec lui. La carte, elle, reste active hors de l'écran, sans être rendue : la désactiver couperait l'initialisation
    /// du SDK, qui est une de ses coroutines.
    /// </remarks>
    public sealed class EcranJeu : MonoBehaviour
    {
        Calques _calques;
        CameraDeCarte _camera;
        Action _vibrer;
        CadreDuHaut _cadreDuHaut;
        HabillageDeLaCarte _habillage;
        Camera _oeil;
        int _couches;

        // Sans serveur, dans l'éditeur : null.
        ClientAuthentifie _client;
        IPartieDuJoueur _serveur;
        JetonDeCarte _jeton;
        PiloteDuJetonDeCarte _pilote;

        PartieActive _partie;
        Personnage _personnage;

        /// <summary>Un écran Jeu pas encore affiché, sur la vue de la caméra principale.</summary>
        /// <param name="calques">La pile où il se pose.</param>
        /// <param name="textes">La table des textes.</param>
        /// <param name="camera">La caméra de la carte.</param>
        /// <param name="vibrer">Donne un retour haptique léger (<see cref="ICarte.Afficher"/>).</param>
        public static EcranJeu Creer(Calques calques, IReadOnlyDictionary<string, string> textes, CameraDeCarte camera, Action vibrer)
        {
            var ecran = new GameObject(nameof(EcranJeu)).AddComponent<EcranJeu>();
            ecran.gameObject.SetActive(false);
            (ecran._calques, ecran._camera, ecran._vibrer, ecran._oeil) = (calques, camera, vibrer, Camera.main);
            ecran._couches = ecran._oeil.cullingMask;
            ecran._cadreDuHaut = new CadreDuHaut(textes);
            ecran._habillage = new HabillageDeLaCarte(calques, textes, ecran._cadreDuHaut, new CadreDuBas());
            ecran._habillage.ConnexionDemandee += ecran.RendreLaMain;
            return ecran;
        }

        /// <summary>L'écran s'est retiré : la séquence de démarrage est à relancer. <see cref="Entrer"/> le ramène.</summary>
        public event Action SequenceAReprendre;

        /// <summary>La carte retenue, ou <c>null</c> tant qu'elle n'est pas ouverte.</summary>
        public ICarte Carte { get; private set; }

        /// <summary>Le relie au serveur : la carte s'ouvrira au premier jeton. À appeler une fois, avant
        /// <see cref="Entrer"/>.</summary>
        /// <param name="client">Le client des routes à jeton du processus : le jeton de carte se demande par lui, et une
        /// session perdue se constate à la fin de chacun de ses échanges.</param>
        /// <param name="partie">La partie du joueur, relue à chaque retour au premier plan.</param>
        /// <param name="reprises">Les reprises du processus : le réseau absent s'y voit.</param>
        public void Relier(ClientAuthentifie client, IPartieDuJoueur partie, Reprises reprises)
        {
            (_client, _serveur) = (client, partie);
            client.EchangeFini += Constater;
            _jeton = new JetonDeCarte(new ClientDuJetonDeCarte(client).Demander);
            var acces = new AccesAuxTuiles(_jeton, () => DateTimeOffset.UtcNow);
            _pilote = gameObject.AddComponent<PiloteDuJetonDeCarte>();
            _pilote.Piloter(_jeton, acces, reprises, _habillage.Signaler, () => OuvrirLaCarte(acces));
        }

        /// <summary>Affiche l'écran, à l'entrée en partie ou au retour d'une reconnexion.</summary>
        /// <param name="partie">La partie, telle qu'elle vient d'être lue : la couleur et le terme ont pu changer.</param>
        public void Entrer(PartieActive partie)
        {
            // Un échange d'avant a pu partir avec une session perdue depuis : sa fin figerait la nouvelle.
            _client?.OublierLesEchangesEnRoute();
            Montrer(partie);
            _habillage.Poser();
            _oeil.cullingMask = _couches;
            if (_pilote != null && !_pilote.enabled)
            {
                _jeton.SessionRetrouvee();
                _pilote.enabled = true;
            }
            gameObject.SetActive(true);
            RejouerLaDemonstration();
        }

        /// <summary>Ouvre la carte, l'écran affiché. À appeler une fois.</summary>
        /// <param name="acces">L'accès aux tuiles ; <c>null</c> dans l'éditeur (<see cref="ICarte.Afficher"/>).</param>
        public void OuvrirLaCarte(AccesAuxTuiles acces)
        {
            Carte = Cartes.Choisir(Cartes.Fabrique);
            Carte.Afficher(_camera, acces, _vibrer);
            _personnage = Personnage.Creer(_camera);
            _personnage.Teindre(_partie.ColorId);
            _habillage.Ouvrir(_camera, Carte.Logo);
            gameObject.AddComponent<RythmeDuRendu>().Suivre(_calques, _camera);
            RejouerLaDemonstration();
        }

        // La fin d'un échange authentifié, quel que soit l'appel.
        void Constater(IssueAuthentifiee issue)
        {
            if (!gameObject.activeSelf)
                return;
            if (SessionEnPartie.RendLaMain(issue))
                RendreLaMain();
            else if (SessionEnPartie.TexteDuBandeau(issue) is { } texte)
            {
                Figer();
                _habillage.SessionPerdue = texte;
            }
        }

        /// <summary>L'application sort de sa pause : la partie se relit, et l'échange dit si la session vit encore. Sans
        /// effet quand l'écran n'est pas affiché.</summary>
        public void RevenirAuPremierPlan()
        {
            // Une route à jeton, et non le relais : seul le serveur sait qu'un jeton encore frais ne vaut plus.
            if (gameObject.activeSelf && _serveur != null)
                Journal.Suivre("retour en partie", Relire());
        }

        // L'heure du téléphone a pu être corrigée entre-temps : le terme relu est ramené à la nouvelle.
        async Task Relire()
        {
            var avant = _partie;
            var lue = await _serveur.MaPartie(avecReprises: false);
            // Affichée depuis, une autre partie peut être celle d'un autre compte.
            if (lue.Partie != null && _partie == avant && this != null && gameObject.activeSelf)
                Montrer(lue.Partie);
        }

        void Montrer(PartieActive partie)
        {
            _partie = partie;
            _cadreDuHaut.Afficher(partie);
            if (_personnage != null)
                _personnage.Teindre(partie.ColorId);
        }

        void RendreLaMain()
        {
            if (!gameObject.activeSelf)
                return;
            Figer();
            _habillage.SessionPerdue = null;
            _habillage.Retirer();
            _oeil.cullingMask = 0;
            gameObject.SetActive(false);
            SequenceAReprendre?.Invoke();
        }

        // Sans session, aucun jeton de carte ne peut venir : chaque demande ne ferait qu'allonger l'attente suivante.
        void Figer()
        {
            if (_pilote != null)
                _pilote.enabled = false;
            // La démonstration est la seule.
            StopAllCoroutines();
        }

        void RejouerLaDemonstration()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Carte != null)
                StartCoroutine(TerritoireDeDemonstration.Rejouer(Carte));
#endif
        }
    }
}
