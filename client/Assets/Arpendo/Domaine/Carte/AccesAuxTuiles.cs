using System;

namespace Arpendo.Domaine.Carte
{
    /// <summary>
    /// Quand une requête peut partir chez Mapbox, et avec quel jeton : toutes dès qu'il y a un jeton ; après un
    /// refus — 401, 403 ou 429 —, une seule, qui essaie après chaque attente, jusqu'à ce que Mapbox en accepte une.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Un 401 ou un 403 retire le jeton, que <see cref="JetonDeCarte"/> redemande à ses attentes ; un 429 le garde.
    /// L'essai suivant attend son tour (<see cref="Espacement"/>), ou, après un 429, le délai de la réponse.
    /// </para>
    /// <para>
    /// La fin de l'essai, sinon : livré (2xx, 304) ou absent (404), son jeton est accepté, car Mapbox le contrôle avant
    /// de chercher la tuile (mesuré le 31 décembre 2026 : un jeu de tuiles inexistant, demandé avec un jeton invalide,
    /// rend 401) ; le refus se lève, et ces attentes repartent de zéro, jamais celles des demandes de jeton. En panne
    /// (tout autre statut), il est manqué : le suivant attend plus longtemps. Sans réponse (0), il ne dit rien de Mapbox :
    /// la même attente recommence.
    /// </para>
    /// <para>
    /// Une requête ne dit rien de ce qui a suivi son départ : partie avant un refus ou avant sa fin, elle ne change
    /// plus rien, qu'elle soit refusée ou acceptée. Le refus d'un jeton déjà remplacé ou expiré n'en est pas un.
    /// </para>
    /// <para>
    /// Limite : le refus ne se lève que par une requête. Celles qui ont été refusées attendent ; si toutes sont
    /// annulées, il dure jusqu'à la suivante.
    /// </para>
    /// </remarks>
    public sealed class AccesAuxTuiles
    {
        readonly JetonDeCarte jeton;
        readonly Func<DateTimeOffset> horloge;
        readonly Espacement espacement = new Espacement();

        // Change au premier refus, puis à chaque essai manqué : une requête partie dans une autre période est tardive.
        int periode;
        bool essaiEnRoute;

        /// <summary>L'accès, sans refus.</summary>
        /// <param name="jeton">Le jeton des requêtes, que son pilote demande et renouvelle.</param>
        /// <param name="horloge">Rend l'heure du téléphone, celle que reçoit <paramref name="jeton"/>.</param>
        /// <exception cref="ArgumentNullException">Un des deux est <c>null</c>.</exception>
        public AccesAuxTuiles(JetonDeCarte jeton, Func<DateTimeOffset> horloge)
        {
            this.jeton = jeton ?? throw new ArgumentNullException(nameof(jeton));
            this.horloge = horloge ?? throw new ArgumentNullException(nameof(horloge));
        }

        /// <summary>Mapbox refuse les requêtes, et n'en a accepté aucune depuis.</summary>
        public bool EnRefus { get; private set; }

        /// <summary>Le jeton courant, hors de toute requête ; <c>null</c> sans jeton valide.</summary>
        public string Jeton => jeton.Courant(horloge());

        /// <summary>Demande à faire partir une requête, à chaque tentative.</summary>
        /// <returns>Son départ, dont la fin est à rendre (<see cref="Depart.Finir"/>) quoi qu'il arrive ; <c>null</c>
        /// si elle doit attendre : à redemander à l'image suivante.</returns>
        public Depart Partir()
        {
            var maintenant = horloge();
            var courant = jeton.Courant(maintenant);
            if (courant == null || EnRefus && (essaiEnRoute || espacement.EnCours(maintenant)))
                return null;
            essaiEnRoute = EnRefus;
            return new Depart(this, courant, periode);
        }

        bool Finir(Depart depart, long statut, int? delaiSecondes)
        {
            var jetonRefuse = statut == 401 || statut == 403;
            var refusee = jetonRefuse || statut == 429;
            if (depart.Periode != periode)
                return refusee;

            essaiEnRoute = false;
            if ((statut >= 200 && statut < 300) || statut == 304 || statut == 404)
                LeverLeRefus();
            else if (statut == 0)
                espacement.Recommencer(horloge());
            else if (EnRefus || statut == 429 || (jetonRefuse && depart.Jeton == Jeton))
                RetenirLesAutres();
            return refusee;

            void RetenirLesAutres()
            {
                espacement.Manquer(horloge(), statut == 429 && delaiSecondes > 0 ? TimeSpan.FromSeconds(delaiSecondes.Value) : (TimeSpan?)null);
                if (jetonRefuse)
                    jeton.Refuser(depart.Jeton);
                periode++;
                EnRefus = true;
            }
        }

        void LeverLeRefus()
        {
            espacement.RemettreAZero();
            EnRefus = false;
        }

        /// <summary>Une requête partie, avec le jeton de son adresse.</summary>
        public sealed class Depart
        {
            readonly AccesAuxTuiles acces;
            bool fini;

            internal Depart(AccesAuxTuiles acces, string jeton, int periode)
            {
                this.acces = acces;
                Jeton = jeton;
                Periode = periode;
            }

            /// <summary>Le jeton de la requête, à garder en mémoire seulement : ni disque ni journal.</summary>
            public string Jeton { get; }

            internal int Periode { get; }

            /// <summary>La requête a fini, de quelque façon que ce soit. Sans effet la deuxième fois.</summary>
            /// <param name="statut">Le statut HTTP de la réponse ; 0 sans réponse entière : sans réseau, délai
            /// dépassé, requête annulée, source détruite, exception.</param>
            /// <param name="delaiSecondes">Le délai que donne la réponse, lu sur un 429 seulement ; <c>null</c> ou
            /// nul, elle n'en donne pas.</param>
            /// <returns>Vrai si Mapbox l'a refusée : une tuile est à redemander, au lieu d'échouer.</returns>
            public bool Finir(long statut, int? delaiSecondes = null)
            {
                if (fini)
                    return false;
                fini = true;
                return acces.Finir(this, statut, delaiSecondes);
            }
        }
    }
}
