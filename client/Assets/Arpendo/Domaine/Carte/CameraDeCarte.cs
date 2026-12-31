using System;
using System.Collections.Generic;

namespace Arpendo.Domaine.Carte
{
    /// <summary>
    /// La caméra de la carte (spec UX §7.2) : elle suit un point, ou reste libre là où le joueur l'a menée.
    /// Elle reçoit les doigts, « Recentrer » et le temps qui passe, et rend la <see cref="Vue"/> à montrer.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Un doigt qui glisse de <see cref="SeuilDeGlissement"/> la libère ; le point du sol qu'il tient reste
    /// ensuite sous lui. Deux doigts zooment et tournent, sans jamais la libérer : en suivi autour du point,
    /// en libre autour du sol sous leur milieu. Au-delà, seuls les deux premiers posés comptent, et tout
    /// doigt posé ou levé commence un geste neuf, sans que la vue bouge.
    /// </para>
    /// <para>
    /// Les positions des doigts sont en dp depuis le centre de la vue. Les distances au sol sont en mètres
    /// Mercator, ceux du SDK Mapbox : plus courts que les vrais, d'autant plus qu'on s'éloigne de l'équateur.
    /// </para>
    /// </remarks>
    public sealed class CameraDeCarte
    {
        /// <summary>Le plus petit zoom.</summary>
        public const double ZoomMinimal = 6;

        /// <summary>Le plus grand zoom.</summary>
        public const double ZoomMaximal = 18;

        /// <summary>Le champ de vision vertical, en degrés.</summary>
        public const double ChampVertical = 60;

        /// <summary>Le glissement qui fait passer en libre, en dp (spec UX §7.2).</summary>
        public const double SeuilDeGlissement = 24;

        // En degrés : une rotation plus petite, le dernier doigt levé, n'était pas voulue.
        const double SeuilDeRetourAuNord = 7;

        // « Recentrer » garde un zoom d'au moins 14, et ramène les autres à 16.
        const double ZoomGarde = 14;
        const double ZoomDeRecentrage = 16;

        readonly Func<int> dureeDuRetourMs;

        // Les doigts posés, dans l'ordre de leur pose.
        readonly List<(int Doigt, (double X, double Y) Position)> doigts =
            new List<(int, (double, double))>();

        PointDeCarte pointSuivi;
        double hauteur = 800;

        // Le début du geste : où il était à l'écran et, en libre, le point du sol qu'il tient.
        (double X, double Y) origine;
        PointMercator ancre;

        // Null quand le geste est à un doigt.
        GesteADeuxDoigts pincement;

        // Null hors d'un retour. Jamais en même temps qu'un doigt posé.
        RetourDeCamera retour;

        /// <summary>Une caméra en suivi, centrée sur le point, nord en haut.</summary>
        /// <param name="pointSuivi">Le point à suivre.</param>
        /// <param name="zoom">Le zoom, ramené dans ses bornes.</param>
        /// <param name="inclinaison">L'angle de la caméra sous l'horizon, en degrés, qui ne change pas ;
        /// 90 : à la verticale.</param>
        /// <param name="dureeDuRetourMs">La durée d'un retour, en millisecondes, relue à chacun ; 0 quand
        /// le système coupe les animations.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="inclinaison"/> dépasse 90°, ou
        /// montrerait l'horizon ; ou <paramref name="zoom"/> est infini ou <c>NaN</c>.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="dureeDuRetourMs"/> est
        /// <c>null</c>.</exception>
        public CameraDeCarte(PointDeCarte pointSuivi, double zoom, double inclinaison, Func<int> dureeDuRetourMs)
        {
            if (!(inclinaison > ChampVertical / 2 && inclinaison <= 90))
                throw new ArgumentOutOfRangeException(nameof(inclinaison), inclinaison, "L'écran entier regarde le sol.");
            this.dureeDuRetourMs = dureeDuRetourMs ?? throw new ArgumentNullException(nameof(dureeDuRetourMs));
            this.pointSuivi = pointSuivi;
            Inclinaison = inclinaison;
            Vue = new VueDeCarte(
                PointMercator.DansLeCarre(pointSuivi),
                Math.Clamp(Mesure.Finie(zoom, nameof(zoom)), ZoomMinimal, ZoomMaximal),
                0);
        }

