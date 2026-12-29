using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Demarrage
{
    /// <summary>L'écran sur lequel la séquence de démarrage s'arrête (spec UX §2.1).</summary>
    public enum EcranDeDemarrage
    {
        /// <summary>
        /// L'écran bloquant « Mise à jour nécessaire », au calque z 500, sans retour (spec UX
        /// §11.2).
        /// </summary>
        MiseAJour,

        /// <summary>
        /// L'écran d'attente, « Le serveur ne répond pas. » et « Réessayer » sous le bloc de marque
        /// (spec UX §2.1).
        /// </summary>
        ServeurInjoignable,

        /// <summary>
        /// L'écran Connexion, sans session valide (spec UX §2.1, §4) : avec, selon l'arrêt, le
        /// bandeau de priorité 4 ou la modale du compte banni.
        /// </summary>
        Connexion,

        /// <summary>L'écran du choix du pseudo, à la première connexion seulement (spec UX §4.1).</summary>
        ChoixDuPseudo,

        /// <summary>L'Accueil, le Menu de la spec UX §2.1 : créer une partie ou en rejoindre une, sans
        /// partie active.</summary>
        Accueil,
    }

    /// <summary>
    /// L'arrêt d'une étape de la séquence de démarrage : l'écran où elle mène, ce que le joueur apprend de
    /// sa session sur l'écran Connexion, et la lecture de l'avertissement sur l'Accueil.
    /// </summary>
    public sealed class ArretDuDemarrage
    {
        ArretDuDemarrage(EcranDeDemarrage ecran, string bandeauDeSessionPerdue = null, bool modaleDuCompteBanni = false, bool avertissementLu = false)
        {
            Ecran = ecran;
            BandeauDeSessionPerdue = bandeauDeSessionPerdue;
            ModaleDuCompteBanni = modaleDuCompteBanni;
            AvertissementLu = avertissementLu;
        }

        /// <summary>L'arrêt sur l'écran de mise à jour : il ne se quitte pas.</summary>
        public static readonly ArretDuDemarrage MiseAJour = new ArretDuDemarrage(EcranDeDemarrage.MiseAJour);

        /// <summary>L'arrêt sur le serveur injoignable : « Réessayer » relance la séquence.</summary>
        public static readonly ArretDuDemarrage ServeurInjoignable = new ArretDuDemarrage(EcranDeDemarrage.ServeurInjoignable);

        /// <summary>
        /// L'arrêt sur l'écran Connexion, sans bandeau ni modale : aucune session, ou la
        /// déconnexion volontaire (ADR backend-11, « Décision », point 7).
        /// </summary>
        public static readonly ArretDuDemarrage Connexion = new ArretDuDemarrage(EcranDeDemarrage.Connexion);

        /// <summary>L'arrêt sur l'écran du choix du pseudo : le compte n'en a pas.</summary>
        public static readonly ArretDuDemarrage ChoixDuPseudo = new ArretDuDemarrage(EcranDeDemarrage.ChoixDuPseudo);

        /// <summary>L'écran où mène l'arrêt.</summary>
        public EcranDeDemarrage Ecran { get; }

        /// <summary>
        /// La clé, dans <see cref="Textes"/>, du texte du bandeau de priorité 4 qui s'affiche sur
        /// l'écran Connexion (<see cref="ConditionDuBandeau.SessionPerdueAuDemarrage"/>) ;
        /// <c>null</c> : pas de ce bandeau.
        /// </summary>
        public string BandeauDeSessionPerdue { get; }

        /// <summary>
        /// Vrai si la modale du compte banni s'ouvre sur l'écran Connexion (spec UX §4), jamais avec
        /// le bandeau.
        /// </summary>
        public bool ModaleDuCompteBanni { get; }

        /// <summary>Sur l'Accueil, vrai si le joueur a lu l'avertissement « Joue prudemment » (spec UX §6) ;
        /// faux ailleurs.</summary>
        public bool AvertissementLu { get; }

        /// <summary>L'arrêt sur l'Accueil : le serveur a répondu que le joueur n'a pas de partie active.</summary>
        /// <param name="avertissementLu">Vrai si le joueur a lu l'avertissement « Joue prudemment ».</param>
        /// <returns>L'arrêt sur l'Accueil.</returns>
        public static ArretDuDemarrage Accueil(bool avertissementLu) =>
            new ArretDuDemarrage(EcranDeDemarrage.Accueil, avertissementLu: avertissementLu);

        /// <summary>
        /// L'arrêt sur l'écran Connexion après une session perdue (spec UX §2.4, priorité 4) : la
        /// modale pour un compte banni, le bandeau de la cause sinon.
        /// </summary>
        /// <param name="cause">Ce que le joueur apprend de la perte.</param>
        /// <returns>L'arrêt sur l'écran Connexion.</returns>
        public static ArretDuDemarrage ApresUnePerte(CauseDePerte cause) =>
            cause == CauseDePerte.Banni
                ? new ArretDuDemarrage(EcranDeDemarrage.Connexion, modaleDuCompteBanni: true)
                : new ArretDuDemarrage(EcranDeDemarrage.Connexion, Bandeau.TexteDeSessionPerdue(cause));
    }

    /// <summary>Une étape de la séquence de démarrage (spec UX §2.1).</summary>
    public interface IEtapeDeDemarrage
    {
        /// <summary>Mène l'étape, sous l'écran d'attente.</summary>
        /// <returns><c>null</c> si elle passe à l'étape suivante, son arrêt sinon.</returns>
        Task<ArretDuDemarrage> Executer();
    }

    /// <summary>
    /// La séquence de démarrage (cadrage §8.3 ; spec UX §2.1) : une table d'étapes, menées dans
    /// l'ordre jusqu'à la première qui s'arrête. Ajouter une étape, c'est ajouter une ligne à la
    /// table, sans toucher aux étapes déjà écrites.
    /// </summary>
    public sealed class SequenceDeDemarrage
    {
        readonly IReadOnlyList<IEtapeDeDemarrage> etapes;
        Task<ArretDuDemarrage> deroule;

        /// <summary>Une séquence.</summary>
        /// <param name="etapes">Ses étapes, dans l'ordre.</param>
        public SequenceDeDemarrage(params IEtapeDeDemarrage[] etapes)
        {
            this.etapes = Array.AsReadOnly(etapes);
        }

        /// <summary>
        /// La séquence du jeu, dans l'ordre de la spec UX §2.1 : la version, la session, le pseudo, puis
        /// la partie active. Une étape de plus — « permissions » — s'ajoute ici d'une ligne.
        /// </summary>
        /// <param name="client">Le client HTTP du processus.</param>
        /// <param name="racineApi">La racine de l'api.</param>
        /// <param name="relais">Le relais de la session.</param>
        /// <param name="compte">Le compte du joueur.</param>
        /// <param name="partie">La partie du joueur.</param>
        /// <param name="reprises">Les reprises du processus, celles du client.</param>
        /// <param name="partieTrouvee">Reçoit la partie active du joueur, à chaque déroulé qui la trouve.</param>
        /// <returns>La séquence, pas encore déroulée.</returns>
        public static SequenceDeDemarrage DuJeu(ClientHttp client, string racineApi, IRelaisDeSession relais, ICompteDuJoueur compte, IPartieDuJoueur partie, Reprises reprises, Action<PartieActive> partieTrouvee) =>
            new SequenceDeDemarrage(
                new EtapeDeVersion(client, racineApi),
                new EtapeDeSession(relais, reprises),
                new EtapeDuPseudo(compte, reprises),
                new EtapeDePartieActive(partie, reprises, partieTrouvee));

        /// <summary>
        /// Déroule la séquence depuis sa première étape : au lancement, puis chaque fois que le joueur
        /// a levé son arrêt — « Réessayer », la session ouverte, le pseudo choisi, la partie créée ou rejointe.
        /// Le déroulé en cours est l'attente, sous l'écran d'attente : un second appel rend le
        /// même, sans en lancer un second ; après l'arrêt sur la mise à jour requise, il rend cet
        /// arrêt, sans rien relancer — elle ne se quitte pas (spec UX §11.2).
        /// </summary>
        /// <returns><c>null</c> si toutes les étapes sont passées — la séquence est terminée —,
        /// l'arrêt de la première qui s'arrête sinon. Les continuations reprennent sur le contexte
        /// de l'appelant.</returns>
        public Task<ArretDuDemarrage> Derouler()
        {
            var enCours = deroule != null && !deroule.IsCompleted;
            var bloque = deroule?.Status == TaskStatus.RanToCompletion && deroule.Result == ArretDuDemarrage.MiseAJour;
            if (!enCours && !bloque)
                deroule = Etapes();
            return deroule;
        }

        async Task<ArretDuDemarrage> Etapes()
        {
            foreach (var etape in etapes)
            {
                var arret = await etape.Executer();
                if (arret != null)
                    return arret;
            }
            return null;
        }
    }
}
