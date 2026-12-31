using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Interface;

namespace Arpendo.Domaine.Partie
{
    /// <summary>L'action en cours sur l'Accueil ou dans sa feuille : une seule à la fois.</summary>
    public enum ActionDeLAccueil
    {
        /// <summary>Aucune : les gestes ont leur effet.</summary>
        Aucune,

        /// <summary>« Créer une partie » : le serveur dit si le joueur a déjà une partie ; rien n'est créé.</summary>
        Creation,

        /// <summary>« Rejoindre » : le code se vérifie.</summary>
        Verification,

        /// <summary>La grille se relit ; <see cref="EntreeEnPartie.Grille"/> le dit aussi.</summary>
        LectureDesCouleurs,

        /// <summary>« Entrer dans la partie » : la partie se crée ou se rejoint.</summary>
        Entree,
    }

    /// <summary>La feuille modale du parcours d'entrée en partie (spec UX §5.3 et §6).</summary>
    public enum FeuilleDEntree
    {
        /// <summary>Fermée : l'Accueil seul.</summary>
        Fermee,

        /// <summary>L'avertissement « Joue prudemment ».</summary>
        Avertissement,

        /// <summary>Le choix de la couleur.</summary>
        Couleur,
    }

    /// <summary>L'état de la grille des couleurs (spec UX §5.3, « États d'une pastille »).</summary>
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
    /// La logique de l'Accueil et de sa feuille (spec UX §5 à §6) : créer une partie ou en rejoindre une par
    /// son code, lire l'avertissement une fois, choisir sa couleur, entrer. La vue lui donne les gestes et
    /// affiche ses sorties à chaque <see cref="Change"/>. Une instance par arrivée sur l'Accueil.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Un geste est sans effet pendant une action, frappe du code comprise ; seule la fermeture de la feuille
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
    /// qui l'a lancé : à la vue de la journaliser.
    /// </para>
    /// </remarks>
    public sealed class EntreeEnPartie
    {
        const string DejaDansUnePartie = "deja_dans_une_partie";
        const string CouleurPrise = "couleur_prise";
        const string ServeurInjoignable = "attenteServeurInjoignable";
        const string CodeHorsLigne = "codeHorsLigne";

        // Où s'affiche le message : il n'y en a qu'un.
        enum Lieu
        {
            Aucun,
            SousLeChamp,
            SousRejoindre,
            SousCreer,
            SousLaGrille,
            SousEntrer,
        }

        readonly IPartieDuJoueur partie;
        readonly IReadOnlyDictionary<string, string> textes;

        bool avertissementLu;

        // La feuille ouverte vient de « Rejoindre », et non de « Créer une partie ».
        bool parLeCode;
        bool grilleEnErreur;

        // Le message, par sa clé dans la table des textes.
        Lieu lieu;
        string cle;

        // Un envoi dont aucune réponse n'a dit que le joueur n'est pas inscrit. Aucune partie active ne le
        // prouve pas : l'envoi peut encore aboutir.
        bool envoiSansReponse;

        // Avance à la fermeture de la feuille et à la fin : une réponse demandée à une autre version est périmée.
        int version;

        bool fini;

        /// <summary>L'Accueil, la durée présélectionnée et le champ du code vide.</summary>
        /// <param name="partie">La partie du joueur.</param>
        /// <param name="textes">La table des textes.</param>
        /// <param name="avertissementLu">Vrai si le compte a déjà lu l'avertissement.</param>
        public EntreeEnPartie(IPartieDuJoueur partie, IReadOnlyDictionary<string, string> textes, bool avertissementLu)
        {
            this.partie = partie;
            this.textes = textes;
            this.avertissementLu = avertissementLu;
        }

        /// <summary>La durée choisie, 24 h au départ.</summary>
        public DureeDePartie Duree { get; private set; } = DureeDePartie.Preselection;

        /// <summary>Le code saisi, normalisé (<see cref="CodeDePartie"/>).</summary>
        public string Code { get; private set; } = "";

        /// <summary>L'action en cours : son bouton passe en indicateur.</summary>
        public ActionDeLAccueil ActionEnCours { get; private set; }

        /// <summary>La feuille.</summary>
        public FeuilleDEntree Feuille { get; private set; }

        /// <summary>Les <c>color_id</c> pris, les derniers connus ; aucun pour une partie à créer.</summary>
        public IReadOnlyList<int> CouleursPrises { get; private set; } = Array.Empty<int>();

