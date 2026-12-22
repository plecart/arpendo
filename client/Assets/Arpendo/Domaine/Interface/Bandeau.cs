using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Domaine.Compte;

namespace Arpendo.Domaine.Interface
{
    /// <summary>
    /// La gravité d'une entrée du bandeau (spec UX §2.4). La vue en dérive l'icône, cercle,
    /// triangle ou octogone : la sévérité se porte par la forme, jamais par la couleur seule.
    /// </summary>
    public enum Severite
    {
        /// <summary><c>info</c>.</summary>
        Info,

        /// <summary><c>avertissement</c>.</summary>
        Avertissement,

        /// <summary><c>bloquant</c>.</summary>
        Bloquant,
    }

    /// <summary>
    /// Un bouton texte du bandeau (spec UX §2.4). Son libellé et son geste appartiennent à la vue.
    /// </summary>
    public enum ActionDuBandeau
    {
        /// <summary>« Réglages » : le seul chemin de sortie d'une permission refusée (spec UX §1.4).</summary>
        Reglages,

        /// <summary>« Se connecter » : mène à l'écran Connexion (spec UX §4).</summary>
        SeConnecter,

        /// <summary>« Réessayer ».</summary>
        Reessayer,

        /// <summary>« Masquer pour cette partie » : par partie, jamais définitif (spec UX §2.4).</summary>
        MasquerPourCettePartie,
    }

    /// <summary>
    /// Les conditions de la table de la spec UX §2.4, une par entrée, dans l'ordre de ses
    /// priorités : une par ligne, sauf la ligne 4, qui en a deux. Le client les évalue ; le bandeau
    /// ne fait que les départager.
    /// </summary>
    public enum ConditionDuBandeau
    {
        /// <summary>
        /// Priorité 1 : localisation de base refusée. Vraie avec la 2, qui la précise, elle lui cède
        /// le bandeau (<see cref="LocalisationRefuseeApresDeuxRefus"/>).
        /// </summary>
        LocalisationRefusee,

        /// <summary>
        /// Priorité 2 : localisation de base refusée, après deux refus. Elle ne va pas sans la 1, et
        /// l'emporte alors sur elle : le texte change après le second refus, sinon le bouton
        /// « Réglages » semble ne rien faire. C'est la seule exception écrite à la priorité (spec UX
        /// §2.4, « Notes de comportement » ; §9.3).
        /// </summary>
        LocalisationRefuseeApresDeuxRefus,

        /// <summary>Priorité 3 : permission retirée en cours de partie.</summary>
        PermissionRetireeEnPartie,

        /// <summary>
        /// Priorité 4 : session perdue en cours de partie, localisation accordée (ADR backend-11,
        /// point 7), avec « Se connecter ». Un compte banni n'y passe pas : il reçoit la modale de
        /// la spec UX §4.
        /// </summary>
        SessionPerdueEnPartie,

        /// <summary>
        /// Priorité 4 : session perdue constatée au démarrage, sur l'écran Connexion (spec UX §2.4,
        /// ligne 4 ; §4, « États du bouton de connexion »). Mêmes textes qu'en partie, sans action :
        /// le joueur est déjà sur l'écran Connexion. Un compte banni n'y passe pas non plus.
        /// </summary>
        SessionPerdueAuDemarrage,

        /// <summary>Priorité 5 : serveur injoignable, réseau présent, coupure de moins de 5 min.</summary>
        ServeurInjoignable,

        /// <summary>Priorité 6 : réseau absent, coupure de moins de 5 min.</summary>
        PasDeReseau,

        /// <summary>Priorité 7 : coupure de 5 min ou plus, quelle qu'en soit la cause.</summary>
        CoupureDeCinqMinutesOuPlus,

        /// <summary>Priorité 8 : vitesse au-dessus du plafond, sur des hexagones capturables (spec UX §7.3).</summary>
        VitesseAuDessusDuPlafond,

        /// <summary>Priorité 9 : verrou de vol actif, vol tenté.</summary>
        VolSousVerrou,

