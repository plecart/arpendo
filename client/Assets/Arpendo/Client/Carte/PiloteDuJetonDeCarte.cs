using System;
using System.Threading.Tasks;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Compte;
using UnityEngine;

namespace Arpendo.Client.Carte
{
    /// <summary>
    /// Le cycle de vie d'un <see cref="JetonDeCarte"/> (ADR client-02, décision 4.2) : l'heure à chaque
    /// image, ses échecs au journal, et la carte ouverte au premier jeton. Rien de particulier au retour
    /// au premier plan : l'image suivante redemande un jeton expiré.
    /// </summary>
    public sealed class PiloteDuJetonDeCarte : MonoBehaviour
    {
        const string Contexte = "jeton de carte";

        JetonDeCarte jeton;
        Action premierJeton;
        IssueAuthentifiee dernierEchec;

        /// <summary>Confie le jeton à piloter, juste après l'ajout du composant.</summary>
        /// <param name="jeton">Le jeton, avant sa première demande.</param>
        /// <param name="premierJeton">Appelé une seule fois, à l'image où un jeton est courant.</param>
        public void Piloter(JetonDeCarte jeton, Action premierJeton)
        {
            this.jeton = jeton;
            this.premierJeton = premierJeton;
        }

        void Update() => Tic(DateTimeOffset.UtcNow);

        /// <summary>Une image, à une heure donnée.</summary>
        /// <param name="maintenant">L'heure du téléphone.</param>
        public void Tic(DateTimeOffset maintenant)
        {
            if (jeton == null)
                return;
            Observer(jeton.Tic(maintenant));
            ConsignerLEchec();
            if (premierJeton == null || jeton.Courant(maintenant) == null)
                return;
            var ouvrir = premierJeton;
            premierJeton = null;
            ouvrir();
        }

        static async void Observer(Task demande)
        {
            try
            {
                await demande;
            }
            catch (Exception exception)
            {
                Journal.Consigner(Contexte, exception);
            }
        }

        // Chaque demande rend sa propre issue : la même référence est le même échec.
        void ConsignerLEchec()
        {
            var echec = jeton.DernierEchec;
            if (echec == dernierEchec)
                return;
            dernierEchec = echec;
            if (echec != null)
                Debug.LogWarning($"{Contexte} : {echec.SansJeton?.ToString() ?? echec.Echange.Issue.ToString()}");
        }
    }
}
