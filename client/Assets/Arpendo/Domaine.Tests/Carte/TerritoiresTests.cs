using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arpendo.Domaine.Carte;
using NUnit.Framework;
using static Arpendo.Domaine.Tests.Carte.LieuxDeTuiles;

namespace Arpendo.Domaine.Tests.Carte
{
    /// <summary>
    /// Les bords, les tuiles à prendre et les paquets de la couche des tuiles (spec UX §3.3). Ce fichier tourne par
    /// <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class TerritoiresTests
    {
        const int Moi = 7;
        const int Autre = 3;

        // Place de la République : au cœur de son paquet, voisines comprises.
        static readonly ulong Ici = Index("8a1fb4662b17fff");
        static readonly ulong ACote = GrilleH3.Voisines(Ici)[0];

        // À cheval sur l'antiméridien.
        static readonly ulong SurLAntimeridien = Index("8a9b5dc5596ffff");

        // ─── Les bords ──────────────────────────────────────────────────────────────────────────

        [Test]
        public void Entre_deux_joueurs_chacun_a_son_bord()
        {
            var couche = new CoucheDEssai(null, (Ici, Autre), (ACote, 4));

            Assert.That(couche.TraitVers(Ici, ACote), Is.EqualTo(TraitDeTuile.Bord));
            Assert.That(couche.TraitVers(ACote, Ici), Is.EqualTo(TraitDeTuile.Bord));
        }

        [TestCase(Autre)]
        [TestCase(Moi)]
        [TestCase(null, Description = "sans couleur")]
        public void Entre_deux_tuiles_d_un_meme_joueur_le_trait_interne(int? colorId)
        {
            var couche = new CoucheDEssai(Moi, (Ici, colorId), (ACote, colorId));

            Assert.That(couche.TraitVers(Ici, ACote), Is.EqualTo(TraitDeTuile.Interne));
            Assert.That(couche.TraitVers(ACote, Ici), Is.EqualTo(TraitDeTuile.Interne));
        }

        [TestCase(Autre)]
        [TestCase(null, Description = "sans couleur")]
        public void Une_tuile_seule_a_son_bord_face_au_libre(int? colorId)
        {
            var couche = new CoucheDEssai(null, (Ici, colorId));

            Assert.That(couche[Ici].Traits, Is.EqualTo(Enumerable.Repeat(TraitDeTuile.Bord, 6)));
        }

        [Test]
        public void Une_tuile_libre_qui_n_est_pas_a_prendre_ne_se_dessine_pas()
        {
            var couche = new CoucheDEssai(Moi, (Ici, Autre));

            Assert.That(couche.Dessinees, Is.EquivalentTo(new[] { Ici }));
        }

        // Des propriétaires au hasard, le 1 pour moi : les traits de chaque tuile se comptent contre la grille H3.
        [TestCaseSource(typeof(LieuxDeTuiles), nameof(Tous))]
        public void Sur_un_grand_territoire_les_traits_suivent_la_grille_h3(ulong centre)
        {
            var hasard = new Random(215);
            var proprietaires = Disque(centre, 20).ToDictionary(tuile => tuile, _ => hasard.Next(0, 4)); // 0 : libre
            var couche = new CoucheDEssai(1, proprietaires.Where(tuile => tuile.Value > 0).Select(tuile => (tuile.Key, (int?)tuile.Value)).ToArray());

            foreach (var (tuile, proprietaire) in proprietaires)
            {
                var voisines = GrilleH3.Voisines(tuile).Select(voisine => proprietaires.TryGetValue(voisine, out var autre) ? autre : 0).ToList();
                if (proprietaire == 0 && !voisines.Contains(1))
                {
                    Assert.That(couche.Dessinees.Contains(tuile), Is.False);
                    continue;
                }
                var attendus = voisines.Select(autre => proprietaire == 0
                    ? autre == 0 ? TraitDeTuile.Tirete : TraitDeTuile.Rien
                    : autre == proprietaire ? TraitDeTuile.Interne : TraitDeTuile.Bord);
                Assert.That(couche[tuile].Traits, Is.EquivalentTo(attendus));
                Assert.That(couche[tuile].APrendre, Is.EqualTo(proprietaire == 0));
            }
        }

        // ─── Les tuiles à prendre ───────────────────────────────────────────────────────────────

        [TestCaseSource(typeof(LieuxDeTuiles), nameof(Tous))]
        public void Les_voisines_libres_de_ma_tuile_sont_a_prendre_et_elles_seules(ulong tuile)
        {
            var prise = GrilleH3.Voisines(tuile)[0];
            var couche = new CoucheDEssai(Moi, (tuile, Moi), (prise, Autre));

            Assert.That(couche.APrendre, Is.EquivalentTo(GrilleH3.Voisines(tuile).Where(voisine => voisine != prise)));
            Assert.That(couche.Dessinees, Is.EquivalentTo(couche.APrendre.Append(tuile).Append(prise)));
        }

        [Test]
        public void Le_tirete_borde_une_tuile_a_prendre_sauf_le_long_d_un_bord()
        {
            var couche = new CoucheDEssai(Moi, (Ici, Moi), (ACote, Autre));

            foreach (var tuile in couche.APrendre)
            {
                Assert.That(couche[tuile].ColorId, Is.Null);
                foreach (var voisine in GrilleH3.Voisines(tuile))
                {
                    var attendu = voisine == Ici || voisine == ACote ? TraitDeTuile.Rien : TraitDeTuile.Tirete;
                    Assert.That(couche.TraitVers(tuile, voisine), Is.EqualTo(attendu));
                }
            }
        }

        [TestCase(null)]
        [TestCase(0)]
        [TestCase(11)]
        public void Sans_ma_couleur_rien_n_est_a_prendre(int? maCouleur)
        {
            var couche = new CoucheDEssai(maCouleur, (Ici, Moi), (ACote, null));

            Assert.That(couche.MaCouleur, Is.Null);
            Assert.That(couche.APrendre, Is.Empty);
            Assert.That(couche.Dessinees, Is.EquivalentTo(new[] { Ici, ACote }));
        }

        [TestCase(null)]
        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(11)]
        public void Une_tuile_sans_couleur_connue_est_possedee(int? colorId)
        {
            var couche = new CoucheDEssai(Moi, (Ici, Moi), (ACote, colorId));

            Assert.That(couche[ACote].APrendre, Is.False);
            Assert.That(couche[ACote].ColorId, Is.Null);
            Assert.That(couche.TraitVers(ACote, Ici), Is.EqualTo(TraitDeTuile.Bord));
        }