        /// <summary>
        /// La vue, le point suivi, l'état ou la visibilité de « Recentrer » a changé, ou un retour commence ou
        /// finit. Jamais levé si rien n'a changé.
        /// </summary>
        public event Action Changee;

        /// <summary>Le point que la caméra garde au centre, en suivi.</summary>
        public PointDeCarte PointSuivi
        {
            get => pointSuivi;
            set
            {
                var avant = Constat;
                pointSuivi = value;
                // « Recentrer » y mène, sans saut.
                if (Etat == EtatDeCamera.Suivi && !EnRecentrage)
                    Centrer(pointSuivi);
                Signaler(avant);
            }
        }

        /// <summary>Où est le point suivi, en mètres Mercator depuis le centre de la vue, par le plus court chemin en
        /// longitude ; hors du carré de Mercator, le plus proche sur son bord, comme le centre.</summary>
        public (double Est, double Nord) PointSuiviDepuisLeCentre =>
            PointMercator.De(Vue.Centre).Vers(PointMercator.De(PointMercator.DansLeCarre(pointSuivi)));

        /// <summary>Suivie ou libre.</summary>
        public EtatDeCamera Etat { get; private set; }

        /// <summary>Ce que la caméra regarde.</summary>
        public VueDeCarte Vue { get; private set; }

        /// <summary>L'angle de la caméra sous l'horizon, en degrés.</summary>
        public double Inclinaison { get; }

        /// <summary>Vrai en libre, ou carte tournée ; un retour en cours compte pour fini.</summary>
        public bool RecentrerVisible => Etat == EtatDeCamera.Libre || (!EnRetour && Vue.Orientation != 0);

        /// <summary>La distance de la caméra au centre de la vue, en mètres Mercator.</summary>
        public double Distance => ProjectionAuSol.Distance(Vue.Zoom);

        /// <summary>La hauteur de la vue, en dp ; 800 au départ, l'écran de référence de la spec UX §0.</summary>
        /// <exception cref="ArgumentOutOfRangeException">La valeur n'est pas une hauteur : nulle, négative,
        /// infinie ou <c>NaN</c>.</exception>
        public double Hauteur
        {
            get => hauteur;
            set
            {
                if (!(value > 0 && value < double.PositiveInfinity))
                    throw new ArgumentOutOfRangeException(nameof(value), value, "Une vue a une hauteur.");
                hauteur = value;
            }
        }

        /// <summary>Vrai pendant un retour.</summary>
        public bool EnRetour => retour != null;

        // Vrai pendant le retour de « Recentrer », faux pendant celui du nord seul.
        bool EnRecentrage => retour?.EtatAvant != null;

        // Ce dont un changement lève Changee.
        (VueDeCarte, PointDeCarte, EtatDeCamera, bool, bool) Constat => (Vue, pointSuivi, Etat, RecentrerVisible, EnRetour);

        /// <summary>
        /// Un doigt se pose sur la carte. Il interrompt un retour, là où il en est ; si c'est celui de
        /// « Recentrer », l'état d'avant revient, et une caméra rendue au suivi se centre sur le point.
        /// </summary>
        /// <param name="doigt">L'identifiant du doigt.</param>
        /// <param name="x">Sa position, en dp depuis le centre de la vue, vers la droite.</param>
        /// <param name="y">Sa position, en dp depuis le centre de la vue, vers le bas.</param>
        /// <exception cref="ArgumentOutOfRangeException">La position est infinie ou <c>NaN</c>.</exception>
        public void Poser(int doigt, double x, double y) => PoserUnDoigt(doigt, x, y, dejaGlisse: false);

        /// <summary>
        /// Un doigt posé ailleurs, sur un contrôle, arrive sur la carte après avoir glissé de
        /// <see cref="SeuilDeGlissement"/> : comme <see cref="Poser"/>, mais seul, il libère la caméra aussitôt.
        /// Le chemin déjà fait ne se rattrape pas.
        /// </summary>
        /// <param name="doigt">L'identifiant du doigt.</param>
        /// <param name="x">Sa position, en dp depuis le centre de la vue, vers la droite.</param>
        /// <param name="y">Sa position, en dp depuis le centre de la vue, vers le bas.</param>
        /// <exception cref="ArgumentOutOfRangeException">La position est infinie ou <c>NaN</c>.</exception>
        public void PoserEnGlissant(int doigt, double x, double y) => PoserUnDoigt(doigt, x, y, dejaGlisse: true);