        /// <summary>Le <c>color_id</c> choisi, ou <c>null</c>.</summary>
        public int? CouleurChoisie { get; private set; }

        /// <summary>L'état de la grille.</summary>
        public EtatDeLaGrille Grille =>
            ActionEnCours == ActionDeLAccueil.LectureDesCouleurs ? EtatDeLaGrille.Lecture
            : grilleEnErreur ? EtatDeLaGrille.Erreur
            : EtatDeLaGrille.Prete;

        /// <summary>Le message sous le champ du code : un refus, ou l'aide d'un champ vide ; vide sinon.</summary>
        public string MessageDuCode => Code.Length == 0 ? textes["codeAide"] : Message(Lieu.SousLeChamp);

        /// <summary>L'icône devant <see cref="MessageDuCode"/> : ✕ sur un refus du code, ⚠ hors ligne, où rien n'est
        /// refusé, aucune sinon.</summary>
        public IconeDeMessage IconeDuCode =>
            lieu != Lieu.SousLeChamp ? IconeDeMessage.Aucune
            : cle == CodeHorsLigne ? IconeDeMessage.Avertissement
            : IconeDeMessage.Erreur;

        /// <summary>Le message sous « Rejoindre », ou une chaîne vide.</summary>
        public string MessageDeRejoindre => Message(Lieu.SousRejoindre);

        /// <summary>Le message sous « Créer une partie », ou une chaîne vide.</summary>
        public string MessageDeCreer => Message(Lieu.SousCreer);

        /// <summary>Le message de la grille, ou une chaîne vide : l'échec de sa lecture tant qu'elle est en
        /// erreur, ou la couleur choisie qui vient d'être prise.</summary>
        public string MessageDeLaGrille => Grille == EtatDeLaGrille.Erreur ? textes["couleursErreur"] : Message(Lieu.SousLaGrille);

        /// <summary>Le message sous « Entrer dans la partie », ou une chaîne vide.</summary>
        public string MessageDEntrer => Message(Lieu.SousEntrer);

        /// <summary>« Créer une partie » est actif.</summary>
        public bool PeutCreer => AccueilLibre;

        /// <summary>« Rejoindre » est actif : le code est complet.</summary>
        public bool PeutRejoindre => AccueilLibre && Code.Length == CodeDePartie.Longueur;

        /// <summary>« Entrer dans la partie » est actif : une couleur est choisie.</summary>
        public bool PeutEntrer => CouleurLibre && CouleurChoisie != null;

        /// <summary>« Réessayer » est offert, à la place de la grille.</summary>
        public bool PeutReessayer => CouleurLibre && grilleEnErreur;

        /// <summary>La feuille peut se fermer : jamais l'avertissement, qui n'a que « J'ai compris » (spec UX
        /// §6), ni pendant l'entrée.</summary>
        public bool PeutFermer => Feuille == FeuilleDEntree.Couleur && ActionEnCours != ActionDeLAccueil.Entree;

        /// <summary>Signalé après chaque changement d'une sortie.</summary>
        public event Action Change;

        /// <summary>
        /// Signalé une seule fois, quand la séquence de démarrage est à reprendre depuis sa première étape :
        /// le joueur a une partie active, ou elle seule sait traiter ce qui est arrivé — session perdue,
        /// compte banni, mise à jour requise. Plus aucun geste ni réponse n'a d'effet ensuite.
        /// </summary>
        public event Action SequenceAReprendre;

        bool AccueilLibre => !fini && Feuille == FeuilleDEntree.Fermee && ActionEnCours == ActionDeLAccueil.Aucune;

        // La fin ferme la feuille.
        bool CouleurLibre => Feuille == FeuilleDEntree.Couleur && ActionEnCours == ActionDeLAccueil.Aucune;

        /// <summary>Une pastille est tappable : la grille est prête, et sa couleur n'est pas prise.</summary>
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

        /// <summary>« Créer une partie » : ouvre la feuille si le joueur n'a pas de partie active.</summary>
        /// <returns>La lecture lancée, une tâche terminée si <see cref="PeutCreer"/> est faux.</returns>
        public Task Creer() => Geste(PeutCreer, ActionDeLAccueil.Creation, PreparerLaCreation);

