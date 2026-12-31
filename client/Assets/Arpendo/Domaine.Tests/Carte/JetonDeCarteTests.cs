using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Tests.Compte;
using Arpendo.Domaine.Tests.Reseau;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Carte
{
    /// <summary>
    /// Le jeton Mapbox temporaire sur une fausse horloge et un faux serveur : quand une demande part,
    /// ce que lit la source de tuiles, et l'espacement des essais sous le débit de
    /// <c>GET /v1/map-token</c>, 10 par heure et par compte. Les heures se comptent en secondes depuis
    /// le premier tic.
    /// Ce fichier tourne par <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de
    /// NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class JetonDeCarteTests
    {
        const double Heure = 3600;

        // 4 minutes avant l'expiration, le renouvellement est dû.
        const double Marge = 240;

        static readonly DateTimeOffset Depart = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);

        // Les attentes après des échecs de suite : 30 s, puis 1, 2, 4, 8 et 15 min, plafond.
        static readonly double[] Attentes = { 30, 60, 120, 240, 480, 900, 900, 900 };

        // L'horloge et le serveur : il rend ses réponses dans l'ordre, la dernière indéfiniment, et
        // l'heure de chaque demande est notée.
        sealed class Banc
        {
            readonly Queue<Func<double, Task<ReponseDeJeton>>> reponses;
            double maintenant;

            public Banc(params Func<double, Task<ReponseDeJeton>>[] reponses)
            {
                this.reponses = new Queue<Func<double, Task<ReponseDeJeton>>>(reponses);
                Jeton = new JetonDeCarte(Demander);
            }

            public JetonDeCarte Jeton { get; }

            public List<double> Demandes { get; } = new List<double>();

            public Task Tic(double secondes)
            {
                maintenant = secondes;
                return Jeton.Tic(Depart.AddSeconds(secondes));
            }

            public string Courant(double secondes) => Jeton.Courant(Depart.AddSeconds(secondes));

            Task<ReponseDeJeton> Demander()
            {
                Demandes.Add(maintenant);
                return (reponses.Count > 1 ? reponses.Dequeue() : reponses.Peek())(maintenant);
            }
        }

        static readonly InvalidOperationException Panne = new InvalidOperationException("panne");

        static ReponseDeJeton Recu(string jeton, double expiration) =>
            new ReponseDeJeton(jeton, Depart.AddSeconds(expiration));

        static Func<double, Task<ReponseDeJeton>> Jeton(string jeton, double expiration) =>
            _ => Task.FromResult(Recu(jeton, expiration));

        // Un essai manqué, lu d'un mot : une exception, levée ou portée par la tâche ; un jeton reçu
        // déjà à renouveler, ou déjà expiré ; une réponse du relais sans jeton d'accès ; un échange
        // classé (Echanges.De).
        static Func<double, Task<ReponseDeJeton>> Manque(string mot)
        {
            switch (mot)
            {
                case "exception": return _ => throw Panne;
                case "tache-en-exception": return _ => Task.FromException<ReponseDeJeton>(Panne);
                case "tache-annulee": return _ => Task.FromCanceled<ReponseDeJeton>(new CancellationToken(canceled: true));
                case "a-renouveler": return maintenant => Task.FromResult(Recu("a-renouveler", maintenant + Marge));
                case "expire": return maintenant => Task.FromResult(Recu("expire", maintenant - 1));
                default: return _ => Task.FromResult(new ReponseDeJeton(Echec(mot)));
            }
        }

        static IssueAuthentifiee Echec(string mot)
        {
            var relais = mot switch
            {
                "aucune-session" => new FauxRelais(new AucuneSession()),
                "session-perdue" => new FauxRelais(new SessionPerdue("session_remplacee")),
                "compte-banni" => new FauxRelais(new SessionPerdue("compte_banni")),
                "mise-a-jour" => new FauxRelais(new MiseAJourRequise()),
                _ => new FauxRelais(new Jeton("acces", 1)),
            };
            return EchangeAuthentifie.Echanger(relais, _ => Task.FromResult(Echanges.De(mot))).Result;
        }

        // ─── La première demande, le renouvellement ───

        [Test]
        public void La_premiere_demande_part_au_premier_tic()
        {
            var banc = new Banc(Jeton("a", Heure));

            Assert.That(banc.Demandes, Is.Empty);
            Assert.That(banc.Courant(0), Is.Null);

            Assert.That(banc.Tic(0).IsCompleted, Is.True);

            Assert.That(banc.Demandes, Is.EqualTo(new double[] { 0 }));
            Assert.That(banc.Courant(0), Is.EqualTo("a"));
        }

        [Test]
        public void Le_renouvellement_part_4_minutes_avant_l_expiration()
        {
            var banc = new Banc(Jeton("a", Heure), Jeton("b", 2 * Heure));
            banc.Tic(0);

            banc.Tic(Heure - Marge - 0.001);
            Assert.That(banc.Demandes, Is.EqualTo(new double[] { 0 }));

            banc.Tic(Heure - Marge);
            Assert.That(banc.Demandes, Is.EqualTo(new double[] { 0, Heure - Marge }));
            Assert.That(banc.Courant(Heure - Marge), Is.EqualTo("b"));
        }

        [Test]
        public void Un_jeton_expire_n_est_plus_rendu()
        {
            var banc = new Banc(Jeton("a", Heure));
            banc.Tic(0);

            Assert.That(banc.Courant(Heure - 0.001), Is.EqualTo("a"));
            Assert.That(banc.Courant(Heure), Is.Null);
        }

        [Test]
        public void Au_retour_au_premier_plan_un_jeton_expire_est_redemande_au_premier_tic()
        {
            var banc = new Banc(Jeton("a", Heure), Jeton("b", 3 * Heure));
            banc.Tic(0);

            Assert.That(banc.Courant(2 * Heure), Is.Null);
            banc.Tic(2 * Heure);

            Assert.That(banc.Demandes, Is.EqualTo(new double[] { 0, 2 * Heure }));
            Assert.That(banc.Courant(2 * Heure), Is.EqualTo("b"));
        }

        // La pause peut tomber pendant une demande : son jeton, bon quand elle est partie, n'est pas un
        // essai manqué, et rien ne retient la suivante.
        [Test]
        public void Une_demande_suspendue_par_l_arriere_plan_n_espace_pas_la_suivante()
        {
            var enVol = new TaskCompletionSource<ReponseDeJeton>();
            var banc = new Banc(_ => enVol.Task, Jeton("b", 3 * Heure));
            banc.Tic(0);

            enVol.SetResult(Recu("a", Heure));
            banc.Tic(2 * Heure);

            Assert.That(banc.Demandes, Is.EqualTo(new double[] { 0, 2 * Heure }));
        }

        // ─── Une demande en vol ───

        [TestCase(true)]
        [TestCase(false)]
        public void Une_seule_demande_est_en_vol_et_l_attente_part_du_tic_qui_suit_sa_fin(bool exception)
        {
            var enVol = new TaskCompletionSource<ReponseDeJeton>();
            var banc = new Banc(_ => enVol.Task);
            var demande = banc.Tic(0);

            Assert.That(banc.Tic(Heure).IsCompleted, Is.True);
            Assert.That(demande.IsCompleted, Is.False);
            Assert.That(banc.Demandes, Is.EqualTo(new double[] { 0 }));

            if (exception)
                enVol.SetException(Panne);
            else
                enVol.SetResult(new ReponseDeJeton(Echec("503")));
            Assert.That(demande.IsCompleted, Is.True);

            banc.Tic(Heure + 1);
            banc.Tic(Heure + 30.999);
            Assert.That(banc.Demandes, Is.EqualTo(new double[] { 0 }));
            banc.Tic(Heure + 31);
            Assert.That(banc.Demandes, Is.EqualTo(new[] { 0, Heure + 31 }));
        }

        // ─── Les échecs ───

        [Test]
        public void Le_dernier_echec_remonte_jusqu_au_succes_suivant()
        {
            var echec = Echec("503");
            var banc = new Banc(_ => Task.FromResult(new ReponseDeJeton(echec)), Jeton("a", Heure));
            Assert.That(banc.Jeton.DernierEchec, Is.Null);

            banc.Tic(0);
            Assert.That(banc.Jeton.DernierEchec, Is.SameAs(echec));
            Assert.That(banc.Courant(0), Is.Null);

            banc.Tic(1);
            banc.Tic(31);
            Assert.That(banc.Jeton.DernierEchec, Is.Null);
            Assert.That(banc.Courant(31), Is.EqualTo("a"));
        }

        [TestCase("exception")]
        [TestCase("tache-en-exception")]
        public void Une_exception_de_la_demande_remonte_par_le_tic(string mot)
        {
            var tic = new Banc(Manque(mot)).Tic(0);

            Assert.That(tic.IsFaulted, Is.True);
            Assert.That(tic.Exception.InnerException, Is.SameAs(Panne));
        }

        // Une demande en vol n'a encore rien dit : l'exception de la précédente vaut toujours.
        [TestCase("exception")]
        [TestCase("tache-en-exception")]
        [TestCase("tache-annulee")]
        public void Une_demande_en_exception_se_retient_jusqu_a_la_reponse_suivante(string mot)
        {
            var enVol = new TaskCompletionSource<ReponseDeJeton>();
            var banc = new Banc(Manque(mot), _ => enVol.Task, Manque(mot), Jeton("a", Heure));
            Assert.That(banc.Jeton.DemandeEnException, Is.False);

            banc.Tic(0);
            Assert.That(banc.Jeton.DemandeEnException, Is.True);
            Assert.That(banc.Jeton.DernierEchec, Is.Null);

            banc.Tic(1);
            banc.Tic(31);
            Assert.That(banc.Demandes.Count, Is.EqualTo(2));
            Assert.That(banc.Jeton.DemandeEnException, Is.True);

            enVol.SetResult(new ReponseDeJeton(Echec("503")));
            Assert.That(banc.Jeton.DemandeEnException, Is.False);

            banc.Tic(32);
            banc.Tic(92);
            Assert.That(banc.Jeton.DemandeEnException, Is.True);

            banc.Tic(93);
            banc.Tic(213);
            Assert.That(banc.Courant(213), Is.EqualTo("a"));
            Assert.That(banc.Jeton.DemandeEnException, Is.False);
        }

        [TestCase("503")]
        [TestCase("exception")]
        [TestCase("session-perdue")]
        public void Un_echec_ne_retire_pas_un_jeton_encore_valide(string mot)
        {
            var banc = new Banc(Jeton("a", Heure), Manque(mot));
            banc.Tic(0);
            banc.Tic(Heure - Marge);

            Assert.That(banc.Demandes.Count, Is.EqualTo(2));
            Assert.That(banc.Courant(Heure - 1), Is.EqualTo("a"));
            Assert.That(banc.Courant(Heure), Is.Null);
        }

        [Test]
        public void Un_jeton_recu_deja_a_renouveler_s_emploie_jusqu_a_son_expiration()
        {
            var banc = new Banc(Manque("a-renouveler"));

            banc.Tic(0);

            Assert.That(banc.Courant(Marge - 1), Is.EqualTo("a-renouveler"));
            Assert.That(banc.Courant(Marge), Is.Null);
            Assert.That(banc.Jeton.DernierEchec, Is.Null);
        }

        // ─── L'espacement ───

        // Tout essai manqué suit la même règle, sans cas à part.
        [TestCase("503")]
        [TestCase("sans-reseau")]
        [TestCase("429")]
        [TestCase("426")]
        [TestCase("aucune-session")]
        [TestCase("session-perdue")]
        [TestCase("compte-banni")]
        [TestCase("mise-a-jour")]
        [TestCase("exception")]
        [TestCase("tache-en-exception")]
        [TestCase("tache-annulee")]
        [TestCase("a-renouveler")]
        [TestCase("expire")]
        public void Les_essais_manques_s_espacent_de_30_s_a_15_min(string mot)
        {
            var banc = new Banc(Manque(mot));
            var attendues = new List<double> { 0 };
            banc.Tic(0);

            foreach (var attente in Attentes)
            {
                var fin = attendues.Last();
                banc.Tic(fin);
                banc.Tic(fin + attente - 0.001);
                Assert.That(banc.Demandes, Is.EqualTo(attendues));

                attendues.Add(fin + attente);
                banc.Tic(fin + attente);
                Assert.That(banc.Demandes, Is.EqualTo(attendues));
            }
        }

        [TestCase("429:29", 30)]
        [TestCase("429:31", 31)]
        [TestCase("429:3600", 3600)]
        public void Un_429_qui_annonce_un_delai_plus_long_l_emporte(string mot, double attente)
        {
            var banc = new Banc(Manque(mot), Manque("503"));
            banc.Tic(0);

            banc.Tic(0);
            banc.Tic(attente - 0.001);
            Assert.That(banc.Demandes, Is.EqualTo(new double[] { 0 }));
            banc.Tic(attente);
            Assert.That(banc.Demandes, Is.EqualTo(new[] { 0, attente }));

            // Son délai ne vaut que pour lui : l'échec suivant attend le deuxième espacement.
            banc.Tic(attente);
            banc.Tic(attente + 60);
            Assert.That(banc.Demandes, Is.EqualTo(new[] { 0, attente, attente + 60 }));
        }

        [Test]
        public void Un_succes_remet_l_espacement_a_zero()
        {
            var banc = new Banc(Manque("503"), Manque("503"), Jeton("a", Heure), Manque("503"));
            banc.Tic(0);
            banc.Tic(0);
            banc.Tic(30);
            banc.Tic(30);
            banc.Tic(90);

            banc.Tic(Heure - Marge);
            banc.Tic(Heure - Marge);
            banc.Tic(Heure - Marge + 30);

            Assert.That(banc.Demandes, Is.EqualTo(new[] { 0, 30, 90, Heure - Marge, Heure - Marge + 30 }));
        }

        // L'heure du téléphone corrigée en arrière pendant une attente ne la rallonge pas du recul.
        [Test]
        public void Une_horloge_reculee_fait_repartir_l_attente_au_lieu_de_la_geler()
        {
            var banc = new Banc(Manque("503"));
            banc.Tic(0);
            banc.Tic(0);

            banc.Tic(-24 * Heure);
            banc.Tic(-24 * Heure + 29.999);
            Assert.That(banc.Demandes, Is.EqualTo(new double[] { 0 }));
            banc.Tic(-24 * Heure + 30);
            Assert.That(banc.Demandes.Count, Is.EqualTo(2));
        }

        // ─── La session retrouvée ───

        [TestCase("503")]
        [TestCase("session-perdue")]
        [TestCase("exception")]
        public void La_session_retrouvee_la_demande_part_au_tic_suivant_et_les_attentes_repartent_de_30_s(string mot)
        {
            var banc = new Banc(Manque(mot));
            foreach (var essai in new double[] { 0, 30, 90, 210, 450, 930 })
            {
                banc.Tic(essai);
                banc.Tic(essai);
            }
            banc.Tic(1000);
            Assert.That(banc.Demandes.Count, Is.EqualTo(6), "la sixième attente est de 15 min");

            banc.Jeton.SessionRetrouvee();
            banc.Tic(1001);
            banc.Tic(1001);
            banc.Tic(1030.999);
            Assert.That(banc.Demandes.Skip(6), Is.EqualTo(new double[] { 1001 }));
            banc.Tic(1031);
            Assert.That(banc.Demandes.Skip(6), Is.EqualTo(new double[] { 1001, 1031 }));
        }

        [Test]
        public void La_session_retrouvee_le_delai_d_un_429_reste_du()
        {
            var banc = new Banc(Manque("429:600"));
            banc.Tic(0);
            banc.Tic(0);

            banc.Jeton.SessionRetrouvee();
            banc.Tic(599.999);
            Assert.That(banc.Demandes, Is.EqualTo(new double[] { 0 }));
            banc.Tic(600);
            Assert.That(banc.Demandes, Is.EqualTo(new double[] { 0, 600 }));
        }

        [Test]
        public void Une_demande_en_route_quand_la_session_est_retrouvee_garde_le_delai_de_son_429()
        {
            var enRoute = new TaskCompletionSource<ReponseDeJeton>();
            var banc = new Banc(_ => enRoute.Task);
            banc.Tic(0);

            banc.Jeton.SessionRetrouvee();
            enRoute.SetResult(new ReponseDeJeton(Echec("429:600")));
            banc.Tic(1);
            banc.Tic(600.999);
            Assert.That(banc.Demandes, Is.EqualTo(new double[] { 0 }));
        }

        // Le 429 d'avant ne dit plus rien : la demande d'après, en exception, a eu lieu.
        [Test]
        public void La_session_retrouvee_apres_une_exception_n_attend_pas_le_429_d_avant()
        {
            var banc = new Banc(Manque("429:60"), Manque("exception"));
            foreach (var seconde in new double[] { 0, 0, 60, 61 })
            {
                banc.Tic(seconde);
            }

            banc.Jeton.SessionRetrouvee();
            banc.Tic(62);

            Assert.That(banc.Demandes, Is.EqualTo(new double[] { 0, 60, 62 }));
        }

        [Test]
        public void La_session_retrouvee_un_jeton_valide_n_est_pas_redemande()
        {
            var banc = new Banc(Jeton("a", Heure));
            banc.Tic(0);

            banc.Jeton.SessionRetrouvee();
            banc.Tic(1);

            Assert.That(banc.Demandes, Is.EqualTo(new double[] { 0 }));
        }

        // ─── Le débit : 10 demandes par heure et par compte ───

        [Test]
        public void Une_session_perdue_et_retrouvee_sans_fin_ne_depasse_pas_10_demandes_par_heure()
        {
            var banc = new Banc(Manque("session-perdue"));

            for (var seconde = 0; seconde <= Heure; seconde++)
            {
                banc.Tic(seconde);
                banc.Jeton.SessionRetrouvee();
            }

            Assert.That(banc.Demandes, Is.EqualTo(new double[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, Heure }));
        }

        // Un tic par seconde pendant 6 heures : de onze demandes de suite, la dernière part une heure au
        // moins après la première.
        [TestCase("503")]
        [TestCase("429")]
        [TestCase("429:1")]
        [TestCase("session-perdue")]
        [TestCase("exception")]
        [TestCase("a-renouveler")]
        [TestCase("expire")]
        public void Une_panne_continue_ne_depasse_jamais_10_demandes_par_heure(string mot)
        {
            var banc = new Banc(Manque(mot));

            for (var seconde = 0; seconde < 6 * Heure; seconde++)
                banc.Tic(seconde);

            Assert.That(banc.Demandes.Count, Is.GreaterThan(10));
            for (var i = 10; i < banc.Demandes.Count; i++)
                Assert.That(banc.Demandes[i] - banc.Demandes[i - 10], Is.GreaterThanOrEqualTo(Heure));
        }

        // ─── Le jeton hors des textes, les arguments ───

        [Test]
        public void Le_jeton_n_apparait_dans_aucun_texte()
        {
            const string jeton = "tk.secret";
            var banc = new Banc(Jeton(jeton, Heure));
            banc.Tic(0);
            Assert.That(banc.Courant(0), Is.EqualTo(jeton));

            Assert.That(banc.Jeton.ToString(), Does.Not.Contain(jeton));
            Assert.That(Recu(jeton, Heure).ToString(), Does.Not.Contain(jeton));
        }

        [Test]
        public void La_demande_un_jeton_et_un_echec_sont_exiges()
        {
            Assert.Throws<ArgumentNullException>(() => new JetonDeCarte(null));
            Assert.Throws<ArgumentException>(() => new ReponseDeJeton(null, Depart));
            Assert.Throws<ArgumentException>(() => new ReponseDeJeton("", Depart));
            Assert.Throws<ArgumentNullException>(() => new ReponseDeJeton(null));
        }
    }
}
