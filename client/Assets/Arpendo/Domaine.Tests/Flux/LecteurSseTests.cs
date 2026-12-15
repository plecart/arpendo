using System.Collections.Generic;
using System.Linq;
using System.Text;
using Arpendo.Domaine.Flux;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Flux
{
    /// <summary>
    /// Le lecteur SSE du domaine. Chaque cas de la table est rejoué sous plusieurs découpages du
    /// même flux — en un morceau, octet par octet, puis coupé en deux à chaque position — et doit
    /// rendre la même chose sous tous : c'est ce qui couvre la coupure au milieu d'une ligne, d'un
    /// caractère UTF-8 ou d'un CRLF (ADR client-05, prototype 1). Ce fichier tourne par
    /// <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de NUnit 3.5 (ADR
    /// client-03, décision 2).
    /// </summary>
    public class LecteurSseTests
    {
        static IEnumerable<TestCaseData> Table()
        {
            yield return Cas("L_exemple_en_LF_rend_un_evenement_de_deux_lignes_de_donnees",
                "id: 7\ndata: a\ndata: b\n\n", "7", false, ("7", "message", "a\nb"));
            yield return Cas("Le_meme_flux_en_CRLF_rend_le_meme_evenement",
                "id: 7\r\ndata: a\r\ndata: b\r\n\r\n", "7", false, ("7", "message", "a\nb"));
            yield return Cas("Le_meme_flux_en_CR_seul_rend_le_meme_evenement",
                "id: 7\rdata: a\rdata: b\r\r", "7", false, ("7", "message", "a\nb"));
            yield return Cas("Les_trois_fins_de_ligne_se_melent_dans_un_flux",
                "data: a\rdata: b\r\ndata: c\n\r", null, false, (null, "message", "a\nb\nc"));
            yield return Cas("Les_caracteres_de_deux_trois_et_quatre_octets_se_recollent",
                "data: é€😀\n\n", null, false, (null, "message", "é€😀"));
            yield return Cas("Un_octet_invalide_devient_le_caractere_de_remplacement",
                Utf8("data: ").Concat(new byte[] { 0xFF }).Concat(Utf8("\n\n")).ToArray(), null, false,
                (null, "message", "\uFFFD"));
            yield return Cas("Un_commentaire_signale_un_battement_sans_evenement",
                ": battement\n\n", null, true);
            yield return Cas("Un_commentaire_au_milieu_d_un_evenement_ne_l_interrompt_pas",
                "data: a\n:\ndata: b\n\n", null, true, (null, "message", "a\nb"));
            yield return Cas("Un_id_sans_donnees_met_a_jour_le_dernier_id",
                "id: 7\n\n", "7", false);
            yield return Cas("Un_evenement_sans_id_porte_le_dernier_id",
                "id: 7\n\ndata: a\n\n", "7", false, ("7", "message", "a"));
            yield return Cas("Un_id_vide_vide_le_dernier_id",
                "id: 7\n\nid:\ndata: a\n\n", "", false, ("", "message", "a"));
            yield return Cas("Un_id_qui_contient_le_caractere_nul_est_ignore",
                "id: 7\n\nid: a\0b\ndata: a\n\n", "7", false, ("7", "message", "a"));
            yield return Cas("Un_id_apres_les_donnees_vaut_pour_le_meme_evenement",
                "data: a\nid: 5\n\n", "5", false, ("5", "message", "a"));
            yield return Cas("Un_evenement_incomplet_en_fin_de_flux_n_est_pas_rendu_ni_son_id_retenu",
                "id: 1\ndata: a\n\nid: 2\ndata: b\n", "1", false, ("1", "message", "a"));
            yield return Cas("Le_champ_event_donne_son_type_au_seul_evenement_qu_il_precede",
                "event: partie\ndata: a\n\ndata: b\n\n", null, false,
                (null, "partie", "a"), (null, "message", "b"));
            yield return Cas("Un_type_sans_donnees_se_perd_a_la_ligne_vide",
                "event: partie\n\ndata: a\n\n", null, false, (null, "message", "a"));
            yield return Cas("Un_champ_event_vide_donne_le_type_message",
                "event:\ndata: a\n\n", null, false, (null, "message", "a"));
            yield return Cas("Un_champ_data_vide_rend_un_evenement_de_donnees_vides",
                "data:\n\n", null, false, (null, "message", ""));
            yield return Cas("Une_ligne_data_sans_deux_points_rend_des_donnees_vides",
                "data\n\n", null, false, (null, "message", ""));
            yield return Cas("Une_ligne_vide_seule_ne_rend_rien",
                "\n", null, false);
            yield return Cas("Seul_le_dernier_saut_de_ligne_des_donnees_est_retire",
                "data: a\ndata:\n\n", null, false, (null, "message", "a\n"));
            yield return Cas("Une_valeur_sans_espace_est_prise_entiere",
                "data:x\n\n", null, false, (null, "message", "x"));
            yield return Cas("Un_seul_espace_initial_est_retire",
                "data:  x\n\n", null, false, (null, "message", " x"));
            yield return Cas("Une_tabulation_initiale_est_gardee",
                "data:\tx\n\n", null, false, (null, "message", "\tx"));
            yield return Cas("Seul_le_premier_deux_points_separe_le_champ_de_sa_valeur",
                "data: a: b\n\n", null, false, (null, "message", "a: b"));
            yield return Cas("Les_champs_retry_et_inconnus_sont_ignores",
                "retry: 5000\ndata: a\ninconnu: b\n\n", null, false, (null, "message", "a"));
            yield return Cas("Le_BOM_en_tete_du_flux_est_retire",
                "\uFEFFdata: a\n\n", null, false, (null, "message", "a"));
            yield return Cas("Un_seul_BOM_est_retire_en_tete_du_flux",
                "\uFEFF\uFEFFdata: a\n\n", null, false);
            yield return Cas("Un_BOM_apres_la_premiere_ligne_n_est_pas_retire",
                "\n\uFEFFdata: a\n\n", null, false);
            yield return Cas("Une_ligne_d_espaces_n_est_pas_une_ligne_vide",
                "data: a\n \ndata: b\n\n", null, false, (null, "message", "a\nb"));
            yield return Cas("Le_nom_du_champ_se_compare_exactement",
                "Data: a\ndata : b\n data: c\ndata: d\n\n", null, false, (null, "message", "d"));
        }

        [TestCaseSource(nameof(Table))]
        public void Le_flux_rend_la_meme_chose_sous_tout_decoupage(
            byte[] flux, (string, string, string)[] evenements, string dernierId, bool battement)
        {
            foreach (var (decoupage, morceaux) in Decoupages(flux))
            {
                var lecteur = new LecteurSse();
                var lus = morceaux.Select(morceau => Lire(lecteur, morceau)).ToList();

                Assert.That(lus.SelectMany(lu => lu.Evenements), Is.EqualTo(evenements), decoupage);
                Assert.That(lecteur.DernierId, Is.EqualTo(dernierId), decoupage);
                Assert.That(lus.Any(lu => lu.Battement), Is.EqualTo(battement), decoupage);
            }
        }

        [Test]
        public void Le_dernier_id_donne_au_constructeur_est_porte_par_un_evenement_sans_id()
        {
            var lecteur = new LecteurSse("41");

            Assert.That(lecteur.DernierId, Is.EqualTo("41"));
            Assert.That(Lire(lecteur, "data: a\n\n").Evenements,
                Is.EqualTo(Attendus(("41", "message", "a"))));
        }

        [Test]
        public void Reinitialiser_jette_la_ligne_et_l_evenement_partiels_et_garde_le_dernier_id()
        {
            var lecteur = new LecteurSse();
            Lire(lecteur, "id: 1\ndata: a\n\nid: 2\nevent: partie\ndata: b\ndata: c");

            lecteur.Reinitialiser();

            Assert.That(lecteur.DernierId, Is.EqualTo("1"));
            Assert.That(Lire(lecteur, "data: d\n\n").Evenements,
                Is.EqualTo(Attendus(("1", "message", "d"))));
        }

        [Test]
        public void Reinitialiser_retire_de_nouveau_le_BOM_en_tete_du_flux_suivant()
        {
            var lecteur = new LecteurSse();
            Lire(lecteur, "\uFEFFdata: a\n\n");

            lecteur.Reinitialiser();

            Assert.That(Lire(lecteur, "\uFEFFdata: b\n\n").Evenements,
                Is.EqualTo(Attendus((null, "message", "b"))));
        }

        // Le CR qui terminait le flux précédent n'absorbe pas le LF qui ouvre le suivant : ce LF y
        // termine une ligne vide, et le BOM qui suit n'est donc plus en tête du flux.
        [Test]
        public void Reinitialiser_oublie_le_CR_qui_terminait_le_flux_precedent()
        {
            var lecteur = new LecteurSse();
            Lire(lecteur, "data: a\r");

            lecteur.Reinitialiser();

            Assert.That(Lire(lecteur, "\n\uFEFFdata: b\n\n").Evenements, Is.Empty);
        }

        [Test]
        public void Le_battement_est_signale_par_le_morceau_qui_termine_le_commentaire()
        {
            var lecteur = new LecteurSse();

            Assert.That(Lire(lecteur, ": batte").Battement, Is.False);
            Assert.That(Lire(lecteur, "ment\r").Battement, Is.True);
            Assert.That(Lire(lecteur, "\ndata: a\n").Battement, Is.False);
        }

        // Le tampon de DownloadHandlerScript est réutilisé d'un morceau à l'autre : au-delà de la
        // longueur, il garde des octets déjà lus.
        [Test]
        public void Les_octets_au_dela_de_la_longueur_sont_ignores()
        {
            var lecteur = new LecteurSse();
            var tampon = Utf8("data: a\n\ndata: b\n\n");
            var suivant = Utf8("data: c\n\n");

            var lus = lecteur.Lire(tampon, Utf8("data: a\n\n").Length, out _);
            var lusEnSuite = lecteur.Lire(suivant, suivant.Length, out _);

            Assert.That(Projeter(lus), Is.EqualTo(Attendus((null, "message", "a"))));
            Assert.That(Projeter(lusEnSuite), Is.EqualTo(Attendus((null, "message", "c"))));
        }

        // Un cas de la table, nommé par le comportement qu'il épingle : le flux, le DernierId attendu
        // à la fin, si un battement doit être signalé, puis les événements attendus (id, type,
        // données).
        static TestCaseData Cas(string nom, string flux, string dernierId, bool battement,
            params (string, string, string)[] evenements) =>
            Cas(nom, Utf8(flux), dernierId, battement, evenements);

        static TestCaseData Cas(string nom, byte[] flux, string dernierId, bool battement,
            params (string, string, string)[] evenements) =>
            new TestCaseData(flux, evenements, dernierId, battement).SetName(nom);

        // Les découpages d'un flux, chacun nommé : en un morceau, octet par octet, puis coupé en deux
        // à chaque position, bords compris — un morceau vide, un CRLF ou un caractère UTF-8 séparé.
        static IEnumerable<(string, byte[][])> Decoupages(byte[] flux)
        {
            yield return ("en un morceau", new[] { flux });
            yield return ("octet par octet", flux.Select(octet => new[] { octet }).ToArray());
            for (var coupure = 0; coupure <= flux.Length; coupure++)
            {
                yield return ($"coupé à l'octet {coupure}",
                    new[] { flux.Take(coupure).ToArray(), flux.Skip(coupure).ToArray() });
            }
        }

        static (List<(string, string, string)> Evenements, bool Battement) Lire(
            LecteurSse lecteur, string morceau) => Lire(lecteur, Utf8(morceau));

        static (List<(string, string, string)> Evenements, bool Battement) Lire(
            LecteurSse lecteur, byte[] morceau)
        {
            var evenements = lecteur.Lire(morceau, morceau.Length, out var battement);
            return (Projeter(evenements), battement);
        }

        static List<(string, string, string)> Projeter(IEnumerable<EvenementSse> evenements) =>
            evenements.Select(evenement => (evenement.Id, evenement.Type, evenement.Donnees)).ToList();

        // Les événements attendus, en tableau typé : un id null s'y écrit sans conversion.
        static (string, string, string)[] Attendus(params (string, string, string)[] evenements) =>
            evenements;

        static byte[] Utf8(string texte) => Encoding.UTF8.GetBytes(texte);
    }
}
