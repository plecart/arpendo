using System;
using Arpendo.Domaine.Flux;

namespace Arpendo.Client.Flux
{
    /// <summary>
    /// Le flux SSE du jeu, quel que soit le transport (ADR client-05, prototype 1) : il ouvre la
    /// connexion avec le jeton du relais, passe les octets reçus au <see cref="LecteurSse"/> du
    /// domaine, et rouvre au <see cref="DernierId"/> la connexion qui se termine ou meurt. Sur un
    /// 401, il redemande le jeton en forçant et rejoue une fois ; un 401 sur ce jeton forcé le
    /// refuse (ADR backend-11, « Décision », point 3). L'heure lui arrive par <see cref="Tic"/>.
    /// </summary>
    /// <remarks>
    /// Tout se passe sur le thread principal : les rappels de la connexion y arrivent, et la suite
    /// d'une demande de jeton revient au contexte de synchronisation qui l'a lancée.
    /// </remarks>
    public sealed class FluxSse
    {
        /// <summary>
        /// Une connexion sans octet depuis ce délai, en secondes, est morte : le serveur bat toutes
        /// les 20 s (<c>essais/sse/serveur.py</c>), et l'ADR client-05 exige de la détecter en moins
        /// de 45 s.
        /// </summary>
        public const double DelaiDeConnexionMorteS = 35;

        /// <summary>
        /// L'attente, en secondes, entre une première fin de connexion et sa réouverture ; elle double
        /// à chaque fin de suite, sans octet reçu entre deux, jusqu'à
        /// <see cref="DelaiDeReconnexionMaxS"/> (cadrage §10.2, « Reconnexion avec espacement
        /// progressif »).
        /// </summary>
        public const double DelaiDeReconnexionMinS = 1;

        /// <summary>Le plafond de l'attente avant une réouverture, en secondes.</summary>
        public const double DelaiDeReconnexionMaxS = 30;

        const long NonAutorise = 401;

        enum Etat
        {
            Ferme,
            AttenteDuJeton,
            Connecte,
            AttenteDeReconnexion,
        }

        readonly string url;
        readonly IConnexionSse connexion;
        readonly ISourceDeJeton jetons;
        LecteurSse lecteur;
        string dernierId;
        Etat etat = Etat.Ferme;

        // Le numéro de la dernière demande de jeton, avancé aussi par Fermer() : la réponse d'une
        // demande antérieure est périmée, et un événement levé ne laisse la suite se faire que si un
        // abonné n'a ni fermé ni rouvert le flux entre-temps (Leve).
        int demande;

        // Un 401 sur un jeton non forcé : la prochaine demande de jeton force, jusqu'à ce qu'un
        // jeton forcé soit obtenu.
        bool forcerLeJeton;

        // La connexion ouverte l'a été avec un jeton forcé : un 401 refuse le flux.
        bool jetonForce;

        // Le dernier octet reçu (Connecte) ou la fin de la connexion (AttenteDeReconnexion), en
        // secondes ; null : à dater au prochain Tic, ni le transport ni Ouvrir() ne lisant l'heure.
        double? depuisS;

        // L'attente de la réouverture programmée, en secondes ; 0 depuis Ouvrir() ou le dernier
        // octet reçu, avant toute fin.
        double attenteS;

        /// <summary>Un flux fermé, prêt à <see cref="Ouvrir"/>.</summary>
        /// <param name="url">La route du flux.</param>
        /// <param name="connexion">Le transport.</param>
        /// <param name="jetons">Le relais qui rend le jeton d'accès.</param>
        /// <param name="dernierId">Le <see cref="DernierId"/> d'une session précédente, pour la
        /// reprendre ; <c>null</c> si aucune.</param>
        public FluxSse(string url, IConnexionSse connexion, ISourceDeJeton jetons, string dernierId = null)
        {
            this.url = url;
            this.connexion = connexion;
            this.jetons = jetons;
            this.dernierId = dernierId;
        }

        /// <summary>Un événement complet du flux.</summary>
        public event Action<EvenementSse> EvenementRecu;

        /// <summary>Un battement de cœur du serveur, une ligne de commentaire du flux.</summary>
        public event Action Battement;

        /// <summary>
        /// Une connexion terminée d'elle-même, avec le code HTTP de sa réponse, 0 sur une erreur
        /// réseau ; jamais après <see cref="Fermer"/>.
        /// </summary>
        public event Action<long> Ferme;

        /// <summary>
        /// Une connexion fermée parce que morte, sans octet depuis
        /// <see cref="DelaiDeConnexionMorteS"/> ; la réouverture suit.
        /// </summary>
        public event Action Morte;

        /// <summary>Un 401 sur un jeton obtenu en forçant : le flux reste fermé.</summary>
        public event Action Refuse;