        /// <summary>Un doigt posé se déplace. Un doigt inconnu est ignoré.</summary>
        /// <param name="doigt">L'identifiant du doigt.</param>
        /// <param name="x">Sa position, en dp depuis le centre de la vue, vers la droite.</param>
        /// <param name="y">Sa position, en dp depuis le centre de la vue, vers le bas.</param>
        /// <exception cref="ArgumentOutOfRangeException">La position est infinie ou <c>NaN</c>.</exception>
        public void Bouger(int doigt, double x, double y) => Bouger(new[] { (doigt, x, y) });

        /// <summary>
        /// Des doigts posés se déplacent ensemble, dans la même image : le geste se mesure une fois, tous à leur
        /// place. L'un après l'autre, deux doigts qui glissent côte à côte passeraient pour une rotation.
        /// </summary>
        /// <param name="places">Chaque doigt et sa position, comme pour un seul. Un doigt inconnu est ignoré.</param>
        /// <exception cref="ArgumentOutOfRangeException">Une position est infinie ou <c>NaN</c> : aucun doigt n'a
        /// bougé.</exception>
        public void Bouger(IReadOnlyCollection<(int Doigt, double X, double Y)> places)
        {
            foreach (var (_, x, y) in places)
            {
                Mesure.Finie(x, nameof(x));
                Mesure.Finie(y, nameof(y));
            }

            var avant = Constat;
            var leGesteBouge = false;
            foreach (var (doigt, x, y) in places)
            {
                var rang = Rang(doigt);
                if (rang < 0 || doigts[rang].Position == (x, y))
                    continue;
                doigts[rang] = (doigt, (x, y));
                leGesteBouge |= rang < 2;
            }
            if (!leGesteBouge)
                return;
            if (pincement == null)
                Glisser();
            else
                Pincer();
            Signaler(avant);
        }

        /// <summary>
        /// Un doigt se lève. Un doigt inconnu est ignoré. Pas de position : celle d'une levée n'est pas sûre.
        /// </summary>
        /// <param name="doigt">L'identifiant du doigt.</param>
        public void Lever(int doigt)
        {
            if (Rang(doigt) >= 0)
                Oublier(pose => pose.Doigt == doigt);
        }

        /// <summary>
        /// Lève tous les doigts, comme un par un : le système peut en perdre les levées. Un doigt resté posé
        /// ferait un pincement du prochain glissement. Sans doigt posé, ne fait rien.
        /// </summary>
        public void LeverTous()
        {
            if (doigts.Count > 0)
                Oublier(_ => true);
        }

        /// <summary>
        /// Reprend le suivi aussitôt, puis glisse jusqu'au point suivi, nord en haut. Les doigts posés
        /// sont oubliés. Sans effet si un tel retour est déjà en cours.
        /// </summary>
        public void Recentrer()
        {
            if (EnRecentrage)
                return;
            // D'abord : si la lire lève une exception, rien n'a changé.
            var dureeMs = dureeDuRetourMs();
            var avant = Constat;
            doigts.Clear();
            var zoom = Vue.Zoom >= ZoomGarde ? Vue.Zoom : ZoomDeRecentrage;
            var etatAvant = Etat;
            Etat = EtatDeCamera.Suivi;
            Lancer(RetourDeCamera.VersLePoint(Vue, etatAvant, zoom, dureeMs));
            Signaler(avant);
        }

        /// <summary>Fait avancer le retour en cours ; sans retour, ne fait rien.</summary>
        /// <param name="ms">Le temps passé depuis l'appel précédent, en millisecondes.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="ms"/> est négatif, infini ou
        /// <c>NaN</c>.</exception>
        public void Avancer(double ms)
        {
            if (Mesure.Finie(ms, nameof(ms)) < 0)
                throw new ArgumentOutOfRangeException(nameof(ms), ms, "Le temps ne recule pas.");
            if (!EnRetour)
                return;
            var avant = Constat;
            AvancerLeRetour(ms);
            Signaler(avant);
        }

