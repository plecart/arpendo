using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using UnityEngine;

namespace Arpendo.Client.Compte
{
    /// <summary>
    /// Un relais de session qui garde l'adresse du compte Google, pour les Paramètres (ADR backend-11,
    /// « Décision », point 2 ; story 31) : prise dans <see cref="SessionOuverte"/>, gardée dans les
    /// <c>PlayerPrefs</c>, le stockage privé du processus Unity, et effacée par la déconnexion et la
    /// suppression du compte, une fois faites. Le C# ne l'envoie à aucun serveur ; le jeton de Google la porte
    /// jusqu'à l'api, qui ne la garde pas (issue #155, décision 16). Le jeton d'accès, lui, n'entre jamais dans
    /// les <c>PlayerPrefs</c> : ce relais ne l'écrit nulle part.
    /// </summary>
    /// <remarks>Les appels passent au relais qu'il enveloppe, et leurs réponses reviennent telles
    /// quelles.</remarks>
    public sealed class RelaisAvecAdresse : IRelaisDeSession
    {
        const string CleDeLAdresse = "compte.adresse_google";

        readonly IRelaisDeSession relais;

        /// <summary>Enveloppe un relais.</summary>
        /// <param name="relais">Le relais de la session : <see cref="RelaisAndroid"/> sur le
        /// téléphone.</param>
        public RelaisAvecAdresse(IRelaisDeSession relais)
        {
            this.relais = relais;
        }

        /// <summary>
        /// L'adresse de la dernière session ouverte, ou <c>null</c> : aucune connexion depuis
        /// l'installation, la dernière déconnexion ou suppression, ou une session ouverte sans adresse.
        /// </summary>
        public string Adresse => PlayerPrefs.HasKey(CleDeLAdresse) ? PlayerPrefs.GetString(CleDeLAdresse) : null;

        /// <inheritdoc/>
        /// <remarks>Sur <see cref="SessionOuverte"/>, garde son adresse, ou efface la précédente si
        /// elle n'en porte pas.</remarks>
        public async Task<ReponseDuRelais> SeConnecter()
        {
            var reponse = await relais.SeConnecter();
            if (reponse is SessionOuverte session)
                Garder(session.Adresse);
            return reponse;
        }

        /// <inheritdoc/>
        public Task<ReponseDuRelais> JetonAcces(bool forcer) => relais.JetonAcces(forcer);

        /// <inheritdoc/>
        /// <remarks>Sur <see cref="Fait"/>, efface l'adresse.</remarks>
        public async Task<ReponseDuRelais> SeDeconnecter()
        {
            var reponse = await relais.SeDeconnecter();
            if (reponse is Fait)
                Garder(null);
            return reponse;
        }

        /// <inheritdoc/>
        /// <remarks>Le compte supprimé (<see cref="LectureDeLaSuppression.EstFaite"/>), efface l'adresse. Si le
        /// serveur ne connaissait plus la session, le relais n'a pas tout effacé : une déconnexion le fait, et sa
        /// réponse ne change pas celle de la suppression (issue #191, décision 3).</remarks>
        public async Task<ReponseDuRelais> SupprimerCompte()
        {
            var reponse = await relais.SupprimerCompte();
            if (!LectureDeLaSuppression.EstFaite(reponse))
                return reponse;
            Garder(null);
            if (!(reponse is Fait))
                await relais.SeDeconnecter();
            return reponse;
        }

        // Écrit tout de suite : Unity n'écrit les PlayerPrefs de lui-même qu'à OnApplicationQuit (doc
        // Unity 6000.3, PlayerPrefs.Save), et une application tuée n'y passe pas.
        static void Garder(string adresse)
        {
            if (adresse == null)
                PlayerPrefs.DeleteKey(CleDeLAdresse);
            else
                PlayerPrefs.SetString(CleDeLAdresse, adresse);
            PlayerPrefs.Save();
        }
    }
}
