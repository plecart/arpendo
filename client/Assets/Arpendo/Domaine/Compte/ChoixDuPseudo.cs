using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Compte
{
    /// <summary>L'état du champ du pseudo (spec UX §4.1, « États du champ »).</summary>
    public enum EtatDuChoix
    {
        /// <summary>Vide, ou la saisie en cours : le message d'aide.</summary>
        Aide,

        /// <summary>Une vérification est partie : l'indicateur, « Vérification… ».</summary>
        Verification,

        /// <summary>Le format invalide, ou un refus du serveur : le message dit lequel.</summary>
        Refus,

        /// <summary>Le pseudo se choisirait : « Continuer » est actif.</summary>
        Disponible,

        /// <summary>Aucune réponse exploitable : « Le serveur ne répond pas. » et « Réessayer ».</summary>
        ServeurInjoignable,

        /// <summary>
        /// Le téléphone n'a pas de réseau : « Ton pseudo sera vérifié au retour du réseau. », ou l'aide si le
        /// texte est vide ou mal formé ; le bandeau de priorité 6 est à la vue.
        /// </summary>
        HorsLigne,
    }

    /// <summary>L'icône devant le message du champ ; l'indicateur de la vérification n'en est pas une.</summary>
    public enum IconeDuChoix
    {
        /// <summary>Pas d'icône.</summary>
        Aucune,

        /// <summary>✓, en <c>accent</c>.</summary>
        Valide,

        /// <summary>✕, en <c>danger</c>.</summary>
        Erreur,

        /// <summary>⚠, en <c>warning</c>.</summary>
        Avertissement,
    }

    /// <summary>La boîte « Ce pseudo sera définitif » (spec UX §4.1, « Confirmation »).</summary>
    public enum BoiteDeConfirmation
    {
        /// <summary>Fermée.</summary>
        Fermee,

        /// <summary>Ouverte, ses deux actions offertes.</summary>
        Ouverte,

        /// <summary>L'enregistrement est parti : ses deux actions attendent la réponse.</summary>
        Envoi,
    }

    /// <summary>
    /// La logique de l'écran du choix du pseudo (spec UX §4.1) : quand vérifier la disponibilité, ce que
    /// dit le champ, et l'enregistrement, une seule fois. La vue lui donne la saisie et les gestes, et
    /// affiche ses sorties à chaque <see cref="Change"/>. L'heure et l'état du réseau lui arrivent par
    /// <see cref="Tic"/>, à chaque image ; il ne tient ni minuterie ni horloge. Une instance par arrivée
    /// sur l'écran.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Une réponse n'a d'effet que si rien n'a changé depuis sa demande : une frappe ou une coupure du
    /// réseau la périme, le même texte retapé compris.
    /// </para>
    /// <para>
    /// Un envoi sans réponse exploitable a pu être enregistré, ou peut l'être encore : la disponibilité
    /// dirait alors le pseudo déjà pris, par le joueur lui-même. Le compte est donc relu
    /// (décision 5 de l'issue #189) avant la vérification suivante, d'où qu'elle vienne, puis à chaque
    /// pseudo dit déjà pris, avant de l'afficher. Un pseudo lu reprend la séquence, même périmé : il est
    /// définitif.
    /// </para>
    /// <para>
    /// Une exception d'un appel laisse l'écran comme un serveur injoignable, et remonte par la tâche de
    /// l'entrée qui l'a lancé : à la vue de la journaliser.
    /// </para>
    /// </remarks>
    public sealed class ChoixDuPseudo
    {
        static readonly TimeSpan Inactivite = TimeSpan.FromMilliseconds(Pseudo.InactiviteDeFrappeMs);

        readonly ICompteDuJoueur compte;
        readonly IReadOnlyDictionary<string, string> textes;

        // L'heure de la dernière frappe, et si son verdict est encore à rendre.
        TimeSpan derniereFrappe;
        bool verdictDu;

        // Avance à chaque frappe, à chaque image hors ligne et à la fin : une réponse demandée à une autre
        // version est périmée. Deux demandes ne sont jamais en vol pour la même.
        int version;

        bool horsLigne;
        bool relectureDue;

        // Les envois dont aucune réponse n'a dit que rien n'a été enregistré. Un compte lu sans pseudo ne
        // le prouve pas : l'envoi peut encore aboutir.
        int envoisSansReponse;

        bool fini;

        /// <summary>Un champ vide, avec son message d'aide.</summary>
        /// <param name="compte">Le compte du joueur.</param>
        /// <param name="textes">La table des textes.</param>
        public ChoixDuPseudo(ICompteDuJoueur compte, IReadOnlyDictionary<string, string> textes)
        {
            this.compte = compte;
            this.textes = textes;
            Message = textes["pseudoAide"];
        }

        /// <summary>Le pseudo saisi.</summary>
        public string Texte { get; private set; } = "";

        /// <summary>L'état du champ.</summary>
        public EtatDuChoix Etat { get; private set; }

        /// <summary>Le message sous le champ, composé.</summary>
        public string Message { get; private set; }

        /// <summary>La boîte de confirmation.</summary>
        public BoiteDeConfirmation Boite { get; private set; }

        /// <summary>L'icône du message ; hors ligne, l'aide d'un champ vide n'en a pas.</summary>
        public IconeDuChoix Icone => Etat switch
        {
            EtatDuChoix.Disponible => IconeDuChoix.Valide,
            EtatDuChoix.Refus => IconeDuChoix.Erreur,
            EtatDuChoix.ServeurInjoignable => IconeDuChoix.Avertissement,
            EtatDuChoix.HorsLigne when Texte.Length > 0 => IconeDuChoix.Avertissement,
            _ => IconeDuChoix.Aucune,
        };

        /// <summary>« Continuer » est actif : le pseudo est valide et disponible.</summary>
        public bool PeutContinuer => Etat == EtatDuChoix.Disponible;

        /// <summary>« Réessayer » est offert.</summary>
        public bool PeutReessayer => Etat == EtatDuChoix.ServeurInjoignable;

        /// <summary>Signalé après chaque changement d'une sortie, <see cref="Texte"/> compris.</summary>
        public event Action Change;

        /// <summary>
        /// Signalé une seule fois, quand la séquence de démarrage est à reprendre depuis sa première
        /// étape : le compte a son pseudo, ou elle seule sait traiter ce qui est arrivé — session perdue,
        /// compte banni, mise à jour requise. Plus aucune entrée ni réponse n'a d'effet ensuite.
        /// </summary>
        public event Action SequenceAReprendre;

        // Ni la boîte ni la fin n'arrêtent le champ.
        bool ChampActif => !fini && Boite == BoiteDeConfirmation.Fermee;

        /// <summary>
        /// Une frappe : elle périme tout résultat, ferme la boîte ouverte et remet l'aide ; hors
        /// ligne, l'état reste, et le message suit le texte. Sans effet si le texte est le même ; ignorée
        /// pendant l'envoi, où <see cref="Texte"/> reste le pseudo envoyé.
        /// </summary>
        /// <param name="texte">Le texte du champ.</param>
        /// <param name="maintenant">L'heure, de la même horloge que <see cref="Tic"/>.</param>
        public void Saisir(string texte, TimeSpan maintenant)
        {
            if (fini || Boite == BoiteDeConfirmation.Envoi || texte == Texte)
                return;
            Texte = texte;
            derniereFrappe = maintenant;
            verdictDu = true;
            version++;
            Boite = BoiteDeConfirmation.Fermee;
            (Etat, Message) = horsLigne ? (EtatDuChoix.HorsLigne, MessageHorsLigne()) : (EtatDuChoix.Aide, textes["pseudoAide"]);
            Change?.Invoke();
        }

        /// <summary>
        /// La touche d'action du clavier, ou la perte du focus : le verdict d'un format invalide, sans
        /// attendre l'inactivité. Sans effet sinon : ni requête avancée, ni résultat écrasé.
        /// </summary>
        public void Valider()
        {
            if (ChampActif && !horsLigne && RefusDuFormat() is string refus)
                Montrer(EtatDuChoix.Refus, refus);
        }

        /// <summary>
        /// Une image : l'état du réseau, puis le verdict que l'inactivité de frappe a rendu dû. Sans effet
        /// tant que la boîte n'est pas fermée.
        /// </summary>
        /// <param name="maintenant">L'heure.</param>
        /// <param name="reseauPresent">Vrai si le téléphone a une interface réseau active. Au retour du
        /// réseau, la vérification repart sans frappe.</param>
        /// <returns>La vérification lancée, une tâche terminée sinon.</returns>
        public Task Tic(TimeSpan maintenant, bool reseauPresent)
        {
            if (!ChampActif)
                return Task.CompletedTask;
            if (!reseauPresent)
            {
                horsLigne = true;
                version++;
                Montrer(EtatDuChoix.HorsLigne, MessageHorsLigne());
                return Task.CompletedTask;
            }
            var inactif = maintenant - derniereFrappe >= Inactivite;
            if (horsLigne)
            {
                horsLigne = false;
                verdictDu = true;
                if (!inactif)
                    Montrer(EtatDuChoix.Aide, textes["pseudoAide"]);
            }
            return verdictDu && inactif ? RendreLeVerdict() : Task.CompletedTask;
        }

        /// <summary>« Réessayer » : la vérification, de nouveau. Sans effet si <see cref="PeutReessayer"/>
        /// est faux.</summary>
        /// <returns>La vérification lancée, une tâche terminée sinon.</returns>
        public Task Reessayer() => ChampActif && PeutReessayer ? RendreLeVerdict() : Task.CompletedTask;

        /// <summary>« Continuer » : ouvre la boîte de confirmation. Sans effet si
        /// <see cref="PeutContinuer"/> est faux.</summary>
        public void Continuer()
        {
            if (ChampActif && PeutContinuer)
                Mettre(BoiteDeConfirmation.Ouverte);
        }

        /// <summary>« Modifier », ou le retour Android : ferme la boîte ouverte, le texte et le verdict
        /// gardés. Sans effet pendant l'envoi.</summary>
        public void Modifier()
        {
            if (Boite == BoiteDeConfirmation.Ouverte)
                Mettre(BoiteDeConfirmation.Fermee);
        }

        /// <summary>« Garder ce pseudo » : l'enregistre, en un seul envoi, jamais repris. Sans effet si la
        /// boîte n'est pas ouverte, ou l'envoi déjà parti.</summary>
        /// <returns>L'enregistrement lancé, une tâche terminée sinon.</returns>
        public Task Garder() => Boite == BoiteDeConfirmation.Ouverte ? Enregistrer() : Task.CompletedTask;

        // L'aide d'un champ vide, le refus d'un format invalide, ou la vérification d'un format valide.
        Task RendreLeVerdict()
        {
            verdictDu = false;
            if (Texte.Length == 0)
            {
                Montrer(EtatDuChoix.Aide, textes["pseudoAide"]);
                return Task.CompletedTask;
            }
            if (RefusDuFormat() is string refus)
            {
                Montrer(EtatDuChoix.Refus, refus);
                return Task.CompletedTask;
            }
            Montrer(EtatDuChoix.Verification, textes["pseudoVerification"]);
            return Verifier();
        }

        async Task Verifier()
        {
            var (pseudo, demandee) = (Texte, version);
            try
            {
                if (relectureDue && !await RelireLeCompte())
                    return;
                var reponse = await compte.Disponibilite(pseudo);
                if (demandee != version)
                    return;
                if (envoisSansReponse > 0 && reponse.Motif == "pseudo_indisponible" && !await RelireLeCompte())
                    return;
                if (reponse.Disponible && reponse.Motif == null)
                    Montrer(EtatDuChoix.Disponible, string.Format(textes["pseudoDisponible"], pseudo));
                else
                    Conclure(reponse.Issue, reponse.Disponible ? null : RefusDuServeur(pseudo, reponse.Motif));
            }
            catch
            {
                if (demandee == version)
                    MontrerLeServeurInjoignable();
                throw;
            }
        }

        // Vrai si le compte n'a pas de pseudo, et que rien n'a changé depuis : la vérification continue.
        async Task<bool> RelireLeCompte()
        {
            var demandee = version;
            var lu = await compte.MonCompte();
            if (lu.Pseudo != null)
                Finir();
            if (demandee != version)
                return false;
            if (lu.Id == null)
            {
                Conclure(lu.Issue, refus: null);
                return false;
            }
            relectureDue = false;
            return true;
        }

        async Task Enregistrer()
        {
            var demandee = version;
            relectureDue = true;
            envoisSansReponse++;
            Mettre(BoiteDeConfirmation.Envoi);
            try
            {
                var issue = await compte.ChoisirLePseudo(Texte);
                if (demandee != version)
                    return;
                var raison = issue.Echange?.Raison;
                if (issue.Echange?.Issue == IssueDEchange.Succes || raison == "pseudo_deja_choisi")
                {
                    Finir();
                    return;
                }
                var refus = RefusDuServeur(Texte, raison);
                if (refus != null)
                {
                    relectureDue = false;
                    envoisSansReponse--;
                }
                Conclure(issue, refus);
            }
            catch
            {
                if (demandee == version)
                    MontrerLeServeurInjoignable();
                throw;
            }
        }

        // Une réponse sans pseudo choisi ni disponible : la séquence à reprendre, le message d'un refus, ou,
        // sans refus, le serveur injoignable.
        void Conclure(IssueAuthentifiee issue, string refus)
        {
            if (EstALaSequence(issue))
                Finir();
            else if (refus != null)
                Montrer(EtatDuChoix.Refus, refus);
            else
                MontrerLeServeurInjoignable();
        }

        void MontrerLeServeurInjoignable() => Montrer(EtatDuChoix.ServeurInjoignable, textes["attenteServeurInjoignable"]);

        // Ce que la séquence de démarrage sait seule traiter.
        static bool EstALaSequence(IssueAuthentifiee issue) =>
            issue.SansJeton is AucuneSession || issue.SansJeton is SessionPerdue || issue.SansJeton is MiseAJourRequise
            || issue.Echange?.Issue is IssueDEchange.CompteBanni or IssueDEchange.MiseAJourRequise;

        // Le message d'un code de refus, ou null. L'aide dit la règle à un format que le serveur refuse seul.
        string RefusDuServeur(string pseudo, string code) => code switch
        {
            "pseudo_indisponible" => string.Format(textes["pseudoPris"], pseudo),
            "pseudo_refuse" => textes["pseudoRefuse"],
            "pseudo_format" => textes["pseudoAide"],
            _ => null,
        };

        // Le message d'un format invalide, ou null : un champ vide n'en a pas. La spec UX §4.1 n'a pas de
        // texte « trop long », que le champ n'accepte pas : l'aide dit la règle.
        string RefusDuFormat()
        {
            if (Texte.Length == 0)
                return null;
            var verdict = Pseudo.Valider(Texte);
            return verdict.Nature switch
            {
                NatureDuVerdict.HorsDuJeu when verdict.ElementFautifVisible => string.Format(textes["pseudoHorsDuJeu"], verdict.ElementFautif),
                NatureDuVerdict.HorsDuJeu => textes["pseudoEspace"],
                NatureDuVerdict.TropCourt => textes["pseudoTropCourt"],
                NatureDuVerdict.TropLong => textes["pseudoAide"],
                _ => null,
            };
        }

        // Hors ligne, un format valide attend sa vérification ; l'aide dit la règle au reste.
        string MessageHorsLigne() => textes[Texte.Length > 0 && RefusDuFormat() == null ? "pseudoHorsLigne" : "pseudoAide"];

        // Le champ, la boîte fermée. Un état garde son message : une frappe remet l'aide entre deux refus.
        void Montrer(EtatDuChoix etat, string message)
        {
            if (etat == Etat)
                return;
            (Etat, Message, Boite) = (etat, message, BoiteDeConfirmation.Fermee);
            Change?.Invoke();
        }

        void Mettre(BoiteDeConfirmation boite)
        {
            Boite = boite;
            Change?.Invoke();
        }

        void Finir()
        {
            if (fini)
                return;
            fini = true;
            version++;
            if (Boite != BoiteDeConfirmation.Fermee)
                Mettre(BoiteDeConfirmation.Fermee);
            SequenceAReprendre?.Invoke();
        }
    }
}