        [Test]
        public void Changer_ma_couleur_change_les_tuiles_a_prendre()
        {
            var loin = Disque(Ici, 5).Except(Disque(Ici, 4)).First();
            var couche = new CoucheDEssai(Moi, (Ici, Moi), (loin, Autre));

            couche.Remplacer(Autre, (Ici, Moi), (loin, Autre));

            Assert.That(couche.APrendre, Is.EquivalentTo(GrilleH3.Voisines(loin)));
        }

        // ─── Les changements ────────────────────────────────────────────────────────────────────

        [Test]
        public void Une_capture_puis_une_perte_mettent_les_voisines_a_jour()
        {
            var couche = new CoucheDEssai(Moi, (Ici, Moi));

            couche.Changer(EtatDeTuile.Possedee(ACote, Moi));
            Assert.That(couche.TraitVers(Ici, ACote), Is.EqualTo(TraitDeTuile.Interne));
            Assert.That(couche.APrendre, Is.EquivalentTo(Disque(Ici, 1).Union(Disque(ACote, 1)).Except(new[] { Ici, ACote })));

            couche.Changer(EtatDeTuile.Possedee(ACote, Autre));
            Assert.That(couche.TraitVers(Ici, ACote), Is.EqualTo(TraitDeTuile.Bord));
            Assert.That(couche.APrendre, Is.EquivalentTo(GrilleH3.Voisines(Ici).Except(new[] { ACote })));

            couche.Changer(EtatDeTuile.Libre(ACote));
            Assert.That(couche.TraitVers(ACote, Ici), Is.EqualTo(TraitDeTuile.Rien));
            Assert.That(couche.APrendre, Is.EquivalentTo(GrilleH3.Voisines(Ici)));

            couche.Changer(EtatDeTuile.Libre(Ici));
            Assert.That(couche.Dessinees, Is.Empty);
        }

