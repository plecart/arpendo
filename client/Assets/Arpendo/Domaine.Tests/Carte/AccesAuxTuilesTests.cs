using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;
using Arpendo.Domaine.Tests.Compte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Carte
{
    /// <summary>
    /// Ce que devient le départ des requêtes de tuiles quand Mapbox les refuse (issue #214, décisions 8, 9 et 17),
    /// sur une fausse horloge et un faux serveur de jetons. Les heures se comptent en secondes.
    /// Ce fichier tourne par <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de
    /// NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class AccesAuxTuilesTests
    {
        const int Heure = 3600;

        static readonly DateTimeOffset Depart = new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);

        // Les attentes après des essais manqués de suite, celles de JetonDeCarteTests.
        static readonly int[] Attentes = { 30, 60, 120, 240, 480, 900, 900, 900 };

        // Le jeu : l'horloge, le jeton demandé une fois par seconde, et le serveur, qui rend ses jetons dans l'ordre,
        // le dernier indéfiniment, chacun pour une heure ; null, une panne.
        sealed class Banc
        {
            readonly Queue<string> jetons;
            readonly JetonDeCarte jeton;

            public Banc(params string[] jetons)
            {
                this.jetons = new Queue<string>(jetons);
                jeton = new JetonDeCarte(Demander);
                Acces = new AccesAuxTuiles(jeton, () => Depart.AddSeconds(Maintenant));
                jeton.Tic(Depart);
            }

            public double Maintenant { get; set; }

            public AccesAuxTuiles Acces { get; }

            public List<double> Demandes { get; } = new List<double>();

            public string Courant => jeton.Courant(Depart.AddSeconds(Maintenant));

            public void Tic() => jeton.Tic(Depart.AddSeconds(Maintenant));

            // Une image par seconde.
            public void Attendre(double secondes)
            {
                for (var fin = Maintenant + secondes; Maintenant < fin;)
                {
                    Maintenant++;
                    Tic();
                }
            }

            // Une image par seconde, jusqu'à ce qu'une requête puisse partir.
            public AccesAuxTuiles.Depart AttendreUnDepart()
            {
                for (var limite = Maintenant + 2 * Heure; Maintenant < limite; Attendre(1))
                    if (Acces.Partir() is AccesAuxTuiles.Depart depart)
                        return depart;
                Assert.Fail("aucune requête n'est partie en deux heures");
                return null;
            }

            Task<ReponseDeJeton> Demander()
            {
                Demandes.Add(Maintenant);
                var rendu = jetons.Count > 1 ? jetons.Dequeue() : jetons.Peek();
                return Task.FromResult(rendu == null
                    ? new ReponseDeJeton(Issues.De(IssueDEchange.ErreurServeur))
                    : new ReponseDeJeton(rendu, Depart.AddSeconds(Maintenant + Heure)));
            }
        }

        // ─── Sans refus ───

        [Test]
        public void Sans_refus_toutes_les_requetes_partent_avec_le_jeton_courant()
        {
            var banc = new Banc("a", "b");

            Assert.That(Enumerable.Range(0, 30).Select(_ => banc.Acces.Partir().Jeton), Is.All.EqualTo("a"));

            banc.Attendre(Heure);
            Assert.That(banc.Acces.Partir().Jeton, Is.EqualTo("b"));
        }

        [Test]
        public void Sans_jeton_rien_ne_part()
        {
            var banc = new Banc(null, "a");
            Assert.That(banc.Acces.Partir(), Is.Null);
            Assert.That(banc.Acces.Jeton, Is.Null);

            banc.Attendre(31);

            Assert.That(banc.Acces.Partir().Jeton, Is.EqualTo("a"));
            Assert.That(banc.Acces.Jeton, Is.EqualTo("a"));
        }

        // ─── La fin d'une requête ───

        // Toutes les fins, en cinq familles : livrée (2xx, 304), absente (404), refusée (401, 403, 429), en panne (tout
        // autre statut), et sans réponse (0) : hors ligne, délai dépassé, réponse coupée, requête annulée, source
        // détruite, exception. Ce qu'elle fait hors d'un refus : le bandeau, le jeton, et
        // la requête elle-même, à redemander ou à rendre.
        [TestCase(200, false, "a", false)]
        [TestCase(204, false, "a", false)]
        [TestCase(304, false, "a", false)]
        [TestCase(401, true, null, true)]
        [TestCase(403, true, null, true)]
        [TestCase(429, true, "a", true)]
        [TestCase(0, false, "a", false)]
        [TestCase(302, false, "a", false)]
        [TestCase(400, false, "a", false)]
        [TestCase(404, false, "a", false)]
        [TestCase(422, false, "a", false)]
        [TestCase(500, false, "a", false)]
        [TestCase(503, false, "a", false)]
        public void Seuls_401_403_et_429_sont_un_refus(int statut, bool enRefus, string jeton, bool aRedemander)
        {
            var banc = new Banc("a");

            Assert.That(banc.Acces.Partir().Finir(statut), Is.EqualTo(aRedemander));

            Assert.That(banc.Acces.EnRefus, Is.EqualTo(enRefus));
            Assert.That(banc.Courant, Is.EqualTo(jeton));
        }

        // Les mêmes fins, pour l'essai qui part pendant un refus. Livré ou absent, son jeton est accepté : le refus se
        // lève. Refusé ou en panne, il est manqué : le suivant part après l'attente suivante, 60 s. Sans réponse, il ne
        // dit rien : la même recommence, 30 s. Aucune ne bloque.
        [TestCase(200, 0)]
        [TestCase(204, 0)]
        [TestCase(304, 0)]
        [TestCase(404, 0)]
        [TestCase(401, 60)]
        [TestCase(403, 60)]
        [TestCase(429, 60)]
        [TestCase(302, 60)]
        [TestCase(400, 60)]
        [TestCase(422, 60)]
        [TestCase(500, 60)]
        [TestCase(503, 60)]
        [TestCase(0, 30)]
        public void Un_jeton_accepte_leve_le_refus_et_aucune_fin_ne_le_bloque(int statut, int attente)
        {
            var banc = new Banc("a");
            banc.Acces.Partir().Finir(429);
            var essai = banc.AttendreUnDepart();
            var debut = banc.Maintenant;

            essai.Finir(statut);

            Assert.That(banc.Acces.EnRefus, Is.EqualTo(attente > 0));
            var suivant = banc.AttendreUnDepart();
            Assert.That(banc.Maintenant - debut, Is.InRange(attente, attente == 0 ? 0 : attente + 1));
            suivant.Finir(200);
            Assert.That(banc.Acces.EnRefus, Is.False);
        }

        // Une coupure pendant un refus : dix essais sans réponse, le délai d'un 429 compris, n'allongent rien.
        [TestCase(null, 30)]
        [TestCase(7, 7)]
        public void Des_essais_sans_reponse_n_avancent_pas_l_attente(int? delai, int attente)
        {
            var banc = new Banc("a");
            banc.Acces.Partir().Finir(429, delai);
            for (var coupure = 0; coupure < 10; coupure++)
            {
                var essai = banc.AttendreUnDepart();
                var debut = banc.Maintenant;
                essai.Finir(0);

                banc.Maintenant = debut + attente - 0.001;
                Assert.That(banc.Acces.Partir(), Is.Null);
                banc.Maintenant = debut + attente;
            }
            var reprise = banc.Maintenant;

            banc.AttendreUnDepart().Finir(503);
            banc.AttendreUnDepart();

            Assert.That(banc.Maintenant - reprise, Is.InRange(60, 61));
        }

        [Test]
        public void Une_requete_ne_finit_qu_une_fois()
        {
            var banc = new Banc("a");
            var requete = banc.Acces.Partir();
            requete.Finir(200);

            Assert.That(requete.Finir(401), Is.False);

            Assert.That(banc.Acces.EnRefus, Is.False);
            Assert.That(banc.Courant, Is.EqualTo("a"));
        }

        // ─── Pendant un refus ───

        [Test]
        public void Pendant_un_refus_une_seule_requete_essaie_et_les_autres_partent_a_sa_livraison([Values(401, 403, 429)] int statut)
        {
            var banc = new Banc("a");
            banc.Acces.Partir().Finir(statut);
            Assert.That(banc.Acces.Partir(), Is.Null);

            var essai = banc.AttendreUnDepart();
            Assert.That(banc.Acces.Partir(), Is.Null);
            banc.Attendre(9);
            Assert.That(banc.Acces.Partir(), Is.Null, "l'essai est encore en route");

            essai.Finir(200);
            Assert.That(Enumerable.Range(0, 30).Select(_ => banc.Acces.Partir()), Has.None.Null);
        }

        // Le même jeton revient du serveur, qui le garde en cache : il se réessaie comme un autre. Les jetons se
        // demandent aux attentes de JetonDeCarte, une fois par essai.
        [TestCase("a", "a", "a")]
        [TestCase("a", "b", "c")]
        public void Un_jeton_refuse_se_redemande_et_s_essaie_a_des_attentes_croissantes(params string[] jetons)
        {
            var banc = new Banc(jetons);
            var requete = banc.Acces.Partir();

            for (var rang = 0; rang < Attentes.Length; rang++)
            {
                var refus = banc.Maintenant;
                requete.Finir(401);
                Assert.That(banc.Courant, Is.Null);

                requete = banc.AttendreUnDepart();

                Assert.That(banc.Maintenant - refus, Is.InRange(Attentes[rang], Attentes[rang] + 1));
                Assert.That(banc.Demandes, Has.Count.EqualTo(rang + 2));
                Assert.That(banc.Demandes.Last() - refus, Is.GreaterThanOrEqualTo(Attentes[rang]), "le jeton se redemande aussi après l'attente");
                Assert.That(requete.Jeton, Is.EqualTo(jetons[Math.Min(rang + 1, jetons.Length - 1)]));
            }
        }

        [Test]
        public void Un_429_garde_le_jeton_et_attend_le_delai_de_la_reponse()
        {
            var banc = new Banc("a");
            banc.Acces.Partir().Finir(429, delaiSecondes: 7);
            Assert.That(banc.Courant, Is.EqualTo("a"));

            banc.Maintenant = 6.999;
            Assert.That(banc.Acces.Partir(), Is.Null);
            banc.Maintenant = 7;
            var essai = banc.Acces.Partir();
            Assert.That(essai.Jeton, Is.EqualTo("a"));

            // Plus long que l'attente suivante, le délai vaut aussi.
            essai.Finir(429, delaiSecondes: Heure / 2);
            banc.Maintenant = 6 + Heure / 2;
            Assert.That(banc.Acces.Partir(), Is.Null);
            banc.Maintenant = 7 + Heure / 2;
            Assert.That(banc.Acces.Partir(), Is.Not.Null);
            Assert.That(banc.Demandes, Is.EqualTo(new double[] { 0 }));
        }

        // Mapbox peut joindre l'intervalle de son débit à toute réponse : il ne raccourcit que l'attente d'un 429.
        [TestCase(401)]
        [TestCase(403)]
        [TestCase(503)]
        public void Hors_d_un_429_le_delai_de_la_reponse_ne_compte_pas(int statut)
        {
            var banc = new Banc("a");
            banc.Acces.Partir().Finir(429);
            var essai = banc.AttendreUnDepart();
            var debut = banc.Maintenant;

            essai.Finir(statut, delaiSecondes: 1);
            banc.AttendreUnDepart();

            Assert.That(banc.Maintenant - debut, Is.InRange(60, 61));
        }

        // Un délai nul ferait partir un essai par image.
        [TestCase(null)]
        [TestCase(0)]
        [TestCase(-5)]
        public void Un_429_sans_delai_suit_les_memes_attentes(int? delai)
        {
            var banc = new Banc("a");
            var requete = banc.Acces.Partir();

            foreach (var attente in Attentes)
            {
                var refus = banc.Maintenant;
                requete.Finir(429, delai);
                banc.Maintenant = refus + attente - 0.001;
                Assert.That(banc.Acces.Partir(), Is.Null);
                banc.Maintenant = refus + attente;
                banc.Tic();
                requete = banc.Acces.Partir();
                Assert.That(requete, Is.Not.Null);
            }
        }

        [Test]
        public void Une_livraison_remet_les_attentes_des_essais_a_zero()
        {
            var banc = new Banc("a");
            banc.Acces.Partir().Finir(429);
            banc.AttendreUnDepart().Finir(429);
            banc.AttendreUnDepart().Finir(200);
            var refus = banc.Maintenant;

            banc.Acces.Partir().Finir(429);
            banc.AttendreUnDepart();

            Assert.That(banc.Maintenant - refus, Is.InRange(30, 31));
        }

        // L'heure du téléphone corrigée en arrière pendant une attente ne la rallonge pas du recul.
        [Test]
        public void Une_horloge_reculee_fait_repartir_l_attente_au_lieu_de_la_geler()
        {
            var banc = new Banc("a");
            banc.Acces.Partir().Finir(429);

            banc.Maintenant = -24 * Heure;
            Assert.That(banc.Acces.Partir(), Is.Null);
            banc.Maintenant = -24 * Heure + 29.999;
            Assert.That(banc.Acces.Partir(), Is.Null);
            banc.Maintenant = -24 * Heure + 30;
            Assert.That(banc.Acces.Partir(), Is.Not.Null);
        }

        // ─── Les fins tardives ───

        [Test]
        public void Les_refus_des_requetes_deja_parties_n_allongent_pas_l_attente([Values(401, 429)] int statut)
        {
            var banc = new Banc("a");
            var parties = Enumerable.Range(0, 30).Select(_ => banc.Acces.Partir()).ToList();
            parties[0].Finir(statut);

            foreach (var tardive in parties.Skip(1))
            {
                banc.Attendre(1);
                Assert.That(tardive.Finir(statut), Is.True, "la requête garde sa place");
            }
            banc.AttendreUnDepart();

            Assert.That(banc.Maintenant, Is.InRange(30, 31));
        }

        // Même texte, même jeton rendu par le serveur : c'est le départ qui date le refus, pas le jeton.
        [TestCase("a", "a")]
        [TestCase("a", "b")]
        public void Un_refus_tardif_ne_retire_pas_le_jeton_recu_depuis(string premier, string second)
        {
            var banc = new Banc(premier, second);
            var tardive = banc.Acces.Partir();
            var livree = banc.Acces.Partir();
            banc.Acces.Partir().Finir(401);
            var essai = banc.AttendreUnDepart();

            Assert.That(tardive.Finir(401), Is.True);
            Assert.That(banc.Courant, Is.EqualTo(second));

            essai.Finir(200);
            Assert.That(livree.Finir(403), Is.True);
            Assert.That(banc.Acces.EnRefus, Is.False);
            Assert.That(banc.Courant, Is.EqualTo(second));
        }

        // Mapbox a pu l'accepter avant de refuser les autres : elle ne dit rien d'après le refus.
        [Test]
        public void Une_livraison_partie_avant_le_refus_ne_le_leve_pas()
        {
            var banc = new Banc("a");
            var tardive = banc.Acces.Partir();
            banc.Acces.Partir().Finir(429);

            Assert.That(tardive.Finir(200), Is.False);

            Assert.That(banc.Acces.EnRefus, Is.True);
            Assert.That(banc.Acces.Partir(), Is.Null);
        }

        [Test]
        public void Une_livraison_ne_cache_pas_le_refus_d_une_requete_partie_avec_elle()
        {
            var banc = new Banc("a");
            var refusee = banc.Acces.Partir();
            banc.Acces.Partir().Finir(200);

            refusee.Finir(401);

            Assert.That(banc.Acces.EnRefus, Is.True);
        }

        // Un jeton arrivé à sa fin pendant la requête n'est pas refusé : elle repart avec le suivant.
        [Test]
        public void Le_refus_d_un_jeton_deja_remplace_ou_expire_n_ouvre_pas_de_refus([Values(true, false)] bool remplace)
        {
            var banc = remplace ? new Banc("a", "b") : new Banc("a", null);
            var requete = banc.Acces.Partir();
            banc.Attendre(Heure);

            Assert.That(requete.Finir(401), Is.True);

            Assert.That(banc.Acces.EnRefus, Is.False);
            Assert.That(banc.Courant, Is.EqualTo(remplace ? "b" : null));
        }

        [Test]
        public void Un_essai_refuse_avec_un_jeton_remplace_en_route_ne_retire_pas_le_nouveau()
        {
            var banc = new Banc("a", "b");
            banc.Attendre(Heure - 300);
            banc.Acces.Partir().Finir(429);
            var essai = banc.AttendreUnDepart();
            Assert.That(essai.Jeton, Is.EqualTo("a"));
            banc.Attendre(60);

            essai.Finir(401);

            Assert.That(banc.Acces.EnRefus, Is.True);
            Assert.That(banc.Courant, Is.EqualTo("b"));
        }

        // ─── Le renouvellement du jeton pendant un refus ───

        // Le jeton refusé pendant sa relève : la demande en vol est l'essai compté, et le jeton qu'elle rend sert.
        [Test]
        public void Un_jeton_refuse_pendant_sa_releve_ne_se_compte_pas_deux_fois()
        {
            var enVol = new TaskCompletionSource<ReponseDeJeton>();
            var demandes = 0;
            var maintenant = Depart;
            var jeton = new JetonDeCarte(() => ++demandes == 1
                ? Task.FromResult(new ReponseDeJeton("a", Depart.AddSeconds(Heure)))
                : enVol.Task);
            var acces = new AccesAuxTuiles(jeton, () => maintenant);
            jeton.Tic(maintenant);
            maintenant = Depart.AddSeconds(Heure - 200);
            jeton.Tic(maintenant);

            acces.Partir().Finir(401);
            enVol.SetResult(new ReponseDeJeton(Issues.De(IssueDEchange.ErreurServeur)));
            jeton.Tic(maintenant);
            maintenant = maintenant.AddSeconds(29);
            jeton.Tic(maintenant);
            Assert.That(demandes, Is.EqualTo(2));
            maintenant = maintenant.AddSeconds(1);
            jeton.Tic(maintenant);

            Assert.That(demandes, Is.EqualTo(3));
        }

        // Refusé deux fois, puis livré : le jeton suivant attend encore son tour, celui d'après le renouvellement
        // d'un jeton jamais refusé repart de 30 s, et ce renouvellement n'attend pas.
        [Test]
        public void Seul_un_jeton_qui_vit_jusqu_a_son_renouvellement_remet_a_zero_l_attente_des_demandes()
        {
            var banc = new Banc("a");
            double AttenteApresUnRefus()
            {
                var refus = banc.Maintenant;
                banc.Acces.Partir().Finir(401);
                banc.AttendreUnDepart().Finir(200);
                return banc.Demandes.Last() - refus;
            }

            Assert.That(AttenteApresUnRefus(), Is.InRange(30, 31));
            Assert.That(AttenteApresUnRefus(), Is.InRange(60, 61));
            Assert.That(AttenteApresUnRefus(), Is.InRange(120, 121));

            var recu = banc.Demandes.Last();
            banc.Attendre(Heure - 240);
            Assert.That(banc.Demandes.Last(), Is.EqualTo(recu + Heure - 240));
            Assert.That(AttenteApresUnRefus(), Is.InRange(30, 31));
        }

        // Une livraison ne dit rien du serveur des jetons : sa panne garde ses attentes, un 429 levé entre-temps compris.
        [Test]
        public void Une_livraison_n_accelere_pas_un_renouvellement_en_echec([Values] bool apresUn429)
        {
            var banc = new Banc("a", null);
            banc.Attendre(Heure - 240);
            var premiere = banc.Demandes.Last();
            if (apresUn429)
                banc.Acces.Partir().Finir(429, delaiSecondes: 1);

            for (var seconde = 0; seconde < 200; seconde++)
            {
                banc.Acces.Partir()?.Finir(200);
                banc.Attendre(1);
            }

            Assert.That(banc.Demandes.Skip(1).Select(demande => demande - premiere), Is.EqualTo(new double[] { 0, 31, 92 }));
        }

        // ─── Le débit de la route : 10 demandes de jeton par heure et par compte ───

        // Une requête par seconde pendant 12 heures, qui finissent par ces statuts, tour à tour : de onze demandes de
        // suite, la dernière part une heure au moins après la première.
        [TestCase("a", 401)]
        [TestCase("a", 403)]
        [TestCase("a", 401, 429)]
        [TestCase("a", 401, 404)]
        [TestCase("a", 401, 500)]
        [TestCase("a", 401, 0)]
        [TestCase("a", 429, 401, 503)]
        [TestCase(null, 401)]
        public void Un_refus_continu_ne_depasse_jamais_10_demandes_de_jeton_par_heure(string jeton, params int[] statuts)
        {
            var banc = new Banc("a", jeton);
            var fins = 0;

            while (banc.Maintenant < 12 * Heure)
            {
                banc.Acces.Partir()?.Finir(statuts[fins++ % statuts.Length]);
                banc.Attendre(1);
            }

            VerifierLeDebit(banc.Demandes);
        }

        // Ce que Mapbox répond, une requête par seconde, selon le rang du jeton, de 1 en 1, et son âge en secondes.
        // Le renouvellement ordinaire d'un jeton d'une heure est à 56 min, 3 360 s.
        static readonly Dictionary<string, Func<int, double, bool>> Livraisons = new Dictionary<string, Func<int, double, bool>>
        {
            ["chaque jeton livre une fois, puis est refusé"] = (rang, age) => age < 1,
            ["un jeton sur deux est refusé"] = (rang, age) => rang % 2 == 0,
            ["un jeton sur deux est refusé après une livraison"] = (rang, age) => rang % 2 == 0 || age < 1,
            ["chaque jeton livre pendant une minute, puis est refusé"] = (rang, age) => age < 60,
            ["chaque jeton est refusé juste avant son renouvellement"] = (rang, age) => age < 3358,
            ["un jeton sur cinq vit jusqu'à son renouvellement"] = (rang, age) => rang % 5 == 0 || age < 1,
        };

        static IEnumerable<string> NomsDesLivraisons => Livraisons.Keys;

        [Test]
        public void Des_livraisons_entre_les_refus_ne_depassent_pas_10_demandes_de_jeton_par_heure(
            [ValueSource(nameof(NomsDesLivraisons))] string livraisons, [Values(401, 403)] int refus, [Values(1, 2)] int jetonsDuServeur)
        {
            var banc = new Banc(Enumerable.Range(0, 1000).Select(rang => "jeton " + rang % jetonsDuServeur).ToArray());

            while (banc.Maintenant < 12 * Heure)
            {
                var livree = Livraisons[livraisons](banc.Demandes.Count, banc.Maintenant - banc.Demandes.Last());
                banc.Acces.Partir()?.Finir(livree ? 200 : refus);
                banc.Attendre(1);
            }

            VerifierLeDebit(banc.Demandes);
        }

        // Le serveur garde un jeton en cache jusqu'à 5 minutes de son expiration : rendu tard, il vit en deux minutes
        // jusqu'à son renouvellement, entre deux séries de refus.
        sealed class BancDuCache
        {
            readonly JetonDeCarte jeton;
            readonly AccesAuxTuiles acces;
            double maintenant;

            public BancDuCache()
            {
                jeton = new JetonDeCarte(() =>
                {
                    Demandes.Add(maintenant);
                    return Task.FromResult(new ReponseDeJeton("a", Depart.AddSeconds(maintenant < 990 ? 1290 : maintenant + Heure)));
                });
                acces = new AccesAuxTuiles(jeton, () => Depart.AddSeconds(maintenant));
            }

            public List<double> Demandes { get; } = new List<double>();

            // Une requête par seconde.
            public void Derouler(double debut, double fin)
            {
                for (maintenant = debut; maintenant < fin; maintenant++)
                {
                    jeton.Tic(Depart.AddSeconds(maintenant));
                    acces.Partir()?.Finir(maintenant >= 900 && maintenant < 1050 ? 200 : 401);
                }
            }
        }

        [Test]
        public void Un_jeton_du_cache_a_la_vie_courte_ne_fait_pas_depasser_10_demandes_par_heure()
        {
            var banc = new BancDuCache();

            banc.Derouler(0, 12 * Heure);

            VerifierLeDebit(banc.Demandes);
            Assert.That(banc.Demandes[10], Is.EqualTo(banc.Demandes[0] + Heure), "la onzième part dès que la première a une heure");
        }

        [Test]
        public void Une_horloge_reculee_ne_gele_pas_les_demandes_retenues_par_le_debit()
        {
            var banc = new BancDuCache();
            banc.Derouler(0, 2000);
            Assert.That(banc.Demandes, Has.Count.EqualTo(10));

            banc.Derouler(-24 * Heure, -24 * Heure + 1000);

            Assert.That(banc.Demandes, Has.Count.GreaterThan(10));
        }

        // Des jetons à la vie d'une minute, comme sous une horloge fausse (JetonDeCarte, « Limite ») : c'est la route qui
        // les arrête, par son 429.
        [Test]
        public void Sans_refus_seules_les_attentes_retiennent_les_demandes()
        {
            var demandes = 0;
            var maintenant = Depart;
            var jeton = new JetonDeCarte(() =>
            {
                demandes++;
                return Task.FromResult(new ReponseDeJeton("a", maintenant.AddSeconds(300)));
            });

            for (; maintenant < Depart.AddSeconds(Heure); maintenant = maintenant.AddSeconds(1))
                jeton.Tic(maintenant);

            Assert.That(demandes, Is.EqualTo(60));
        }

        static void VerifierLeDebit(IReadOnlyList<double> demandes)
        {
            Assert.That(demandes, Has.Count.GreaterThan(10));
            for (var i = 10; i < demandes.Count; i++)
                Assert.That(demandes[i] - demandes[i - 10], Is.GreaterThanOrEqualTo(Heure));
        }

        // ─── Le jeton hors des textes, les arguments ───

        [Test]
        public void Le_jeton_n_apparait_dans_aucun_texte()
        {
            var banc = new Banc("tk.secret");

            Assert.That(banc.Acces.ToString(), Does.Not.Contain("tk.secret"));
            Assert.That(banc.Acces.Partir().ToString(), Does.Not.Contain("tk.secret"));
        }

        [Test]
        public void Le_jeton_et_l_horloge_sont_exiges()
        {
            Assert.Throws<ArgumentNullException>(() => new AccesAuxTuiles(null, () => Depart));
            Assert.Throws<ArgumentNullException>(() => new AccesAuxTuiles(new JetonDeCarte(() => null), null));
        }
    }
}
