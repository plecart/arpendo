using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Client.Carte;
using Arpendo.Client.Rendu.Tests;
using Arpendo.Client.Tests.Reseau;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Arpendo.Client.Tests.Carte
{
    /// <summary>
    /// Le pilote du jeton de carte, à une heure donnée : la carte s'ouvre au premier jeton, une seule
    /// fois ; d'ici là, il dit ce que montre le bandeau ; un échec et une exception vont au journal, sans
    /// rien du jeton.
    /// </summary>
    public class PiloteDuJetonDeCarteTests
    {
        static readonly DateTimeOffset Debut = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);

        PiloteDuJetonDeCarte pilote;
        List<ConditionDuBandeau?> conditions;
        int ouvertures;

        [SetUp]
        public void Preparer()
        {
            pilote = new GameObject(nameof(PiloteDuJetonDeCarteTests)).AddComponent<PiloteDuJetonDeCarte>();
            conditions = new List<ConditionDuBandeau?>();
            ouvertures = 0;
        }

        [TearDown]
        public void Detruire() => UnityEngine.Object.DestroyImmediate(pilote.gameObject);

        void Piloter(Func<Task<ReponseDeJeton>> demander, Reprises reprises = null) => pilote.Piloter(
            new JetonDeCarte(demander), reprises ?? new Reprises(_ => Task.CompletedTask), conditions.Add, () => ouvertures++);

        [Test]
        public void Au_premier_jeton_la_carte_s_ouvre_et_un_renouvellement_ne_la_rouvre_pas()
        {
            var demandes = 0;
            Piloter(() => Task.FromResult(new ReponseDeJeton("tk." + ++demandes, Debut.AddHours(demandes))));

            pilote.Tic(Debut);
            Assert.That(ouvertures, Is.EqualTo(1));

            pilote.Tic(Debut.AddMinutes(58));
            Assert.That(demandes, Is.EqualTo(2));
            Assert.That(ouvertures, Is.EqualTo(1));
            Assert.That(conditions, Is.Empty);
        }

        // Le réseau absent garde la demande en vol : il ne se lit que dans les reprises.
        [Test]
        public void Le_bandeau_dit_le_reseau_absent_puis_le_serveur_puis_laisse_la_place_a_la_carte()
        {
            var attente = new TaskCompletionSource<bool>();
            var reprises = new Reprises(_ => attente.Task);
            var tentative = new FausseTentative { Statut = 0 };
            var relais = new FauxRelais { Reponse = new Jeton("jeton-a", 1) };
            var client = new ClientDuJetonDeCarte(relais, new ClientHttp(tentative, reprises, 42), "https://api.example");
            Piloter(client.Demander, reprises);
            LogAssert.Expect(LogType.Warning, "jeton de carte : ErreurServeur");

            pilote.Tic(Debut);
            pilote.Tic(Debut.AddSeconds(1));
            Assert.That(conditions, Is.EqualTo(new ConditionDuBandeau?[] { ConditionDuBandeau.PasDeReseau }));

            tentative.Statut = 503;
            attente.SetResult(true);
            pilote.Tic(Debut.AddSeconds(2));
            Assert.That(conditions, Is.EqualTo(new ConditionDuBandeau?[] { ConditionDuBandeau.PasDeReseau, ConditionDuBandeau.ServeurInjoignable }));

            tentative.Statut = 200;
            tentative.Corps = @"{""token"":""tk.a"",""expires_at"":""2026-12-22T14:00:00Z""}";
            pilote.Tic(Debut.AddMinutes(1));
            Assert.That(ouvertures, Is.EqualTo(1));
            Assert.That(conditions.Count, Is.EqualTo(2), "la carte ouverte, le pilote ne dit plus rien au bandeau");
        }

        [Test]
        public void Un_echec_se_journalise_une_fois_par_son_issue_et_n_ouvre_rien()
        {
            var client = new ClientHttp(new FausseTentative { Statut = 503 }, new Reprises(_ => Task.CompletedTask), 42);
            var relais = new FauxRelais { Reponse = new Jeton("jeton-a", 1) };
            Piloter(new ClientDuJetonDeCarte(relais, client, "https://api.example").Demander);
            LogAssert.Expect(LogType.Warning, "jeton de carte : ErreurServeur");

            pilote.Tic(Debut);
            pilote.Tic(Debut.AddSeconds(1));

            LogAssert.NoUnexpectedReceived();
            Assert.That(ouvertures, Is.Zero);
        }

        [Test]
        public void Une_exception_se_journalise_par_sa_classe_seule()
        {
            Piloter(() => Task.FromException<ReponseDeJeton>(new FormatException("tk.secret")));
            LogAssert.Expect(LogType.Error, "jeton de carte : FormatException");

            pilote.Tic(Debut);

            LogAssert.NoUnexpectedReceived();
            Assert.That(ouvertures, Is.Zero);
            Assert.That(conditions, Is.EqualTo(new ConditionDuBandeau?[] { ConditionDuBandeau.ServeurInjoignable }));
        }
    }
}
