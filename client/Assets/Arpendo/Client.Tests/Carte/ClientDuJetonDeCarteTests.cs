using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Client.Carte;
using Arpendo.Client.Rendu.Tests;
using Arpendo.Client.Tests.Reseau;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;

namespace Arpendo.Client.Tests.Carte
{
    /// <summary>
    /// <c>GET /v1/map-token</c>, sur un faux relais et une fausse tentative derrière le client HTTP du
    /// domaine : la requête, le jeton et son expiration ramenée à l'heure du téléphone, telle que
    /// <see cref="JetonDeCarte"/> l'emploie, et ce que rend un échec (<c>api/README.md</c>, « Jeton
    /// Mapbox »).
    /// </summary>
    public class ClientDuJetonDeCarteTests
    {
        const string CorpsRecu = @"{""token"":""tk.recu"",""expires_at"":""2026-12-22T13:00:00Z""}";

        // L'heure du serveur à sa réponse, une heure avant l'expiration du jeton.
        static readonly DateTimeOffset HeureDuServeur = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        static readonly TimeSpan Duree = TimeSpan.FromHours(1);

        FauxRelais relais;
        FausseTentative tentative;
        DateTimeOffset telephone;

        [SetUp]
        public void Preparer()
        {
            relais = new FauxRelais { Reponse = new Jeton("jeton-a", 1) };
            tentative = new FausseTentative { Corps = CorpsRecu, HeureDuServeur = HeureDuServeur };
            telephone = HeureDuServeur;
        }

        ClientDuJetonDeCarte Client() =>
            new ClientDuJetonDeCarte(
                relais, new ClientHttp(tentative, new Reprises(_ => Task.CompletedTask), 42), "https://api.example/", () => telephone);

        // La demande, finie aussitôt : les faux n'attendent rien.
        ReponseDeJeton Demander()
        {
            var reponse = Client().Demander();
            Assert.That(reponse.IsCompleted, Is.True);
            return reponse.GetAwaiter().GetResult();
        }

        [Test]
        public void Le_jeton_se_demande_avec_le_jeton_d_acces()
        {
            var reponse = Demander();

            var (url, entetes) = tentative.Requetes[0];
            Assert.That(url, Is.EqualTo("https://api.example/v1/map-token"));
            Assert.That(entetes["Authorization"], Is.EqualTo("Bearer jeton-a"));
            Assert.That(reponse.Jeton, Is.EqualTo("tk.recu"));
            Assert.That(reponse.Expiration, Is.EqualTo(HeureDuServeur + Duree));
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void Une_horloge_fausse_ne_change_pas_la_duree_du_jeton(int heuresDAvance)
        {
            telephone = HeureDuServeur.AddHours(heuresDAvance);
            var jeton = new JetonDeCarte(Client().Demander);

            jeton.Tic(telephone);

            Assert.That(jeton.Courant(telephone), Is.EqualTo("tk.recu"));
            Assert.That(jeton.Courant(telephone + Duree - TimeSpan.FromSeconds(1)), Is.EqualTo("tk.recu"));
            Assert.That(jeton.Courant(telephone + Duree), Is.Null);
        }

        [Test]
        public void Sans_heure_du_serveur_l_expiration_est_prise_telle_quelle()
        {
            tentative.HeureDuServeur = null;
            telephone = HeureDuServeur.AddMinutes(10);

            Assert.That(Demander().Expiration, Is.EqualTo(HeureDuServeur + Duree));
        }

        [Test]
        public void Un_refus_du_serveur_est_rendu_en_echec()
        {
            tentative.Statut = 503;

            var reponse = Demander();

            Assert.That(reponse.Jeton, Is.Null);
            Assert.That(reponse.Echec.Echange.Issue, Is.EqualTo(IssueDEchange.ErreurServeur));
        }

        [Test]
        public void Sans_session_aucune_requete_ne_part_et_l_echec_le_dit()
        {
            var aucune = new AucuneSession();
            relais.Reponse = aucune;

            Assert.That(Demander().Echec.SansJeton, Is.SameAs(aucune));
            Assert.That(tentative.Requetes, Is.Empty);
        }

        [TestCase(@"{""expires_at"":""2026-12-22T13:00:00Z""}")]
        [TestCase(@"{""token"":"""",""expires_at"":""2026-12-22T13:00:00Z""}")]
        [TestCase(@"{""token"":""tk.recu""}")]
        [TestCase(@"{""token"":""tk.recu"",""expires_at"":""demain""}")]
        public void Un_succes_illisible_leve_sans_rien_dire_du_corps(string corps)
        {
            tentative.Corps = corps;

            var exception = Assert.Throws<FormatException>(() => Demander());

            Assert.That(exception.ToString(), Does.Not.Contain("tk.recu").And.Not.Contain("demain"));
        }
    }
}
