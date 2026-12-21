using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Arpendo.Domaine.Demarrage
{
    /// <summary>L'écran sur lequel la séquence de démarrage s'arrête (spec UX §2.1).</summary>
    public enum EcranDeDemarrage
    {
        /// <summary>
        /// L'écran bloquant « Mise à jour nécessaire », au calque z 500, sans retour (spec UX
        /// §11.2).
        /// </summary>
        MiseAJour,

        /// <summary>
        /// L'écran d'attente, « Le serveur ne répond pas. » et « Réessayer » sous le bloc de marque
        /// (spec UX §2.1).
        /// </summary>
        ServeurInjoignable,
    }

    /// <summary>L'arrêt d'une étape de la séquence de démarrage : l'écran où elle mène.</summary>
    public sealed class ArretDuDemarrage
    {
        ArretDuDemarrage(EcranDeDemarrage ecran)
        {
            Ecran = ecran;
        }

        /// <summary>L'arrêt sur l'écran de mise à jour : il ne se quitte pas.</summary>
        public static readonly ArretDuDemarrage MiseAJour = new ArretDuDemarrage(EcranDeDemarrage.MiseAJour);

        /// <summary>L'arrêt sur le serveur injoignable : « Réessayer » relance la séquence.</summary>
        public static readonly ArretDuDemarrage ServeurInjoignable = new ArretDuDemarrage(EcranDeDemarrage.ServeurInjoignable);

        /// <summary>L'écran où mène l'arrêt.</summary>
        public EcranDeDemarrage Ecran { get; }
    }

    /// <summary>Une étape de la séquence de démarrage (spec UX §2.1).</summary>
    public interface IEtapeDeDemarrage
    {
        /// <summary>Mène l'étape, sous l'écran d'attente.</summary>
        /// <returns><c>null</c> si elle passe à l'étape suivante, son arrêt sinon.</returns>
        Task<ArretDuDemarrage> Executer();
    }

    /// <summary>
    /// La séquence de démarrage (cadrage §8.3 ; spec UX §2.1) : une table d'étapes, menées dans
    /// l'ordre jusqu'à la première qui s'arrête. Ajouter une étape, c'est ajouter une ligne à la
    /// table, sans toucher aux étapes déjà écrites.
    /// </summary>
    public sealed class SequenceDeDemarrage
    {
        readonly IReadOnlyList<IEtapeDeDemarrage> etapes;
        Task<ArretDuDemarrage> deroule;

        /// <summary>Une séquence.</summary>
        /// <param name="etapes">Ses étapes, dans l'ordre.</param>
        public SequenceDeDemarrage(params IEtapeDeDemarrage[] etapes)
        {
            this.etapes = Array.AsReadOnly(etapes);
        }

        /// <summary>
        /// Déroule la séquence depuis sa première étape : au lancement, puis à chaque « Réessayer ».
        /// Suit la règle de <see cref="ControleDeVersion.Reessayer"/>, étendue à la séquence :
        /// pendant un déroulé, un second appel rend le même, sans en lancer un second ; après
        /// l'arrêt sur la mise à jour requise, il rend cet arrêt, sans rien relancer.
        /// </summary>
        /// <returns><c>null</c> si toutes les étapes sont passées — la séquence est terminée —,
        /// l'arrêt de la première qui s'arrête sinon. Les continuations reprennent sur le contexte
        /// de l'appelant.</returns>
        public Task<ArretDuDemarrage> Derouler()
        {
            var enCours = deroule != null && !deroule.IsCompleted;
            var bloque = deroule?.Status == TaskStatus.RanToCompletion && deroule.Result == ArretDuDemarrage.MiseAJour;
            if (!enCours && !bloque)
                deroule = Etapes();
            return deroule;
        }

        async Task<ArretDuDemarrage> Etapes()
        {
            foreach (var etape in etapes)
            {
                var arret = await etape.Executer();
                if (arret != null)
                    return arret;
            }
            return null;
        }
    }
}
