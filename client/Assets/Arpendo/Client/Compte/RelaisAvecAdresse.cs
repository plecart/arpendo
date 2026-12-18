using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using UnityEngine;

namespace Arpendo.Client.Compte
{
    /// <summary>
    /// Un relais de session qui garde l'adresse du compte Google, pour les Paramètres (ADR backend-11,
    /// « Décision », point 2 ; story 31) : prise dans <see cref="SessionOuverte"/>, gardée dans les
    /// <c>PlayerPrefs</c>, le stockage privé du processus Unity, et effacée au <see cref="Fait"/> de la
    /// déconnexion et de la suppression du compte. Elle n'est jamais envoyée au serveur. Le jeton
    /// d'accès, lui, n'entre jamais dans les <c>PlayerPrefs</c> : ce relais ne l'écrit nulle part.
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
        public async Task<ReponseDuRelais> SeDeconnecter() => OublierSiFait(await relais.SeDeconnecter());

        /// <inheritdoc/>
        /// <remarks>Sur <see cref="Fait"/>, efface l'adresse.</remarks>
        public async Task<ReponseDuRelais> SupprimerCompte() => OublierSiFait(await relais.SupprimerCompte());

        ReponseDuRelais OublierSiFait(ReponseDuRelais reponse)
        {
            if (reponse is Fait)
                Garder(null);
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