        /// <summary>« Rejoindre » : vérifie le code, et ouvre la feuille s'il se rejoint.</summary>
        /// <returns>La vérification lancée, une tâche terminée si <see cref="PeutRejoindre"/> est faux.</returns>
        public Task Rejoindre() => Geste(PeutRejoindre, ActionDeLAccueil.Verification, LireLesCouleurs);

        /// <summary>« J'ai compris » : passe à la couleur, sans attendre l'envoi de la lecture, dont l'échec ne
        /// se voit pas. Sans effet hors de l'avertissement.</summary>
        /// <returns>L'envoi de la lecture.</returns>
        public async Task Comprendre()
        {
            if (Feuille != FeuilleDEntree.Avertissement)
                return;
            avertissementLu = true;
            Feuille = FeuilleDEntree.Couleur;
            Change?.Invoke();
            if ((await partie.DaterLAvertissement()).EstALaSequence)
                Finir();
        }

        /// <summary>Le toucher d'une pastille. Sans effet si <see cref="PeutChoisir"/> est faux.</summary>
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
        /// Le retour de l'application au premier plan : relit les couleurs d'une partie à rejoindre, la feuille
        /// au choix de la couleur. Sans effet sinon. Ce n'est pas un geste du joueur : le message reste.
        /// </summary>
        /// <returns>La lecture lancée, une tâche terminée sinon.</returns>
        public Task RevenirAuPremierPlan() =>
            CouleurLibre && parLeCode ? Mener(ActionDeLAccueil.LectureDesCouleurs, LireLesCouleurs) : Task.CompletedTask;

        /// <summary>« Entrer dans la partie » : la crée, ou la rejoint, en un seul envoi.</summary>
        /// <returns>L'entrée lancée, une tâche terminée si <see cref="PeutEntrer"/> est faux.</returns>
        public Task Entrer() => Geste(PeutEntrer, ActionDeLAccueil.Entree, Participer);

        /// <summary>Glissement, voile ou retour Android : ferme la feuille et oublie la couleur, sans rien
        /// envoyer. Sans effet si <see cref="PeutFermer"/> est faux.</summary>
        public void Fermer()
        {
            if (!PeutFermer)
                return;
            version++;
            FermerLaFeuille();
            Change?.Invoke();
        }

        string Message(Lieu demande) => lieu == demande ? textes[cle] : "";

        void Effacer() => (lieu, cle) = (Lieu.Aucun, null);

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
                OuvrirLaFeuille(parUnCode: false, Array.Empty<int>());
            else
                Echouer(lue.Issue);
        }

        // Les couleurs prises de la partie du code : elles ouvrent la feuille, ou remplacent celles de la grille.
        async Task LireLesCouleurs()
        {
            var reponse = await Attendre(partie.VerifierLeCode(Code), rendue => rendue.Issue);
            if (reponse == null)
                return;
            if (reponse.CouleursPrises != null)
            {
                if (Feuille == FeuilleDEntree.Fermee)
                    OuvrirLaFeuille(parUnCode: true, reponse.CouleursPrises);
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
            avertissementLu |= lue.AvertissementLu;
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

        void OuvrirLaFeuille(bool parUnCode, IReadOnlyList<int> prises)
        {
            parLeCode = parUnCode;
            Feuille = avertissementLu ? FeuilleDEntree.Couleur : FeuilleDEntree.Avertissement;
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
            (lieu, cle) = (Lieu.SousLaGrille, "couleurVientDEtrePrise");
        }

        // Un refus du code : la feuille se ferme, et la phrase se lit sous le champ.
        void Refuser(string refus)
        {
            FermerLaFeuille();
            (lieu, cle) = (Lieu.SousLeChamp, refus);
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
                    (lieu, cle) = (Lieu.SousCreer, horsLigne ? "creerHorsLigne" : ServeurInjoignable);
                    break;
                case ActionDeLAccueil.Verification:
                    (lieu, cle) = horsLigne ? (Lieu.SousLeChamp, CodeHorsLigne) : (Lieu.SousRejoindre, ServeurInjoignable);
                    break;
                case ActionDeLAccueil.Entree:
                    (lieu, cle) = (Lieu.SousEntrer, ServeurInjoignable);
                    break;
                default:
                    grilleEnErreur = true;
                    break;
            }
            Passer(ActionDeLAccueil.Aucune);
        }

        void FermerLaFeuille()
        {
            Feuille = FeuilleDEntree.Fermee;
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
            FermerLaFeuille();
            Change?.Invoke();
            SequenceAReprendre?.Invoke();
        }
    }
}
