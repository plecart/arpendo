using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Partie
{
    /// <summary>L'action en cours dans le parcours d'entrée en partie : une seule à la fois.</summary>
    public enum ActionDeLAccueil
    {
        /// <summary>Aucune : les gestes ont leur effet.</summary>
        Aucune,

        /// <summary>« Créer la partie » : le serveur dit si le joueur a déjà une partie ; rien n'est créé.</summary>
        Creation,

        /// <summary>« Rejoindre » : le code se vérifie.</summary>
        Verification,

        /// <summary>La grille se relit ; <see cref="EntreeEnPartie.Grille"/> le dit aussi.</summary>
        LectureDesCouleurs,

        /// <summary>« Jouer » : la partie se crée ou se rejoint.</summary>
        Entree,
    }

    /// <summary>La page affichée du parcours d'entrée en partie (spec UX §5 à §6).</summary>
    public enum PageDEntree
    {
        /// <summary>L'Accueil : créer, ou rejoindre par un code.</summary>
        Accueil,

        /// <summary>Le choix de la couleur.</summary>
        Couleur,

        /// <summary>L'avertissement « Lève la tête ».</summary>
        LeveLaTete,
    }

    /// <summary>L'état de la grille des couleurs (spec UX §5.3, « États d'une couleur »).</summary>
    public enum EtatDeLaGrille
    {
        /// <summary>Les couleurs prises sont connues.</summary>
        Prete,

        /// <summary>Elles se relisent ; les dernières connues restent rendues, à la vue de tenir le délai de
        /// l'attente subie avant son indicateur (spec UX §13.2).</summary>
        Lecture,

        /// <summary>Leur lecture a échoué : le message et « Réessayer » à la place de la grille.</summary>
        Erreur,
    }

    /// <summary>
    /// La logique du parcours d'entrée en partie (spec UX §5 à §6) : créer une partie ou en rejoindre une par
    /// son code, choisir sa couleur, accepter une fois l'avertissement « Lève la tête », entrer. La vue lui
    /// donne les gestes et affiche ses sorties à chaque <see cref="Change"/>. Une instance par arrivée sur
    /// l'Accueil.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Un geste est sans effet pendant une action, frappe du code comprise ; seul <see cref="Revenir"/>
    /// interrompt une lecture des couleurs, dont la réponse est alors périmée. Un geste qui a un effet efface
    /// le message du précédent.
    /// </para>
    /// <para>
    /// Une entrée sans réponse exploitable a pu inscrire le joueur, ou le peut encore : sa partie active est
    /// relue avant tout message, puis à chaque <c>deja_dans_une_partie</c>, qui dirait sinon au joueur sa
    /// propre entrée comme un refus.
    /// </para>
    /// <para>
    /// Une exception d'un appel laisse l'écran comme un serveur injoignable, et remonte par la tâche du geste
    /// qui l'a lancé : à la vue de la journaliser. Celle de la date de l'avertissement remonte de même, sans
    /// rien changer à l'écran.
    /// </para>
    /// </remarks>
    public sealed class EntreeEnPartie
    {
        const string DejaDansUnePartie = "deja_dans_une_partie";
        const string CouleurPrise = "couleur_prise";
        const string ServeurInjoignable = "attenteServeurInjoignable";

        // Où s'affiche le message : il n'y en a qu'un.
        enum Lieu
        {
            Aucun,
            SousRejoindre,
            SousCreer,
            SousLaGrille,
            SurJouer,
        }

        readonly IPartieDuJoueur partie;
        readonly IReadOnlyDictionary<string, string> textes;

        // Le parcours vient de « Rejoindre », et non de « Créer la partie ».
        bool parLeCode;
        bool grilleEnErreur;

        // Le message, par sa clé dans la table des textes, et son icône.
        Lieu lieu;
        string cle;
        IconeDeMessage icone;

        // Un envoi dont aucune réponse n'a dit que le joueur n'est pas inscrit. Aucune partie active ne le
        // prouve pas : l'envoi peut encore aboutir.
        bool envoiSansReponse;

        // Avance au retour à l'Accueil et à la fin : une réponse demandée à une autre version est périmée.
        int version;

        // La date de l'acceptation est sur le compte : le serveur l'a dit, ou son envoi a abouti.
        bool dateInscrite;

        bool fini;

        /// <summary>L'Accueil, la durée présélectionnée et le champ du code vide.</summary>
        /// <param name="partie">La partie du joueur.</param>
        /// <param name="textes">La table des textes.</param>
        /// <param name="avertissementAccepte">Vrai si le compte a déjà accepté l'avertissement.</param>
        public EntreeEnPartie(IPartieDuJoueur partie, IReadOnlyDictionary<string, string> textes, bool avertissementAccepte)
        {
            this.partie = partie;
            this.textes = textes;
            AvertissementAccepte = dateInscrite = avertissementAccepte;
        }

        /// <summary>La durée choisie, 24 h au départ.</summary>
        public DureeDePartie Duree { get; private set; } = DureeDePartie.Preselection;

        /// <summary>Le code saisi, normalisé (<see cref="CodeDePartie"/>).</summary>
        public string Code { get; private set; } = "";

        /// <summary>L'action en cours : son bouton passe en indicateur.</summary>
        public ActionDeLAccueil ActionEnCours { get; private set; }

        /// <summary>La page affichée.</summary>
        public PageDEntree Page { get; private set; }

        /// <summary>L'avertissement est accepté : le bouton de la couleur dit « Jouer » ; il dit « Suivant »
        /// sinon.</summary>
        public bool AvertissementAccepte { get; private set; }

        /// <summary>Les <c>color_id</c> pris, les derniers connus ; aucun pour une partie à créer.</summary>
        public IReadOnlyList<int> CouleursPrises { get; private set; } = Array.Empty<int>();

        /// <summary>Le <c>color_id</c> choisi, ou <c>null</c>.</summary>
        public int? CouleurChoisie { get; private set; }

        /// <summary>L'état de la grille.</summary>
        public EtatDeLaGrille Grille =>
            ActionEnCours == ActionDeLAccueil.LectureDesCouleurs ? EtatDeLaGrille.Lecture
            : grilleEnErreur ? EtatDeLaGrille.Erreur
            : EtatDeLaGrille.Prete;

        /// <summary>Le message sous « Rejoindre une partie », ou une chaîne vide.</summary>
        public string MessageDeRejoindre => Message(Lieu.SousRejoindre);

        /// <summary>L'icône devant <see cref="MessageDeRejoindre"/> : ✕ sur un refus du code, ⚠ sur une panne, où
        /// rien n'est refusé.</summary>
        public IconeDeMessage IconeDeRejoindre => Icone(Lieu.SousRejoindre);

        /// <summary>Le code est refusé : le contour du champ passe en <c>danger</c> (spec UX §1.9).</summary>
        public bool CodeRefuse => IconeDeRejoindre == IconeDeMessage.Erreur;

        /// <summary>Le message sous « Créer ta partie », ou une chaîne vide.</summary>
        public string MessageDeCreer => Message(Lieu.SousCreer);

        /// <summary>L'icône devant <see cref="MessageDeCreer"/> : ⚠, une panne étant son seul échec.</summary>
        public IconeDeMessage IconeDeCreer => Icone(Lieu.SousCreer);

        /// <summary>Le message de la grille, ou une chaîne vide : l'échec de sa lecture tant qu'elle est en
        /// erreur, ou la couleur choisie qui vient d'être prise.</summary>
        public string MessageDeLaGrille => Grille == EtatDeLaGrille.Erreur ? textes["couleursErreur"] : Message(Lieu.SousLaGrille);

        /// <summary>Le message au-dessus de « Jouer », sur la page affichée, ou une chaîne vide.</summary>
        public string MessageDeJouer => Message(Lieu.SurJouer);

        /// <summary>« Créer la partie » est actif.</summary>
        public bool PeutCreer => AccueilLibre;

        /// <summary>« Rejoindre » est actif : le code est complet.</summary>
        public bool PeutRejoindre => AccueilLibre && Code.Length == CodeDePartie.Longueur;

        /// <summary>« Suivant » est actif : une couleur est choisie, et l'avertissement reste à accepter.</summary>
        public bool PeutContinuer => CouleurLibre && CouleurChoisie != null && !AvertissementAccepte;

        /// <summary>« Jouer » est actif : sur la page des couleurs, une couleur choisie et l'avertissement déjà
        /// accepté ; sur « Lève la tête », toujours, hors d'une entrée.</summary>
        public bool PeutJouer =>
            Page == PageDEntree.LeveLaTete ? ActionEnCours == ActionDeLAccueil.Aucune
            : CouleurLibre && CouleurChoisie != null && AvertissementAccepte;

        /// <summary>« Réessayer » est offert, à la place de la grille.</summary>
        public bool PeutReessayer => CouleurLibre && grilleEnErreur;

        /// <summary>Le retour a un effet : hors de l'Accueil, et jamais pendant l'entrée, qui peut être en train
        /// d'inscrire le joueur.</summary>
        public bool PeutRevenir => Page != PageDEntree.Accueil && ActionEnCours != ActionDeLAccueil.Entree;

        /// <summary>Signalé après chaque changement d'une sortie.</summary>
        public event Action Change;

        /// <summary>
        /// Signalé une seule fois, quand la séquence de démarrage est à reprendre depuis sa première étape :
        /// le joueur a une partie active, ou elle seule sait traiter ce qui est arrivé — session perdue,
        /// compte banni, mise à jour requise. Plus aucun geste ni réponse n'a d'effet ensuite.
        /// </summary>
        public event Action SequenceAReprendre;

        bool AccueilLibre => !fini && Page == PageDEntree.Accueil && ActionEnCours == ActionDeLAccueil.Aucune;

        // La fin ramène à l'Accueil.
        bool CouleurLibre => Page == PageDEntree.Couleur && ActionEnCours == ActionDeLAccueil.Aucune;

        /// <summary>Une couleur est tappable : la grille est prête, et elle n'est pas prise.</summary>
        /// <param name="colorId">Un <c>color_id</c>.</param>
        /// <returns>Vrai aussi pour la couleur déjà choisie.</returns>
        public bool PeutChoisir(int colorId) =>
            CouleurLibre && !grilleEnErreur && PaletteDesJoueurs.Contient(colorId) && !CouleursPrises.Contains(colorId);

        /// <summary>Un cran du curseur de durée.</summary>
        /// <param name="duree">La durée.</param>
        public void ChoisirLaDuree(DureeDePartie duree)
        {
            if (!AccueilLibre || duree == Duree)
                return;
            Duree = duree;
            Effacer();
            Change?.Invoke();
        }

        /// <summary>Une frappe dans le champ du code.</summary>
        /// <param name="texte">Le texte du champ, que <see cref="CodeDePartie.Saisir"/> filtre.</param>
        public void Saisir(string texte)
        {
            var code = CodeDePartie.Saisir(Code, texte);
            if (!AccueilLibre || code == Code)
                return;
            Code = code;
            Effacer();
            Change?.Invoke();
        }

        /// <summary>« Coller » : le code que porte le texte remplace la saisie ; sans code, rien ne change. Rien ne
        /// part tout seul.</summary>
        /// <param name="texte">Le texte du presse-papiers, où cherche <see cref="CodeDePartie.Trouver"/>.</param>
        public void Coller(string texte)
        {
            if (!AccueilLibre || !(CodeDePartie.Trouver(texte) is string code))
                return;
            Code = code;
            Effacer();
            Change?.Invoke();
        }

        /// <summary>« Créer la partie » : ouvre la page des couleurs si le joueur n'a pas de partie active.</summary>
        /// <returns>La lecture lancée, une tâche terminée si <see cref="PeutCreer"/> est faux.</returns>
        public Task Creer() => Geste(PeutCreer, ActionDeLAccueil.Creation, PreparerLaCreation);

        /// <summary>« Rejoindre » : vérifie le code, et ouvre la page des couleurs s'il se rejoint.</summary>
        /// <returns>La vérification lancée, une tâche terminée si <see cref="PeutRejoindre"/> est faux.</returns>
        public Task Rejoindre() => Geste(PeutRejoindre, ActionDeLAccueil.Verification, LireLesCouleurs);

        /// <summary>Le toucher d'une couleur. Sans effet si <see cref="PeutChoisir"/> est faux.</summary>
        /// <param name="colorId">Son <c>color_id</c>.</param>
        public void ChoisirLaCouleur(int colorId)
        {
            if (!PeutChoisir(colorId) || colorId == CouleurChoisie)
                return;
            CouleurChoisie = colorId;
            Effacer();
            Change?.Invoke();
        }

        /// <summary>« Réessayer » : relit les couleurs.</summary>
        /// <returns>La lecture lancée, une tâche terminée si <see cref="PeutReessayer"/> est faux.</returns>
        public Task Reessayer() => Geste(PeutReessayer, ActionDeLAccueil.LectureDesCouleurs, LireLesCouleurs);

        /// <summary>
        /// Le retour de l'application au premier plan : relit les couleurs d'une partie à rejoindre, sur leur
        /// page seulement. Sans effet sinon. Ce n'est pas un geste du joueur : le message reste.
        /// </summary>
        /// <returns>La lecture lancée, une tâche terminée sinon.</returns>
        public Task RevenirAuPremierPlan() =>
            CouleurLibre && parLeCode ? Mener(ActionDeLAccueil.LectureDesCouleurs, LireLesCouleurs) : Task.CompletedTask;

        /// <summary>« Suivant » : mène à « Lève la tête », sans rien envoyer ni accepter. Sans effet si
        /// <see cref="PeutContinuer"/> est faux.</summary>
        public void Suivant()
        {
            if (!PeutContinuer)
                return;
            Page = PageDEntree.LeveLaTete;
            Effacer();
            Change?.Invoke();
        }

        /// <summary>
        /// « Jouer » : crée la partie, ou la rejoint, en un seul envoi. Sur « Lève la tête », il accepte aussi
        /// l'avertissement, et en envoie la date à chaque appui, le serveur gardant la première ; sur les couleurs, il
        /// la renvoie tant qu'aucun envoi n'a abouti. Elle et l'entrée partent sans s'attendre, et l'échec de la date
        /// ne se voit pas.
        /// </summary>
        /// <returns>L'entrée lancée, et l'envoi de la date ; une tâche terminée si <see cref="PeutJouer"/> est
        /// faux.</returns>
        public Task Jouer()
        {
            if (!PeutJouer || (Page == PageDEntree.Couleur && dateInscrite))
                return Entrer();
            AvertissementAccepte = true;
            var date = DaterLAvertissement();
            // Une date qui rend la main aussitôt à la séquence laisse PeutJouer faux : rien d'autre ne part.
            return Task.WhenAll(Entrer(), date);
        }

        /// <summary>
        /// Le retour Android : de « Lève la tête » aux couleurs, qui se relisent si la partie se rejoint par son
        /// code ; des couleurs à l'Accueil, la couleur oubliée et une lecture en cours périmée. Sans effet si
        /// <see cref="PeutRevenir"/> est faux.
        /// </summary>
        /// <returns>La lecture lancée, une tâche terminée sinon.</returns>
        public Task Revenir()
        {
            if (!PeutRevenir)
                return Task.CompletedTask;
            if (Page == PageDEntree.LeveLaTete)
            {
                Page = PageDEntree.Couleur;
                Effacer();
                if (parLeCode)
                    return Mener(ActionDeLAccueil.LectureDesCouleurs, LireLesCouleurs);
            }
            else
            {
                version++;
                RevenirALAccueil();
            }
            Change?.Invoke();
            return Task.CompletedTask;
        }

        string Message(Lieu demande) => lieu == demande ? textes[cle] : "";

        IconeDeMessage Icone(Lieu demande) => lieu == demande ? icone : IconeDeMessage.Aucune;

        void Dire(Lieu ou, string texte, IconeDeMessage sorte = IconeDeMessage.Aucune) => (lieu, cle, icone) = (ou, texte, sorte);

        void Effacer() => Dire(Lieu.Aucun, null);

        Task Geste(bool permis, ActionDeLAccueil action, Func<Task> derouler)
        {
            if (!permis)
                return Task.CompletedTask;
            Effacer();
            return Mener(action, derouler);
        }

        async Task Mener(ActionDeLAccueil action, Func<Task> derouler)
        {
            var demandee = version;
            Passer(action);
            try
            {
                await derouler();
            }
            catch
            {
                if (demandee == version)
                    Echouer();
                throw;
            }
        }

        async Task PreparerLaCreation()
        {
            var lue = await LireMaPartie();
            if (lue == null)
                return;
            if (lue.Lue)
                OuvrirLesCouleurs(parUnCode: false, Array.Empty<int>());
            else
                Echouer(lue.Issue);
        }

        // Les couleurs prises de la partie du code : elles ouvrent la page, ou remplacent celles de la grille.
        async Task LireLesCouleurs()
        {
            var reponse = await Attendre(partie.VerifierLeCode(Code), rendue => rendue.Issue);
            if (reponse == null)
                return;
            if (reponse.CouleursPrises != null)
            {
                if (Page == PageDEntree.Accueil)
                    OuvrirLesCouleurs(parUnCode: true, reponse.CouleursPrises);
                else
                    MontrerLesCouleurs(reponse.CouleursPrises);
                return;
            }
            var issue = reponse.Issue;
            if (envoiSansReponse && issue.Echange?.Raison == DejaDansUnePartie)
            {
                var lue = await LireMaPartie();
                if (lue == null)
                    return;
                issue = lue.Issue;
            }
            if (CleDuRefus(issue.Echange?.Raison) is string refus)
                Refuser(refus);
            else
                Echouer(issue);
        }

        Task Entrer() => Geste(PeutJouer, ActionDeLAccueil.Entree, Participer);

        async Task DaterLAvertissement()
        {
            var issue = await partie.DaterLAvertissement();
            dateInscrite |= issue.Echange?.Issue == IssueDEchange.Succes;
            if (issue.EstALaSequence)
                Finir();
        }

        async Task Participer()
        {
            ReponseDeParticipation reponse;
            try
            {
                var envoi = parLeCode ? partie.Rejoindre(Code, CouleurChoisie.Value) : partie.Creer(Duree, CouleurChoisie.Value);
                reponse = await Attendre(envoi, rendue => rendue.Issue);
            }
            catch when (!fini)
            {
                // Le joueur peut être inscrit : la partie lue le fait entrer, sinon Mener affiche l'échec.
                envoiSansReponse = true;
                await LireMaPartie();
                throw;
            }
            if (reponse == null)
                return;
            if (reponse.Partie != null)
            {
                Finir();
                return;
            }
            var raison = reponse.Issue.Echange?.Raison;
            if (parLeCode && raison == CouleurPrise)
            {
                Page = PageDEntree.Couleur;
                Retenir(CouleursPrises.Append(CouleurChoisie.Value).ToArray());
                Passer(ActionDeLAccueil.LectureDesCouleurs);
                await LireLesCouleurs();
            }
            else if (parLeCode && raison != DejaDansUnePartie && CleDuRefus(raison) is string refus)
            {
                Refuser(refus);
            }
            else
            {
                envoiSansReponse |= raison != DejaDansUnePartie;
                if (await LireMaPartie() != null)
                    Echouer();
            }
        }

        // La partie active, lue sans reprise ; null si la suite n'est plus à dérouler, une partie trouvée
        // comprise.
        async Task<ReponseDeMaPartie> LireMaPartie()
        {
            var lue = await Attendre(partie.MaPartie(avecReprises: false), rendue => rendue.Issue);
            if (lue == null)
                return null;
            AvertissementAccepte |= lue.AvertissementLu;
            dateInscrite |= lue.AvertissementLu;
            if (lue.Partie == null)
                return lue;
            Finir();
            return null;
        }

        // La réponse d'un appel ; null si elle est périmée, ou si la séquence de démarrage est à reprendre.
        async Task<T> Attendre<T>(Task<T> appel, Func<T, IssueAuthentifiee> issue) where T : class
        {
            var demandee = version;
            var reponse = await appel;
            if (demandee != version)
                return null;
            if (!issue(reponse).EstALaSequence)
                return reponse;
            Finir();
            return null;
        }

        // Le texte d'un refus du code (spec UX §5.2), ou null.
        static string CleDuRefus(string code) => code switch
        {
            "code_inconnu" => "codeInconnu",
            "partie_terminee" => "codePartieTerminee",
            "partie_complete" => "codePartieComplete",
            DejaDansUnePartie => "codeDejaEnPartie",
            _ => null,
        };

        void Passer(ActionDeLAccueil action)
        {
            ActionEnCours = action;
            Change?.Invoke();
        }

        void OuvrirLesCouleurs(bool parUnCode, IReadOnlyList<int> prises)
        {
            parLeCode = parUnCode;
            Page = PageDEntree.Couleur;
            MontrerLesCouleurs(prises);
        }

        void MontrerLesCouleurs(IReadOnlyList<int> prises)
        {
            Retenir(prises);
            Passer(ActionDeLAccueil.Aucune);
        }

        // Une couleur choisie qui vient d'être prise ne l'est plus : le joueur en choisit une autre.
        void Retenir(IReadOnlyList<int> prises)
        {
            CouleursPrises = prises;
            grilleEnErreur = false;
            if (!(CouleurChoisie is int choisie) || !prises.Contains(choisie))
                return;
            CouleurChoisie = null;
            Dire(Lieu.SousLaGrille, "couleurVientDEtrePrise");
        }

        // Un refus du code ramène à l'Accueil, où la phrase se lit sous le champ.
        void Refuser(string refus)
        {
            RevenirALAccueil();
            Dire(Lieu.SousRejoindre, refus, IconeDeMessage.Erreur);
            Change?.Invoke();
        }

        // Une action sans réponse exploitable, dite là où la spec UX le veut (§5.1 à §5.3). Elle est muette
        // sur une entrée hors ligne, où l'envoi a pu partir : le serveur injoignable.
        void Echouer(IssueAuthentifiee issue = null)
        {
            var horsLigne = issue?.EstHorsLigne ?? false;
            switch (ActionEnCours)
            {
                case ActionDeLAccueil.Creation:
                    Dire(Lieu.SousCreer, horsLigne ? "creerHorsLigne" : ServeurInjoignable, IconeDeMessage.Avertissement);
                    break;
                case ActionDeLAccueil.Verification:
                    Dire(Lieu.SousRejoindre, horsLigne ? "codeHorsLigne" : ServeurInjoignable, IconeDeMessage.Avertissement);
                    break;
                case ActionDeLAccueil.Entree:
                    Dire(Lieu.SurJouer, ServeurInjoignable);
                    break;
                default:
                    grilleEnErreur = true;
                    break;
            }
            Passer(ActionDeLAccueil.Aucune);
        }

        void RevenirALAccueil()
        {
            Page = PageDEntree.Accueil;
            ActionEnCours = ActionDeLAccueil.Aucune;
            CouleurChoisie = null;
            grilleEnErreur = false;
            Effacer();
        }

        void Finir()
        {
            if (fini)
                return;
            fini = true;
            version++;
            RevenirALAccueil();
            Change?.Invoke();
            SequenceAReprendre?.Invoke();
        }
    }
}