        void PoserUnDoigt(int doigt, double x, double y, bool dejaGlisse)
        {
            var position = (Mesure.Finie(x, nameof(x)), Mesure.Finie(y, nameof(y)));
            var avant = Constat;
            Interrompre();
            // Le système a pu perdre sa levée.
            doigts.RemoveAll(pose => pose.Doigt == doigt);
            doigts.Add((doigt, position));
            CommencerUnGeste();
            if (dejaGlisse && doigts.Count == 1)
                Etat = EtatDeCamera.Libre;
            Signaler(avant);
        }

        void Lancer(RetourDeCamera nouveau)
        {
            retour = nouveau;
            // Une durée nulle finit ici.
            AvancerLeRetour(0);
        }

        void AvancerLeRetour(double ms)
        {
            Vue = retour.Avancer(ms, PointMercator.DansLeCarre(pointSuivi), Vue.Centre);
            if (retour.Fini)
                retour = null;
        }

        // Une caméra restée « suivie » loin du point n'aurait plus de bouton pour y revenir.
        void Interrompre()
        {
            if (retour?.EtatAvant is EtatDeCamera etatAvant)
            {
                Etat = etatAvant;
                if (Etat == EtatDeCamera.Suivi)
                    Centrer(pointSuivi);
            }
            retour = null;
        }

        void Oublier(Predicate<(int Doigt, (double X, double Y) Position)> leve)
        {
            var retourAuNord = doigts.TrueForAll(leve) && Vue.Orientation != 0 && Math.Abs(Vue.Orientation) < SeuilDeRetourAuNord;
            // Avant toute écriture : si la lire lève une exception, rien n'a changé.
            var dureeMs = retourAuNord ? dureeDuRetourMs() : 0;
            var avant = Constat;
            doigts.RemoveAll(leve);
            CommencerUnGeste();
            if (retourAuNord)
                Lancer(RetourDeCamera.VersLeNord(Vue, dureeMs));
            Signaler(avant);
        }

        int Rang(int doigt) => doigts.FindIndex(pose => pose.Doigt == doigt);

        // Ce que le geste tient de l'écran : le doigt, ou le milieu des deux premiers.
        (double X, double Y) Appui
        {
            get
            {
                var (x, y) = doigts[0].Position;
                if (doigts.Count < 2)
                    return (x, y);
                var (autreX, autreY) = doigts[1].Position;
                return ((x + autreX) / 2, (y + autreY) / 2);
            }
        }

        void CommencerUnGeste()
        {
            if (doigts.Count == 0)
                return;
            pincement = doigts.Count < 2 ? null : new GesteADeuxDoigts(doigts[0].Position, doigts[1].Position);
            origine = Appui;
            ancre = SolSous(origine);
        }

        void Glisser()
        {
            if (Etat == EtatDeCamera.Libre)
            {
                TenirLAncre();
                return;
            }
            var (x, y) = (Appui.X - origine.X, Appui.Y - origine.Y);
            if (Math.Sqrt(x * x + y * y) < SeuilDeGlissement)
                return;
            Etat = EtatDeCamera.Libre;
            ancre = SolSous(Appui);
        }

        void Pincer()
        {
            var (zoom, rotation) = pincement.Suivre(doigts[0].Position, doigts[1].Position);
            Vue = new VueDeCarte(
                Vue.Centre,
                Math.Clamp(Vue.Zoom + zoom, ZoomMinimal, ZoomMaximal),
                Angles.Normaliser(Vue.Orientation - rotation));
            if (Etat == EtatDeCamera.Libre)
                TenirLAncre();
        }

        PointMercator SolSous((double X, double Y) ecran)
        {
            var (est, nord) = Decalage(ecran);
            return PointMercator.De(Vue.Centre).Decaler(est, nord);
        }

        void TenirLAncre()
        {
            var (est, nord) = Decalage(Appui);
            Centrer(ancre.Decaler(-est, -nord).EnDegres());
        }

        (double Est, double Nord) Decalage((double X, double Y) ecran) =>
            ProjectionAuSol.Decalage(ecran, Vue, Inclinaison, ChampVertical, hauteur);

        void Centrer(PointDeCarte centre) =>
            Vue = new VueDeCarte(PointMercator.DansLeCarre(centre), Vue.Zoom, Vue.Orientation);

        void Signaler((VueDeCarte, PointDeCarte, EtatDeCamera, bool, bool) avant)
        {
            if (!avant.Equals(Constat))
                Changee?.Invoke();
        }
    }
}