        /// <summary>Priorité 10 : connexion instable, aucune coupure en cours.</summary>
        ConnexionInstable,

        /// <summary>Priorité 11 : arrière-plan refusé.</summary>
        ArrierePlanRefuse,

        /// <summary>Priorité 12 : notifications refusées.</summary>
        NotificationsRefusees,

        /// <summary>Priorité 13 : captures perdues, au retour au premier plan.</summary>
        CapturesPerdues,
    }

    /// <summary>
    /// Une entrée de la table de la spec UX §2.4 : ce que le bandeau montre quand sa condition
    /// l'emporte. Son texte appartient à la vue.
    /// </summary>
    public sealed class EntreeDuBandeau
    {
        internal EntreeDuBandeau(ConditionDuBandeau condition, Severite severite, ActionDuBandeau[] actions, int? disparitionSeuleMs)
        {
            Condition = condition;
            Severite = severite;
            Actions = Array.AsReadOnly(actions);
            DisparitionSeuleMs = disparitionSeuleMs;
        }

        /// <summary>La condition qui la rend active.</summary>
        public ConditionDuBandeau Condition { get; }

        /// <summary>Sa gravité.</summary>
        public Severite Severite { get; }

        /// <summary>
        /// Ses boutons texte, de zéro à deux, dans l'ordre d'affichage, en lecture seule jusque
        /// sous un transtypage.
        /// </summary>
        public IReadOnlyList<ActionDuBandeau> Actions { get; }

        /// <summary>
        /// Le délai après lequel le bandeau disparaît seul, en millisecondes ; <c>null</c> s'il reste
        /// tant que sa condition est vraie.
        /// </summary>
        public int? DisparitionSeuleMs { get; }
    }

    /// <summary>
    /// Le bandeau, composant unique : un seul à la fois, et la plus prioritaire des conditions
    /// vraies l'emporte, sauf la 1 quand la 2 est vraie aussi ; les autres sont muettes jusqu'à
    /// résolution (spec UX §2.4, « Règle d'unicité et priorité » ; ADR client-07, « Bandeau »).
    /// </summary>
    /// <remarks>
    /// Les conditions lui sont données, jamais calculées ici : permissions, réseau et durée de la
    /// coupure appartiennent au client. La spec les veut mutuellement exclusives, sauf le couple 1/2
    /// (§2.4, « Notes de comportement ») ; sur l'écran Connexion, la session perdue au démarrage et le
    /// réseau absent peuvent pourtant être vrais ensemble, et la première l'emporte. La 2 précise la 1
    /// et ne va pas sans elle : sans l'exception, elle ne s'afficherait jamais, et c'est pourquoi la
    /// spec l'écrit. Les textes appartiennent à la vue, qui les lit dans <see cref="Textes"/> ; celui
    /// de la priorité 4 se choisit par <see cref="TexteDeSessionPerdue"/>.
    /// </remarks>
    public static class Bandeau
    {
        // Priorité 13 : le bandeau disparaît seul après 6 s (spec UX §2.4).
        const int DisparitionDesCapturesPerduesMs = 6000;

