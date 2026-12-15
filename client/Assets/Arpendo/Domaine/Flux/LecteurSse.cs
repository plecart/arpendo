using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Arpendo.Domaine.Flux
{
    /// <summary>
    /// Le lecteur du flux SSE (ADR client-05, prototype 1). Il reçoit les octets du flux en
    /// morceaux coupés n'importe où — au milieu d'une ligne, d'un caractère UTF-8 ou d'un CRLF — et
    /// rend les événements complets, selon l'interprétation d'un flux d'événements de la
    /// spécification WHATWG HTML (« Server-sent events », « Interpreting an event stream »). Pur,
    /// sans moteur ni réseau : le transport lui passe chaque morceau reçu, et un même lecteur sert
    /// les connexions successives, <see cref="Reinitialiser"/> entre deux.
    /// </summary>
    /// <remarks>
    /// <see cref="DernierId"/> ne suit un champ <c>id</c> qu'à la ligne vide qui termine son
    /// événement : l'id d'un événement que la coupure laisse incomplet n'est pas retenu, et la
    /// reconnexion le redemande.
    /// </remarks>
    public sealed class LecteurSse
    {
        const byte Cr = (byte)'\r';
        const byte Lf = (byte)'\n';
        const char Bom = '\uFEFF';
        const string TypeParDefaut = "message";

        // La ligne en cours, en octets, puis l'événement en cours : ses données, son type et l'id
        // qu'il portera, les trois tampons de la spécification.
        // ponytail: ligne et données sans borne, le flux venant du serveur du jeu ; à borner si un
        // flux tiers entre.
        readonly MemoryStream ligne = new MemoryStream();
        readonly StringBuilder donnees = new StringBuilder();
        string type;
        string id;
        bool crEnAttente;
        bool enTeteDuFlux;

        /// <summary>Un lecteur prêt pour une première connexion.</summary>
        /// <param name="dernierId">
        /// L'id que rendait <see cref="DernierId"/> à la connexion précédente, pour une reprise ;
        /// <c>null</c> si aucune.
        /// </param>
        public LecteurSse(string dernierId = null)
        {
            DernierId = dernierId;
            Reinitialiser();
        }

        /// <summary>
        /// Le dernier id du flux, à renvoyer en <c>Last-Event-ID</c> à la reconnexion : celui du
        /// dernier champ <c>id</c> d'un événement terminé — même sans données, même vide —, celui
        /// donné au constructeur sinon. Un id qui contient U+0000 est ignoré.
        /// </summary>
        public string DernierId { get; private set; }

        /// <summary>
        /// Lit un morceau du flux et rend les événements qu'il termine. Une ligne, un caractère ou
        /// un CRLF coupés à la fin du morceau attendent la suite au morceau suivant.
        /// </summary>
        /// <param name="octets">
        /// Le tampon reçu. Le lecteur n'en garde rien : le transport peut le réutiliser.
        /// </param>
        /// <param name="longueur">
        /// Le nombre d'octets à lire au début de <paramref name="octets"/>, au plus sa taille ; les
        /// octets suivants sont ignorés.
        /// </param>
        /// <param name="battement">
        /// Vrai si une ligne de commentaire au moins — le battement de cœur du serveur — s'est
        /// terminée dans ce morceau.
        /// </param>
        /// <returns>Les événements terminés dans ce morceau, dans l'ordre du flux ; vide si aucun.</returns>
        public IReadOnlyList<EvenementSse> Lire(byte[] octets, int longueur, out bool battement)
        {
            var evenements = new List<EvenementSse>();
            battement = false;
            for (var i = 0; i < longueur; i++)
            {
                var octet = octets[i];
                var finDeCrlf = crEnAttente && octet == Lf;
                crEnAttente = octet == Cr;
                if (finDeCrlf)
                {
                    continue;
                }

                if (octet == Cr || octet == Lf)
                {
                    battement |= TerminerLaLigne(evenements);
                }
                else
                {
                    ligne.WriteByte(octet);
                }
            }

            return evenements;
        }

        /// <summary>
        /// Prépare une nouvelle connexion : la ligne et l'événement partiels de la précédente sont
        /// jetés, un CR qui la terminait n'attend plus son LF, et le BOM est de nouveau retiré en
        /// tête du flux. <see cref="DernierId"/> est gardé.
        /// </summary>
        public void Reinitialiser()
        {
            ligne.SetLength(0);
            donnees.Clear();
            type = "";
            id = DernierId;
            crEnAttente = false;
            enTeteDuFlux = true;
        }

        // Interprète la ligne terminée : vide, elle envoie l'événement ; « : » en tête, c'est un
        // commentaire ; sinon un champ, avant le premier « : », et sa valeur après lui, sans
        // l'espace qui la suit. Rend vrai pour un commentaire.
        bool TerminerLaLigne(List<EvenementSse> evenements)
        {
            var texte = DecoderLaLigne();
            if (texte.Length == 0)
            {
                Envoyer(evenements);
                return false;
            }

            var deuxPoints = texte.IndexOf(':');
            if (deuxPoints == 0)
            {
                return true;
            }

            if (deuxPoints < 0)
            {
                Appliquer(texte, "");
            }
            else
            {
                var champ = texte.Substring(0, deuxPoints);
                var valeur = texte.Substring(deuxPoints + 1);
                Appliquer(champ, valeur.StartsWith(' ') ? valeur.Substring(1) : valeur);
            }

            return false;
        }

        // Décode la ligne entière, où un caractère coupé entre deux morceaux s'est recollé, et vide
        // le tampon. Le BOM n'est retiré qu'en tête du flux.
        string DecoderLaLigne()
        {
            var texte = Encoding.UTF8.GetString(ligne.GetBuffer(), 0, (int)ligne.Length);
            ligne.SetLength(0);
            if (enTeteDuFlux && texte.StartsWith(Bom))
            {
                texte = texte.Substring(1);
            }

            enTeteDuFlux = false;
            return texte;
        }

        // Le champ retry et les champs inconnus sont ignorés.
        void Appliquer(string champ, string valeur)
        {
            switch (champ)
            {
                case "event":
                    type = valeur;
                    break;
                case "data":
                    donnees.Append(valeur).Append('\n');
                    break;
                case "id" when !valeur.Contains('\0'):
                    id = valeur;
                    break;
            }
        }

        // La ligne vide : le flux retient l'id, puis l'événement part s'il a des données, sans le
        // « \n » de sa dernière ligne data. Le type ne vaut que pour cet événement.
        void Envoyer(List<EvenementSse> evenements)
        {
            DernierId = id;
            if (donnees.Length > 0)
            {
                donnees.Length--;
                evenements.Add(new EvenementSse(
                    DernierId, type.Length == 0 ? TypeParDefaut : type, donnees.ToString()));
                donnees.Clear();
            }

            type = "";
        }
    }
}
