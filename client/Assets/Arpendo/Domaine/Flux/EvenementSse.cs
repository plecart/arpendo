namespace Arpendo.Domaine.Flux
{
    /// <summary>
    /// Un événement complet du flux SSE, tel que <see cref="LecteurSse"/> le rend à la ligne vide
    /// qui le termine.
    /// </summary>
    public sealed class EvenementSse
    {
        /// <summary>Un événement, tel que le lecteur l'a assemblé.</summary>
        /// <param name="id">Le dernier id du flux au moment de l'envoi, ou <c>null</c> si aucun.</param>
        /// <param name="type">Le type de l'événement.</param>
        /// <param name="donnees">Ses données.</param>
        public EvenementSse(string id, string type, string donnees)
        {
            Id = id;
            Type = type;
            Donnees = donnees;
        }

        /// <summary>
        /// Le dernier id du flux au moment de l'envoi, celui de l'événement ou d'un précédent, ou
        /// celui que le lecteur a reçu d'une connexion précédente ; <c>null</c> si aucun, vide si le
        /// dernier champ <c>id</c> l'était.
        /// </summary>
        public string Id { get; }

        /// <summary>La valeur du champ <c>event</c>, ou <c>message</c> s'il est absent ou vide.</summary>
        public string Type { get; }

        /// <summary>
        /// Les valeurs des champs <c>data</c> de l'événement, jointes par <c>\n</c> ; vides pour un
        /// champ <c>data</c> sans valeur.
        /// </summary>
        public string Donnees { get; }
    }
}
