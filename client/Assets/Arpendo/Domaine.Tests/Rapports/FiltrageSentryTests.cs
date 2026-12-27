using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Arpendo.Domaine.Rapports;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Rapports
{
    /// <summary>
    /// Le filtrage des événements Sentry. Ses cas viennent de <c>rapport_erreurs_test.dart</c>, dans
    /// le socle Flutter (ADR client-07, « Filtrage Sentry »), ses règles de <c>scrub</c>, dans
    /// <c>api/src/arpendo_api/core/sentry.py</c>, qui fait foi. Les bornes partagées avec le serveur
    /// sont épinglées à part, par <c>contrats/filtrage-sentry.json</c> : ce fichier garde ses propres
    /// valeurs, et n'y lit rien. Il tourne par <c>dotnet test</c> et en EditMode, et s'en tient au
    /// sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class FiltrageSentryTests
    {
        // Écrit ici, et non lu dans `FiltrageSentry.Marqueur` : un marqueur muté doit rougir.
        const string Retire = "[retiré]";

        static Dictionary<string, object> Carte(params object[] clesEtValeurs)
        {
            var carte = new Dictionary<string, object>();
            for (var i = 0; i < clesEtValeurs.Length; i += 2)
            {
                carte.Add((string)clesEtValeurs[i], clesEtValeurs[i + 1]);
            }
            return carte;
        }

        static List<object> Liste(params object[] elements) => new List<object>(elements);

        // Toutes les chaînes d'un arbre, à plat, sans supposer où elles logent.
        static List<string> Chaines(object valeur)
        {
            switch (valeur)
            {
                case string texte:
                    return new List<string> { texte };
                case IDictionary carte:
                    return carte.Values.Cast<object>().SelectMany(Chaines).ToList();
                case IList liste:
                    return liste.Cast<object>().SelectMany(Chaines).ToList();
                default:
                    return new List<string>();
            }
        }

        // ─── Les motifs, dans un texte ─────────────────────────────────────────────────────────

        [TestCase("échec à 48.858370, 2.294481", "échec à [retiré]")]
        [TestCase("refus pour Bearer eyJhbGci.OiJIUzI1NiJ9_x", "refus pour [retiré]")]
        [TestCase("refus pour BEARER abc.def_ghi", "refus pour [retiré]")]
        [TestCase("compte joueur.un+test@exemple.fr introuvable", "compte [retiré] introuvable")]
        public void Retire_d_un_texte_la_position_le_jeton_porteur_et_l_adresse_e_mail(string texte, string attendu)
        {
            Assert.That(FiltrageSentry.AssainirTexte(texte), Is.EqualTo(attendu));
        }

        // Les formes de `FORMES_DE_POSITION` en chaînes (`api/tests/test_sentry.py`), dans l'ordre :
        // virgule, longitude négative, longitude négative et espace, tiret nu, tiret espacé, query
        // string REST, WKT PostGIS, JSON sérialisé en chaîne, saut de ligne, point-virgule, décimale
        // fine devant la paire, horodatage devant la paire, repr à précision intercalée, une seule
        // coordonnée, nommée.
        [TestCase("48.858370, 2.294481")]
        [TestCase("48.858370, -2.294481")]
        [TestCase("48.858370 -2.294481")]
        [TestCase("hote-48.858370-2.294481")]
        [TestCase("48.858370 - 2.294481")]
        [TestCase("lat=48.858370&lon=2.294481")]
        [TestCase("POINT(2.294481 48.858370)")]
        [TestCase(@"{""latitude"": 48.858370, ""longitude"": 2.294481}")]
        [TestCase("48.858370\n2.294481")]
        [TestCase("48.858370;2.294481")]
        [TestCase("12.3456, 48.858370, 2.294481")]
        [TestCase("2026-09-03T08:41:35.751365Z, 48.858370, 2.294481")]
        [TestCase("Point(latitude=48.858370, p=12.5, longitude=2.294481)")]
        [TestCase("start_lat=48.858370")]
        public void Chaque_forme_d_une_position_en_texte_est_retiree(string texte)
        {
            var rendu = FiltrageSentry.AssainirTexte(texte);

            Assert.That(rendu, Does.Not.Contain("48.85837"));
            Assert.That(rendu, Does.Not.Contain("2.294481"));
        }

        [TestCase("48.858, 2.294", "48.858, 2.294")]
        [TestCase("48.8583, 2.2944", Retire)]
        public void Trois_decimales_ne_localisent_pas_quatre_oui(string texte, string attendu)
        {
            Assert.That(FiltrageSentry.AssainirTexte(texte), Is.EqualTo(attendu));
        }

        // Ce qui ressemble à une position sans en être une : un horodatage porte la forme décimale
        // d'un degré ; deux centiles sont séparés par leur unité et le nom du suivant ; une plage
        // n'a que deux décimales ; « latence » et « plateforme » contiennent « lat » sans le nommer ;
        // un entier ne localise personne.
        [TestCase("échec à 2026-09-05T12:35.751365Z")]
        [TestCase("trace 3f2c9a4e-1b7d-4c8e-9a0f-5d6e7f8a9b0c")]
        [TestCase("p50=12.345678ms p99=98.765432ms")]
        [TestCase("entre 12.50-13.75")]
        [TestCase("latence: 12.5")]
        [TestCase("plateforme 1.5")]
        [TestCase("lat=48")]
        public void Laisse_ce_qui_ressemble_a_une_donnee_sensible_sans_en_etre_une(string texte)
        {
            Assert.That(FiltrageSentry.AssainirTexte(texte), Is.EqualTo(texte));
        }

        [Test]
        public void Un_texte_absent_reste_absent()
        {
            Assert.That(FiltrageSentry.AssainirTexte(null), Is.Null);
        }

        // ─── Les emplacements d'un événement ───────────────────────────────────────────────────

        [Test]
        public void Assainit_le_gabarit_d_un_message_et_ses_parametres()
        {
            var evenement = Carte("logentry", Carte("message", "compte %s introuvable", "params", Liste("joueur@exemple.fr")));

            Assert.That(
                FiltrageSentry.Assainir(evenement),
                Is.EqualTo(Carte("logentry", Carte("message", "compte %s introuvable", "params", Liste(Retire)))));
        }

        [Test]
        public void Retire_un_motif_de_la_valeur_d_une_exception_et_laisse_son_type()
        {
            var evenement = Carte("exception", Carte("values", Liste(Carte("type", "ApiException", "value", "401 sur Bearer abc.def_ghi"))));

            Assert.That(
                FiltrageSentry.Assainir(evenement),
                Is.EqualTo(Carte("exception", Carte("values", Liste(Carte("type", "ApiException", "value", "401 sur [retiré]"))))));
        }

        [Test]
        public void Retire_un_motif_du_texte_et_des_donnees_d_un_fil_d_ariane()
        {
            var evenement = Carte("breadcrumbs", Carte("values", Liste(Carte(
                "message", "ping joueur@exemple.fr",
                "data", Carte("url", "https://api.test/p?lat=48.858370&lon=2.294481")))));

            Assert.That(
                FiltrageSentry.Assainir(evenement),
                Is.EqualTo(Carte("breadcrumbs", Carte("values", Liste(Carte(
                    "message", "ping [retiré]",
                    "data", Carte("url", "https://api.test/p?lat=[retiré]")))))));
        }

        [Test]
        public void Assainit_les_contextes_et_les_etiquettes()
        {
            var evenement = Carte(
                "contexts", Carte("partie", Carte("hote", "joueur@exemple.fr")),
                "tags", Carte("compte", "joueur@exemple.fr"));

            Assert.That(
                FiltrageSentry.Assainir(evenement),
                Is.EqualTo(Carte("contexts", Carte("partie", Carte("hote", Retire)), "tags", Carte("compte", Retire))));
        }

        [Test]
        public void Retire_une_paire_de_coordonnees_ecrite_en_nombres_dans_une_carte_ou_une_liste()
        {
            var evenement = Carte(
                "extra", Carte("position", Carte("lat", 48.85837, "lon", 2.294481)),
                "logentry", Carte("params", Liste(48.85837, 2.294481)));

            Assert.That(
                FiltrageSentry.Assainir(evenement),
                Is.EqualTo(Carte(
                    "extra", Carte("position", Carte("lat", Retire, "lon", Retire)),
                    "logentry", Carte("params", Liste(Retire, Retire)))));
        }

        // Un événement dont chaque emplacement porteur de texte, nommé par le protocole, porte une
        // donnée interdite. Une liste et une carte y sont typées (`List<string>`,
        // `Dictionary<string, string>`) : le parcours ne demande pas des `object`.
        static Dictionary<string, object> EvenementSature() => Carte(
            "logentry", Carte("message", "vu à %s", "formatted", "vu à 48.858370, 2.294481", "params", Liste("48.858370, 2.294481")),
            "transaction", "GET /joueur@exemple.fr",
            "culprit", "appel Bearer abc.def_ghi",
            "logger", "arpendo.joueur@exemple.fr",
            "server_name", "hote-48.858370-2.294481",
            "fingerprint", new List<string> { "joueur@exemple.fr" },
            "modules", Carte("paquet", "joueur@exemple.fr"),
            "tags", new Dictionary<string, string> { { "compte", "joueur@exemple.fr" } },
            "extra", Carte("position", "lat=48.858370&lon=2.294481"),
            "user", Carte(
                "id", "1",
                "email", "joueur@exemple.fr",
                "username", "pseudo joueur@exemple.fr",
                "name", "joueur@exemple.fr",
                "data", Carte("derniere", "48.858370, 2.294481")),
            "request", Carte(
                "url", "https://api.test/p?lat=48.858370&lon=2.294481",
                "query_string", "compte=joueur@exemple.fr",
                "cookies", "session=Bearer abc.def_ghi",
                "headers", Carte("Authorization", "Bearer abc.def_ghi"),
                "env", Carte("CONTACT", "joueur@exemple.fr"),
                "fragment", "joueur@exemple.fr",
                "data", Carte("corps", "vu à 48.858370, 2.294481")),
            "exception", Carte("values", Liste(Carte(
                "type", "ApiException",
                "value", "401 sur Bearer abc.def_ghi",
                "mechanism", Carte(
                    "type", "reseau",
                    "description", "refus pour joueur@exemple.fr",
                    "data", Carte("compte", "joueur@exemple.fr"))))),
            "threads", Carte("values", Liste(Carte("id", 1, "name", "isolat joueur@exemple.fr"))),
            "breadcrumbs", Carte("values", Liste(Carte(
                "message", "ping joueur@exemple.fr",
                "data", Carte("url", "lat=48.858370&lon=2.294481")))),
            "contexts", Carte("partie", Carte("hote", "joueur@exemple.fr")));

        [TestCase("exemple.fr")]
        [TestCase("Bearer abc")]
        [TestCase("48.858370")]
        public void Aucun_emplacement_ne_laisse_passer_le_motif(string interdit)
        {
            var avant = Chaines(EvenementSature());
            Assert.That(avant.Any(chaine => chaine.Contains(interdit)), Is.True, "l'événement doit vraiment porter le motif");

            var assaini = FiltrageSentry.Assainir(EvenementSature());

            Assert.That(assaini, Is.Not.Null, "un événement abandonné ne prouverait rien");
            var apres = Chaines(assaini);
            Assert.That(apres.Count, Is.EqualTo(avant.Count), "le parcours doit rendre chaque chaîne");
            Assert.That(apres.Where(chaine => chaine.Contains(interdit)).ToList(), Is.Empty);
        }

        // ─── La forme d'un degré, et la règle de la paire ──────────────────────────────────────

        // La forme se lit sur le nombre tel que Python l'écrit (`repr`) : au moins quatre décimales,
        // au plus 180 en valeur absolue.
        [TestCase(48.858, 2.294, false)] // trois décimales
        [TestCase(48.8583, 2.2944, true)] // quatre
        [TestCase(1810.123456, 2420.654321, false)] // hors des bornes d'un degré
        [TestCase(179.9999, -179.9999, true)] // à 180 près, signe compris
        [TestCase(-180.0001, 2.2944, false)] // au-delà de 180 en valeur absolue : un seul degré
        [TestCase(0.0001, 2.2944, true)] // « 0.0001 » : notation fixe, quatre décimales
        [TestCase(0.00001, 2.2944, false)] // « 1e-05 » : pas de point, aucune décimale
        [TestCase(1.5e-05, 2.2944, true)] // « 1.5e-05 » : cinq caractères après le point, comme côté serveur
        [TestCase(0.30000000000000004, 2.2944, true)] // dix-sept décimales sous `repr`, que 15 chiffres significatifs arrondiraient à « 0.3 »
        public void Une_paire_de_nombres_n_est_retiree_que_si_chacun_a_la_forme_d_un_degre(double a, double b, bool retiree)
        {
            var attendu = retiree ? Carte("a", Retire, "b", Retire) : Carte("a", a, "b", b);

            Assert.That(FiltrageSentry.Assainir(Carte("extra", Carte("a", a, "b", b))), Is.EqualTo(Carte("extra", attendu)));
        }

        // Un téléphone français écrit « 48,8583 » : la forme se lit hors de la culture du fil.
        [Test]
        public void Lit_les_decimales_d_un_nombre_quelle_que_soit_la_culture()
        {
            var culture = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
            try
            {
                Assert.That(
                    FiltrageSentry.Assainir(Carte("extra", Carte("a", 48.8583, "b", 2.2944))),
                    Is.EqualTo(Carte("extra", Carte("a", Retire, "b", Retire))));
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }

        [Test]
        public void Laisse_un_flottant_fin_qui_n_a_pas_de_voisin_de_meme_forme()
        {
            var evenement = Carte("extra", Carte("duree", 12.345678, "appels", 3));

            Assert.That(FiltrageSentry.Assainir(evenement), Is.EqualTo(Carte("extra", Carte("duree", 12.345678, "appels", 3))));
        }

        [Test]
        public void Laisse_intacts_le_reste_du_message_et_les_champs_voisins()
        {
            var evenement = Carte(
                "event_id", "9b1deb4d3b7d4bad9bdd2b0d7b3dcb6d",
                "level", "warning",
                "message", "démarrage refusé : 3 tentatives",
                "handled", true,
                "dist", null);

            Assert.That(FiltrageSentry.Assainir(evenement), Is.EqualTo(Carte(
                "event_id", "9b1deb4d3b7d4bad9bdd2b0d7b3dcb6d",
                "level", "warning",
                "message", "démarrage refusé : 3 tentatives",
                "handled", true,
                "dist", null)));
        }

        [Test]
        public void Rend_une_copie_sans_toucher_l_evenement_recu()
        {
            var evenement = Carte("message", "compte joueur@exemple.fr", "extra", Carte("position", Liste(48.85837, 2.294481)));

            var assaini = FiltrageSentry.Assainir(evenement);

            Assert.That(assaini, Is.EqualTo(Carte("message", "compte [retiré]", "extra", Carte("position", Liste(Retire, Retire)))));
            Assert.That(evenement, Is.EqualTo(Carte("message", "compte joueur@exemple.fr", "extra", Carte("position", Liste(48.85837, 2.294481)))));
        }

        // ─── Ce qu'il ne sait pas filtrer : il l'abandonne, et ne lève jamais ──────────────────

        [Test]
        public void Abandonne_un_evenement_cyclique()
        {
            var cycle = new Dictionary<string, object>();
            cycle["moi"] = cycle;

            Assert.That(FiltrageSentry.Assainir(cycle), Is.Null);
        }

        // La racine compte : 64 conteneurs imbriqués passent, le 65e abandonne l'événement.
        [TestCase(64, false)]
        [TestCase(65, true)]
        public void Abandonne_un_evenement_imbrique_au_dela_de_64_conteneurs(int conteneurs, bool abandonne)
        {
            var evenement = Carte();
            var courant = evenement;
            for (var i = 1; i < conteneurs; i++)
            {
                var enfant = Carte();
                courant.Add("enfant", enfant);
                courant = enfant;
            }

            Assert.That(FiltrageSentry.Assainir(evenement) == null, Is.EqualTo(abandonne));
        }

        // Une carte qui lève dès qu'on la lit, comme la `_CarteHostile` du socle Flutter : la largeur
        // du rattrapage, toute exception et pas seulement celles que le parcours lève lui-même.
        class CarteHostile : Hashtable
        {
            public override ICollection Values => throw new FormatException("carte hostile");

            public override IDictionaryEnumerator GetEnumerator() => throw new FormatException("carte hostile");
        }

        [Test]
        public void Abandonne_un_evenement_dont_le_parcours_leve()
        {
            Assert.That(FiltrageSentry.Assainir(Carte("extra", new CarteHostile())), Is.Null);
        }

        // Une feuille hors de l'arbre neutre : un nombre de type inconnu du serveur, un caractère,
        // un objet quelconque. L'adaptateur du SDK les ramène à l'arbre ; ici, ils ne partent pas.
        static readonly object[] FeuillesInconnues = { 48.85837f, 'x', new object() };

        [TestCaseSource(nameof(FeuillesInconnues))]
        public void Abandonne_un_evenement_qui_porte_une_feuille_de_type_inconnu(object feuille)
        {
            Assert.That(FiltrageSentry.Assainir(Carte("extra", Carte("valeur", feuille))), Is.Null);
        }

        [Test]
        public void Un_evenement_absent_reste_absent()
        {
            Assert.That(FiltrageSentry.Assainir(null), Is.Null);
        }
    }
}
