using System;
using System.Threading.Tasks;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Reseau;
using UnityEngine;

namespace Arpendo.Client.Carte
{
    /// <summary>
    /// Le cycle de vie d'un <see cref="JetonDeCarte"/> (ADR client-02, décision 4.2) : l'heure à chaque
    /// image, ses échecs au journal, la carte ouverte au premier jeton, et ce que dit le bandeau : pourquoi elle
    /// tarde, puis que Mapbox refuse ses tuiles. Rien de particulier au retour au premier plan : l'image
    /// suivante redemande un jeton expiré.
    /// </summary>
    public sealed class PiloteDuJetonDeCarte : MonoBehaviour
    {
        const string Contexte = "jeton de carte";

        JetonDeCarte jeton;
        AccesAuxTuiles acces;
        Reprises reprises;
        Action<ConditionDuBandeau?> signaler;
        Action premierJeton;
        IssueAuthentifiee dernierEchec;
        ConditionDuBandeau? derniereCondition;

        /// <summary>Confie le jeton à piloter, juste après l'ajout du composant.</summary>
        /// <param name="jeton">Le jeton, avant sa première demande.</param>
        /// <param name="acces">L'accès aux tuiles avec ce jeton : un refus de Mapbox s'y voit.</param>
        /// <param name="reprises">Les reprises du processus : le réseau absent s'y voit.</param>
        /// <param name="signaler">Appelé chaque fois que change la condition du bandeau
        /// (<see cref="BandeauDeLaCarte"/>), avant comme après l'ouverture de la carte.</param>
        /// <param name="premierJeton">Appelé une seule fois, à l'image où un jeton est courant.</param>
        public void Piloter(JetonDeCarte jeton, AccesAuxTuiles acces, Reprises reprises, Action<ConditionDuBandeau?> signaler, Action premierJeton)
        {
            this.jeton = jeton;
            this.acces = acces;
            this.reprises = reprises;
            this.signaler = signaler;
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
            if (premierJeton != null && jeton.Courant(maintenant) != null)
            {
                var ouvrir = premierJeton;
                premierJeton = null;
                ouvrir();
            }
            SignalerLaCondition();
        }

        // Relue à chaque image, comme l'échec : la fin d'une demande n'a pas d'autre signal.
        void SignalerLaCondition()
        {
            var carteOuverte = premierJeton == null;
            var condition = carteOuverte
                ? BandeauDeLaCarte.ConditionCarteOuverte(acces.EnRefus)
                : BandeauDeLaCarte.Condition(reprises.ReseauAbsent, jeton.DemandeEnException, jeton.DernierEchec);
            if (condition == derniereCondition)
                return;
            derniereCondition = condition;
            signaler(condition);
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