        // La couche d'essai ne relit que les paquets rendus : un paquet oublié la ferait diverger d'une couche neuve.
        [TestCaseSource(typeof(LieuxDeTuiles), nameof(Tous))]
        public void Les_paquets_rendus_suffisent_a_suivre_une_partie(ulong centre)
        {
            var hasard = new Random(215);
            var terrain = Disque(centre, 12).OrderBy(tuile => tuile).ToList();
            var possedees = new Dictionary<ulong, int?>();
            var couche = new CoucheDEssai(Moi);

            for (var tour = 0; tour < 60; tour++)
            {
                var lot = Enumerable.Range(0, hasard.Next(1, 20)).Select(_ => terrain[hasard.Next(terrain.Count)])
                    .Select(tuile => hasard.Next(3) == 0 ? EtatDeTuile.Libre(tuile) : EtatDeTuile.Possedee(tuile, hasard.Next(Moi - 2, Moi + 1))).ToArray();
                foreach (var etat in lot)
                {
                    if (etat.EstPossedee)
                        possedees[etat.Tuile] = etat.ColorId;
                    else
                        possedees.Remove(etat.Tuile);
                }
                var maCouleur = tour % 10 == 9 ? Moi - 1 : Moi;

                if (tour % 10 >= 8)
                    couche.Remplacer(maCouleur, possedees.Select(tuile => (tuile.Key, tuile.Value)).ToArray());
                else
                    couche.Changer(lot);

                var neuve = new CoucheDEssai(couche.MaCouleur, possedees.Select(tuile => (tuile.Key, tuile.Value)).ToArray());
                Assert.That(couche.Description(), Is.EqualTo(neuve.Description()), $"tour {tour}");
            }
        }

        [Test]
        public void Un_ensemble_vide_ne_dessine_rien_et_vide_ce_qui_l_etait()
        {
            var couche = new CoucheDEssai(Moi);
            Assert.That(couche.Rendus, Is.Empty);

            couche.Remplacer(Moi, (Ici, Moi));
            couche.Remplacer(Moi);

            Assert.That(couche.Rendus, Is.EquivalentTo(new[] { PaquetSelonH3Py }));
            Assert.That(couche.Dessinees, Is.Empty);
        }

        [Test]
        public void Une_tuile_repetee_garde_son_dernier_etat()
        {
            var couche = new CoucheDEssai(Moi, (Ici, Autre), (Ici, Moi));
            Assert.That(couche[Ici].ColorId, Is.EqualTo(Moi));

            couche.Changer(EtatDeTuile.Possedee(Ici, Autre), EtatDeTuile.Libre(Ici));
            Assert.That(couche.Dessinees, Is.Empty);

            couche.Changer(EtatDeTuile.Libre(Ici), EtatDeTuile.Possedee(Ici, 4));
            Assert.That(couche[Ici].ColorId, Is.EqualTo(4));
        }

        [Test]
        public void Ce_qui_ne_change_rien_ne_reconstruit_rien()
        {
            var couche = new CoucheDEssai(Moi, (Ici, Moi), (ACote, null));

            couche.Changer(EtatDeTuile.Possedee(Ici, Autre), EtatDeTuile.Possedee(Ici, Moi), EtatDeTuile.Possedee(ACote, 11));
            Assert.That(couche.Rendus, Is.Empty);

            couche.Remplacer(Moi, (Ici, Moi), (ACote, null));
            Assert.That(couche.Rendus, Is.Empty);
        }

