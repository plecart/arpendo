using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Arpendo.Client
{
    /// <summary>Ce que le client écrit au journal d'une exception.</summary>
    static class Journal
    {
        /// <summary>
        /// Consigne <paramref name="exception"/> par sa classe seule : son message peut porter une adresse
        /// ou un jeton (ADR backend-11, « Décision », point 2).
        /// </summary>
        /// <param name="contexte">Ce qui l'a levée.</param>
        /// <param name="exception">L'exception.</param>
        public static void Consigner(string contexte, Exception exception) => Debug.LogError($"{contexte} : {exception.GetType().Name}");

        /// <summary>Attend une tâche que personne d'autre n'attend, et consigne son exception.</summary>
        /// <param name="contexte">Ce qui l'a lancée.</param>
        /// <param name="tache">La tâche.</param>
        public static async void Suivre(string contexte, Task tache)
        {
            try
            {
                await tache;
            }
            catch (Exception exception)
            {
                Consigner(contexte, exception);
            }
        }
    }
}