        /// <summary>
        /// L'id à renvoyer en <c>Last-Event-ID</c> : celui du dernier événement levé, ou le
        /// <see cref="LecteurSse.DernierId"/> d'un morceau dont tous les événements ont été levés.
        /// Un événement lu mais pas encore levé quand un abonné ferme le flux est ainsi redemandé.
        /// </summary>
        public string DernierId => dernierId;

        /// <summary>Demande le jeton, puis ouvre la connexion ; sans effet si le flux n'est pas fermé.</summary>
        public void Ouvrir()
        {
            if (etat != Etat.Ferme)
                return;
            attenteS = 0;
            Demander();
        }

        /// <summary>
        /// Ferme le flux, sans reconnexion : la connexion ouverte, la réouverture attendue, ou le
        /// jeton attendu, qui n'ouvrira rien. Appelé par l'abonné d'un événement du flux, il arrête
        /// aussi la suite : aucun autre événement n'est levé, rien ne se rouvre.
        /// </summary>
        public void Fermer()
        {
            if (etat == Etat.Connecte)
                connexion.Fermer();
            etat = Etat.Ferme;
            demande++;
        }

        /// <summary>Fait avancer l'horloge : connexion morte, réouverture.</summary>
        /// <param name="maintenantS">Une horloge monotone, en secondes.</param>
        public void Tic(double maintenantS)
        {
            if (etat != Etat.Connecte && etat != Etat.AttenteDeReconnexion)
                return;
            depuisS ??= maintenantS;
            var ecouleS = maintenantS - depuisS.Value;
            if (etat == Etat.Connecte && ecouleS >= DelaiDeConnexionMorteS)
            {
                connexion.Fermer();
                if (Leve(Morte))
                    Reprendre(maintenantS);
            }
            else if (etat == Etat.AttenteDeReconnexion && ecouleS >= attenteS)
            {
                Demander();
            }
        }

        // async void : personne n'attend l'ouverture, et l'échec du relais est pris ici.
        async void Demander()
        {
            etat = Etat.AttenteDuJeton;
            var numero = ++demande;
            var forcer = forcerLeJeton;
            string jeton;
            try
            {
                jeton = await jetons.JetonAcces(forcer);
            }
            catch (Exception)
            {
                // Le relais n'a pas rendu de jeton, le réseau coupé par exemple : on réessaie
                // comme après une fin de connexion.
                if (numero == demande)
                    Reprendre(null);
                return;
            }

            if (numero != demande)
                return;
            jetonForce = forcer;
            forcerLeJeton = false;
            etat = Etat.Connecte;
            depuisS = null;
            // Chaque connexion repart d'un lecteur neuf, quel que soit le chemin qui l'ouvre : une
            // ligne coupée de la précédente ne déborde pas sur elle.
            lecteur = new LecteurSse(dernierId);
            connexion.Ouvrir(url, jeton, dernierId, Recevoir, Terminer);
        }

        void Recevoir(byte[] octets, int longueur)
        {
            depuisS = null;
            attenteS = 0;
            var evenements = lecteur.Lire(octets, longueur, out var battement);
            if (battement && !Leve(Battement))
                return;
            for (var i = 0; i < evenements.Count; i++)
            {
                dernierId = evenements[i].Id;
                if (!Leve(EvenementRecu, evenements[i]))
                    return;
            }

            dernierId = lecteur.DernierId;
        }

        void Terminer(long code)
        {
            if (!Leve(Ferme, code))
                return;
            if (code != NonAutorise)
            {
                Reprendre(null);
                return;
            }

            if (!jetonForce)
            {
                forcerLeJeton = true;
                Demander();
                return;
            }

            etat = Etat.Ferme;
            Refuse?.Invoke();
        }

        // Lèvent un événement ; faux si un abonné a fermé ou rouvert le flux pendant ce temps, et la
        // suite n'a alors plus lieu.
        bool Leve(Action evenement)
        {
            var numero = demande;
            evenement?.Invoke();
            return numero == demande;
        }

        bool Leve<T>(Action<T> evenement, T argument)
        {
            var numero = demande;
            evenement?.Invoke(argument);
            return numero == demande;
        }

        // Après une connexion morte, terminée sur un autre code que 401, ou un jeton manqué : la
        // suivante s'ouvre au DernierId, attenteS après depuisS, une attente qui double à chaque
        // fin de suite entre ses deux bornes.
        void Reprendre(double? depuisS)
        {
            etat = Etat.AttenteDeReconnexion;
            this.depuisS = depuisS;
            attenteS = Math.Min(Math.Max(2 * attenteS, DelaiDeReconnexionMinS), DelaiDeReconnexionMaxS);
        }
    }
}