        [Test]
        public void Retirer_une_tuile_inconnue_ne_fait_rien()
        {
            var couche = new CoucheDEssai(Moi, (Ici, Moi));

            couche.Changer(EtatDeTuile.Libre(SurLAntimeridien), EtatDeTuile.Libre(0));

            Assert.That(couche.Rendus, Is.Empty);
        }

        [Test]
        public void Un_index_invalide_leve_sans_rien_changer()
        {
            var territoires = new Territoires();
            territoires.Remplacer(Moi, new[] { EtatDeTuile.Possedee(Ici, Moi) });

            Assert.Throws<ArgumentOutOfRangeException>(() => territoires.Changer(new[] { EtatDeTuile.Possedee(Ici, Autre), EtatDeTuile.Possedee(0, Moi) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => territoires.Remplacer(Autre, new[] { EtatDeTuile.Possedee(0, Moi) }));

            var dessinees = territoires.Paquet(PaquetSelonH3Py).Tuiles;
            Assert.That(dessinees.Single(tuile => !tuile.APrendre).ColorId, Is.EqualTo(Moi));
            Assert.That(dessinees.Count, Is.EqualTo(7));
        }

        // ─── La capture ─────────────────────────────────────────────────────────────────────────

        // Ce que ma capture d'Ici trouve autour d'elle.
        static readonly Dictionary<string, (ulong, int?)[]> AvantLaCapture = new Dictionary<string, (ulong, int?)[]>
        {
            ["libre, loin de moi"] = new (ulong, int?)[0],
            ["à prendre"] = new (ulong, int?)[] { (ACote, Moi) },
            ["à un autre"] = new (ulong, int?)[] { (Ici, Autre), (ACote, Autre) },
            ["sans couleur"] = new (ulong, int?)[] { (Ici, null) },
            ["au cœur de mon territoire"] = GrilleH3.Voisines(Ici).Select(voisine => (voisine, (int?)Moi)).Append((Ici, Autre)).ToArray(),
        };

        static IEnumerable<string> CasDeCapture => AvantLaCapture.Keys;

        [TestCaseSource(nameof(CasDeCapture))]
        public void Une_capture_garde_l_ancien_dessin_de_sa_tuile_a_cote_du_nouveau_jusqu_a_sa_fin(string cas)
        {
            var avant = new CoucheDEssai(Moi, AvantLaCapture[cas]);
            var apres = new CoucheDEssai(Moi, AvantLaCapture[cas].Append((Ici, Moi)).ToArray());
            var couche = new CoucheDEssai(Moi, AvantLaCapture[cas]);

            couche.Capturer(Ici);

            Assert.That(couche.Capturee, Is.EqualTo(Ici));
            Assert.That(couche.Description(Ici), Is.EqualTo(apres.Description(PaquetSelonH3Py).Where(DIci)), "seule, telle qu'elle devient");
            var paquet = couche.Description(PaquetSelonH3Py).ToLookup(DIci);
            Assert.That(paquet[true], Is.EqualTo(avant.Description(PaquetSelonH3Py).Where(DIci)), "dans son paquet, telle qu'elle était");
            Assert.That(paquet[false], Is.EqualTo(apres.Description(PaquetSelonH3Py).Where(ligne => !DIci(ligne))), "le reste, déjà changé");

            couche.Terminer();

            Assert.That(couche.Capturee, Is.Null);
            Assert.That(couche.Rendus, Is.EquivalentTo(new[] { PaquetSelonH3Py, Ici }));
            Assert.That(couche.Description(), Is.EqualTo(apres.Description()));
        }

        static bool DIci(string ligne) => ligne.StartsWith($"{Ici:x} ");

        // Pendant la capture d'Ici, ce que fait chaque entrée, puis les tuiles possédées qui restent. Une entrée a sa ligne
        // pour chacune des formes de son changement.
        static readonly Dictionary<string, (Action<CoucheDEssai> Entree, int? MaCouleur, (ulong, int?)[] Reste)> Interruptions =
            new Dictionary<string, (Action<CoucheDEssai>, int?, (ulong, int?)[])>
            {
                ["Terminer"] = (couche => couche.Terminer(), Moi, new (ulong, int?)[] { (Ici, Moi) }),
                ["Capturer une voisine"] = (couche => couche.Capturer(ACote), Moi, new (ulong, int?)[] { (Ici, Moi), (ACote, Moi) }),
                ["Capturer une tuile lointaine"] =
                    (couche => couche.Capturer(SurLAntimeridien), Moi, new (ulong, int?)[] { (Ici, Moi), (SurLAntimeridien, Moi) }),
                ["Changer une voisine"] =
                    (couche => couche.Changer(EtatDeTuile.Possedee(ACote, Autre)), Moi, new (ulong, int?)[] { (Ici, Moi), (ACote, Autre) }),
                ["Changer la tuile capturée"] =
                    (couche => couche.Changer(EtatDeTuile.Possedee(Ici, Autre)), Moi, new (ulong, int?)[] { (Ici, Autre) }),
                ["Changer la tuile capturée, rendue libre"] = (couche => couche.Changer(EtatDeTuile.Libre(Ici)), Moi, new (ulong, int?)[0]),
                ["Remplacer tout par rien"] = (couche => couche.Remplacer(Moi), Moi, new (ulong, int?)[0]),
                ["Remplacer ma couleur seule"] = (couche => couche.Remplacer(Autre, (Ici, Moi)), Autre, new (ulong, int?)[] { (Ici, Moi) }),
            };

        static IEnumerable<string> NomsDesInterruptions => Interruptions.Keys;

        [TestCaseSource(nameof(NomsDesInterruptions))]
        public void Ce_qui_change_pendant_une_capture_la_termine_d_un_coup(string nom)
        {
            var (entree, maCouleur, reste) = Interruptions[nom];
            var couche = new CoucheDEssai(Moi);
            couche.Capturer(Ici);

            entree(couche);

            Assert.That(couche.Capturee, Is.Not.EqualTo(Ici));
            Assert.That(couche.Description(Ici), Is.Empty, "la tuile seule, qui s'animait");
            var attendue = new CoucheDEssai(maCouleur, reste);
            Assert.That(couche.Description().Where(DIci), Is.EqualTo(attendue.Description().Where(DIci)));
            couche.Terminer();
            Assert.That(couche.Description(), Is.EqualTo(attendue.Description()));
        }

        // Le cliquet : une entrée ajoutée à Territoires sans sa ligne rougit ici.
        [Test]
        public void Chaque_entree_a_ses_interruptions()
        {
            var entrees = typeof(Territoires).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(methode => methode.ReturnType == typeof(IReadOnlyCollection<ulong>)).Select(methode => methode.Name);

            Assert.That(entrees, Is.EquivalentTo(Interruptions.Keys.Select(nom => nom.Split(' ')[0]).Distinct()));
        }

        [Test]
        public void Ce_qui_ne_change_rien_laisse_la_capture_aller_a_son_terme()
        {
            var couche = new CoucheDEssai(Moi);
            couche.Capturer(Ici);

            couche.Changer(EtatDeTuile.Possedee(Ici, Moi), EtatDeTuile.Libre(ACote));
            Assert.That(couche.Rendus, Is.Empty);
            couche.Remplacer(Moi, (Ici, Moi));
            Assert.That(couche.Rendus, Is.Empty);
            couche.Capturer(Ici);
            Assert.That(couche.Rendus, Is.Empty);
            Assert.Throws<ArgumentOutOfRangeException>(() => couche.Capturer(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => couche.Changer(EtatDeTuile.Possedee(0, Moi)));

            Assert.That(couche.Capturee, Is.EqualTo(Ici));
        }

        // Les captures des autres joueurs arrivent sans cesse : elles ne coupent pas la mienne.
        [TestCase("8a1fb4662847fff", Description = "à deux pas, dans son paquet")]
        [TestCase("8a9b5dc4608ffff", Description = "dans un autre paquet")]
        public void Une_tuile_qui_n_est_pas_voisine_laisse_la_capture_aller_a_son_terme(string index)
        {
            var lointaine = Index(index);
            var couche = new CoucheDEssai(Moi, (Ici, Autre));
            couche.Capturer(Ici);
            var pendant = couche.Description().Where(DIci).ToList();
            Assert.That(pendant.Count, Is.EqualTo(2), "telle qu'elle était, et telle qu'elle devient");

            couche.Changer(EtatDeTuile.Possedee(lointaine, Autre));

            Assert.That(couche.Capturee, Is.EqualTo(Ici));
            Assert.That(couche.Description().Where(DIci), Is.EqualTo(pendant));
            couche.Terminer();
            Assert.That(couche.Description(), Is.EqualTo(new CoucheDEssai(Moi, (Ici, Moi), (lointaine, Autre)).Description()));
        }

        [Test]
        public void Capturer_ma_propre_tuile_ne_commence_rien()
        {
            var couche = new CoucheDEssai(Moi, (Ici, Moi));

            couche.Capturer(Ici);

            Assert.That(couche.Rendus, Is.Empty);
            Assert.That(couche.Capturee, Is.Null);
        }

        [Test]
        public void Sans_ma_couleur_la_tuile_capturee_n_en_a_pas()
        {
            var couche = new CoucheDEssai(null);

            couche.Capturer(Ici);
            couche.Terminer();

            Assert.That(couche[Ici].APrendre, Is.False);
            Assert.That(couche[Ici].ColorId, Is.Null);
        }

        [Test]
        public void Terminer_sans_capture_ne_fait_rien()
        {
            Assert.That(new Territoires().Terminer(), Is.Empty);
        }

        // ─── Les paquets ────────────────────────────────────────────────────────────────────────

        // Paquets et cellules parentes selon h3-py 4.5.1, le 30 décembre 2026 :
        // uv run --no-project --with h3==4.5.1 python -I -c "import h3; print(*(h3.cell_to_parent(v, 7) for t in
        // ['8a1fb4662b17fff', '8a1fb46622cffff', '8a9b5dc5596ffff'] for v in [t, *h3.grid_ring(t)]))"
        static readonly ulong PaquetSelonH3Py = Index("871fb4662ffffff");

        [TestCase("8a1fb4662b17fff", "871fb4662ffffff", Description = "au cœur d'un paquet")]
        [TestCase("8a1fb46622cffff", "871fb4644ffffff 871fb4662ffffff 871fb4663ffffff", Description = "au coin de trois paquets")]
        [TestCase("8a9b5dc5596ffff", "879b5dc46ffffff 879b5dc55ffffff", Description = "sur l'antiméridien")]
        public void Une_capture_reconstruit_son_paquet_et_ceux_de_ses_voisines(string tuile, string paquets)
        {
            var couche = new CoucheDEssai(Moi);

            couche.Changer(EtatDeTuile.Possedee(Index(tuile), Moi));

            Assert.That(couche.Rendus, Is.EquivalentTo(paquets.Split(' ').Select(Index)));
        }

        // Ses voisines sont libres et ne sont pas à prendre : rien ne les dessine.
        [Test]
        public void La_capture_d_un_autre_au_milieu_du_libre_ne_reconstruit_que_son_paquet()
        {
            var couche = new CoucheDEssai(Moi);

            couche.Changer(EtatDeTuile.Possedee(Index("8a1fb46622cffff"), Autre));

            Assert.That(couche.Rendus, Is.EquivalentTo(new[] { PaquetSelonH3Py }));
        }

        [Test]
        public void Un_paquet_inconnu_est_vide()
        {
            Assert.That(new Territoires().Paquet(PaquetSelonH3Py).Tuiles, Is.Empty);
        }

        // ─── La géométrie ───────────────────────────────────────────────────────────────────────

        // Mètres Mercator depuis le premier sommet, calculés le 30 décembre 2026 depuis les contours de h3-py 4.5.1, la
        // longitude ramenée à [0, 360[ :
        // uv run --no-project --with h3==4.5.1 python -I -c "import h3; from math import *; m = lambda p: (6378137 *
        // radians(p[1] % 360), 6378137 * asinh(tan(radians(p[0])))); [print(*(f'{round(m(p)[k] - m(b[0])[k], 3)}' for p in b
        // for k in (0, 1))) for b in map(h3.cell_to_boundary, ['8a1fb4662b17fff', '8a9b5dc5596ffff'])]"
        [TestCase("8a1fb4662b17fff", new[] { 0, 0, -100.433, -27.676, -121.546, -136.57, -42.227, -217.786, 58.204, -190.11, 79.318, -81.218 })]
        [TestCase("8a9b5dc5596ffff", new[] { 0, 0, 57.327, 54.583, 44.496, 129.651, -25.663, 150.136, -82.989, 95.554, -70.158, 20.486 })]
        public void Les_sommets_sont_en_metres_mercator_depuis_l_origine(string tuile, double[] attendus)
        {
            var couche = new CoucheDEssai(null, (Index(tuile), Autre));

            var sommets = couche[Index(tuile)].Sommets.SelectMany(sommet => new double[] { sommet.Est, sommet.Nord });

            Assert.That(sommets, Is.EqualTo(attendus).Within(0.001));
        }

        // L'origine d'un paquet et ses sommets ne valent qu'ensemble : ici, plusieurs paquets de plusieurs tuiles. La
        // projection est celle de la table ci-dessus, sans PointMercator.
        [TestCaseSource(typeof(LieuxDeTuiles), nameof(Tous))]
        public void Chaque_sommet_vu_du_centre_est_celui_de_la_grille_h3(ulong tuileDuCentre)
        {
            const double RadiansParDegre = Math.PI / 180;
            double Est(double longitude) => 6378137 * longitude * RadiansParDegre;
            double Nord(double latitude) => 6378137 * Math.Asinh(Math.Tan(latitude * RadiansParDegre));
            var centre = GrilleH3.Contour(tuileDuCentre)[0];
            var couche = new CoucheDEssai(Moi, Disque(tuileDuCentre, 15).Select(tuile => (tuile, (int?)Moi)).ToArray());

            var paquets = couche.Dessinees.GroupBy(tuile => couche.PaquetDe(tuile)).ToList();
            Assert.That(paquets.Count(paquet => paquet.Count() > 1), Is.GreaterThan(1));
            foreach (var paquet in paquets)
            {
                var decalage = paquet.Key.DepuisLeCentre(centre);
                foreach (var tuile in paquet.Key.Tuiles)
                {
                    var contour = GrilleH3.Contour(tuile.Tuile);
                    var vus = tuile.Sommets.SelectMany(sommet => new[] { decalage.Est + sommet.Est, decalage.Nord + sommet.Nord });
                    var attendus = contour.SelectMany(sommet => new[]
                    {
                        Est(Math.IEEERemainder(sommet.Longitude - centre.Longitude, 360)), Nord(sommet.Latitude) - Nord(centre.Latitude),
                    });
                    Assert.That(vus, Is.EqualTo(attendus).Within(0.01));
                }
            }
        }

        // Calculés comme les sommets, avec le plus court chemin en longitude.
        [TestCase(-16.5, 179.99, 1176.562)]
        [TestCase(-16.5, -179.99, -1049.828)]
        public void L_origine_se_voit_du_centre_par_le_plus_court_chemin(double latitude, double longitude, double est)
        {
            var couche = new CoucheDEssai(null, (SurLAntimeridien, Autre));

            var decalage = couche.PaquetDe(SurLAntimeridien).DepuisLeCentre(new PointDeCarte(latitude, longitude));

            Assert.That(decalage.Est, Is.EqualTo(est).Within(0.001));
            Assert.That(decalage.Nord, Is.EqualTo(-100.533).Within(0.001));
        }

        /// <summary>Ce que dessine une couche qui ne relit que les paquets que chaque entrée lui rend.</summary>
        sealed class CoucheDEssai
        {
            readonly Territoires territoires = new Territoires();
            readonly Dictionary<ulong, PaquetDeTuiles> paquets = new Dictionary<ulong, PaquetDeTuiles>();

            public CoucheDEssai(int? maCouleur, params (ulong Tuile, int? ColorId)[] ensemble) => Remplacer(maCouleur, ensemble);

            public int? MaCouleur => territoires.MaCouleur;

            /// <summary>Les paquets qu'a rendus la dernière entrée.</summary>
            public IReadOnlyCollection<ulong> Rendus { get; private set; }

            public ulong? Capturee => territoires.Capturee;

            public IEnumerable<ulong> Dessinees => Tuiles.Select(tuile => tuile.Tuile);

            public IEnumerable<ulong> APrendre => Tuiles.Where(tuile => tuile.APrendre).Select(tuile => tuile.Tuile);

            IEnumerable<TuileDessinee> Tuiles => paquets.Values.SelectMany(paquet => paquet.Tuiles);

            public TuileDessinee this[ulong index] => PaquetDe(index).Tuiles.Single(tuile => tuile.Tuile == index);

            public PaquetDeTuiles PaquetDe(ulong index) => paquets.Values.Single(paquet => paquet.Tuiles.Any(tuile => tuile.Tuile == index));

            public void Remplacer(int? maCouleur, params (ulong Tuile, int? ColorId)[] ensemble) =>
                Relire(territoires.Remplacer(maCouleur, ensemble.Select(tuile => EtatDeTuile.Possedee(tuile.Tuile, tuile.ColorId))));

            public void Changer(params EtatDeTuile[] changements) => Relire(territoires.Changer(changements));

            public void Capturer(ulong tuile) => Relire(territoires.Capturer(tuile));

            public void Terminer() => Relire(territoires.Terminer());

            void Relire(IReadOnlyCollection<ulong> rendus)
            {
                Rendus = rendus;
                foreach (var paquet in rendus)
                    paquets[paquet] = territoires.Paquet(paquet);
            }

            /// <summary>Le trait que porte une tuile du côté d'une voisine : le côté dont le milieu en est le plus
            /// près.</summary>
            public TraitDeTuile TraitVers(ulong tuile, ulong voisine)
            {
                var (contour, but) = (GrilleH3.Contour(tuile), GrilleH3.Contour(voisine));
                double Eloignement(int cote)
                {
                    var (debut, fin) = (contour[cote], contour[(cote + 1) % contour.Count]);
                    var nord = (debut.Latitude + fin.Latitude) / 2 - but.Average(sommet => sommet.Latitude);
                    var est = (debut.Longitude + fin.Longitude) / 2 - but.Average(sommet => sommet.Longitude);
                    return nord * nord + est * est;
                }
                return this[tuile].Traits[Enumerable.Range(0, contour.Count).OrderBy(Eloignement).First()];
            }

            /// <summary>Tout ce qui se dessine, une ligne par tuile.</summary>
            public IEnumerable<string> Description() => Decrire(Tuiles);

            /// <summary>Ce que dessine un paquet.</summary>
            public IEnumerable<string> Description(ulong paquet) =>
                Decrire(paquets.TryGetValue(paquet, out var rendu) ? rendu.Tuiles : Enumerable.Empty<TuileDessinee>());

            static IEnumerable<string> Decrire(IEnumerable<TuileDessinee> tuiles) => tuiles.OrderBy(tuile => tuile.Tuile)
                .Select(tuile => $"{tuile.Tuile:x} {tuile.APrendre} {tuile.ColorId} {string.Join(" ", tuile.Traits)}").ToList();
        }
    }
}