        /// <summary>
        /// Les 14 entrées des 13 lignes de la table de la spec UX §2.4, dans l'ordre de leurs
        /// priorités : chacune l'emporte sur toutes celles qui la suivent, sauf la première sur la
        /// deuxième (<see cref="Resoudre"/>). La table est en lecture seule jusque sous un
        /// transtypage.
        /// </summary>
        /// <remarks>
        /// La ligne 4 a deux entrées : la session perdue en partie et au démarrage sont deux
        /// contextes qui ne sont jamais vrais ensemble — le démarrage mène à l'écran Connexion avant
        /// toute partie (spec UX §2.1) —, et seule leur action diffère. Leur ordre mutuel ne fait que
        /// garder la table totale.
        /// </remarks>
        public static readonly IReadOnlyList<EntreeDuBandeau> Entrees = Array.AsReadOnly(new[]
        {
            Entree(ConditionDuBandeau.LocalisationRefusee, Severite.Bloquant, ActionDuBandeau.Reglages),
            Entree(ConditionDuBandeau.LocalisationRefuseeApresDeuxRefus, Severite.Bloquant, ActionDuBandeau.Reglages),
            Entree(ConditionDuBandeau.PermissionRetireeEnPartie, Severite.Bloquant, ActionDuBandeau.Reglages),
            Entree(ConditionDuBandeau.SessionPerdueEnPartie, Severite.Avertissement, ActionDuBandeau.SeConnecter),
            Entree(ConditionDuBandeau.SessionPerdueAuDemarrage, Severite.Avertissement),
            Entree(ConditionDuBandeau.ServeurInjoignable, Severite.Avertissement),
            Entree(ConditionDuBandeau.PasDeReseau, Severite.Avertissement),
            // « Réessayer » paraît une trentaine de secondes après le seuil : un délai que tient le
            // client, comme les conditions.
            Entree(ConditionDuBandeau.CoupureDeCinqMinutesOuPlus, Severite.Avertissement, ActionDuBandeau.Reessayer),
            Entree(ConditionDuBandeau.VitesseAuDessusDuPlafond, Severite.Avertissement),
            Entree(ConditionDuBandeau.VolSousVerrou, Severite.Info),
            Entree(ConditionDuBandeau.ConnexionInstable, Severite.Info),
            Entree(ConditionDuBandeau.ArrierePlanRefuse, Severite.Avertissement, ActionDuBandeau.Reglages, ActionDuBandeau.MasquerPourCettePartie),
            Entree(ConditionDuBandeau.NotificationsRefusees, Severite.Avertissement, ActionDuBandeau.Reglages, ActionDuBandeau.MasquerPourCettePartie),
            new EntreeDuBandeau(ConditionDuBandeau.CapturesPerdues, Severite.Info, Array.Empty<ActionDuBandeau>(), DisparitionDesCapturesPerduesMs),
        });

        /// <summary>
        /// L'entrée à afficher : celle de la plus prioritaire des conditions vraies, la 2 l'emportant
        /// sur la 1 quand les deux sont vraies.
        /// </summary>
        /// <param name="actives">Les conditions vraies, dans n'importe quel ordre.</param>
        /// <returns>L'entrée qui l'emporte, ou <c>null</c> si aucune condition n'est vraie : pas de
        /// bandeau.</returns>
        public static EntreeDuBandeau Resoudre(IEnumerable<ConditionDuBandeau> actives)
        {
            var vraies = new HashSet<ConditionDuBandeau>(actives);
            // Le couple 1/2, seule exception écrite (spec UX §2.4) : la 2 précise la 1.
            if (vraies.Contains(ConditionDuBandeau.LocalisationRefuseeApresDeuxRefus))
            {
                vraies.Remove(ConditionDuBandeau.LocalisationRefusee);
            }
            return Entrees.FirstOrDefault(entree => vraies.Contains(entree.Condition));
        }

        /// <summary>
        /// La clé, dans <see cref="Textes"/>, du texte de la priorité 4, en partie comme au démarrage
        /// (spec UX §2.4 ; ADR backend-11, « Décision », point 7).
        /// </summary>
        /// <param name="cause">Ce que le joueur apprend de la perte (<see cref="SessionPerdue.Cause"/>).</param>
        /// <returns><c>bandeauSessionRemplacee</c> pour <see cref="CauseDePerte.AutreTelephone"/> ;
        /// <c>null</c> pour <see cref="CauseDePerte.Banni"/>, qui n'a pas de bandeau mais la modale de
        /// la spec UX §4 ; <c>bandeauSessionPerdue</c>, le texte générique, sinon.</returns>
        public static string TexteDeSessionPerdue(CauseDePerte cause) => cause switch
        {
            CauseDePerte.AutreTelephone => "bandeauSessionRemplacee",
            CauseDePerte.Banni => null,
            _ => "bandeauSessionPerdue",
        };

        static EntreeDuBandeau Entree(ConditionDuBandeau condition, Severite severite, params ActionDuBandeau[] actions) =>
            new EntreeDuBandeau(condition, severite, actions, null);
    }
}
