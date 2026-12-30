using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Arpendo.Client.Demarrage;
using Arpendo.Domaine.Compte;
using UnityEngine;

namespace Arpendo.Client.Compte
{
    /// <summary>
    /// Le relais de la session sur le téléphone (ADR backend-11, « Décision », point 3) : la façade
    /// <c>Pont</c> de <c>Pont.androidlib</c>, appelée par <c>AndroidJavaObject</c>, et ses réponses
    /// reçues par un <c>AndroidJavaProxy</c> de l'interface <c>Rappel</c>, un par appel. Les noms et
    /// les signatures viennent de <see cref="NomsDuPont"/>, que <c>contrats/pont.json</c> épingle :
    /// chaque appel passe ses arguments par <see cref="NomsDuPont.Methodes.Arguments"/>.
    /// </summary>
    /// <remarks>
    /// <para>Mince, et sur Android seulement : la lecture des rappels est au domaine
    /// (<see cref="ReponseDuRelais.DuRappel"/>), et le reste se vérifie sur le téléphone.</para>
    /// <para>Les rappels arrivent sur le fil principal d'Android : chaque réponse est ramenée sur le
    /// fil d'Unity, par le <see cref="SynchronizationContext"/> de la création, avant de terminer la
    /// tâche de son appel.</para>
    /// </remarks>
    public sealed class RelaisAndroid : IRelaisDeSession
    {
        readonly AndroidJavaObject pont;
        readonly SynchronizationContext filDUnity;
        readonly Configuration configuration;

        /// <summary>
        /// Crée la façade <c>Pont</c> sur l'activité d'Unity, qui porte la feuille de Credential
        /// Manager ; <c>Pont</c> se lie alors au service de <c>:capture</c>.
        /// </summary>
        /// <param name="configuration">La racine de l'api et le client Web que la connexion passe à
        /// <c>Pont</c>.</param>
        /// <exception cref="InvalidOperationException">Créé hors du fil d'Unity, sans contexte de
        /// synchronisation où ramener les réponses.</exception>
        public RelaisAndroid(Configuration configuration)
        {
            this.configuration = configuration;
            filDUnity = SynchronizationContext.Current
                ?? throw new InvalidOperationException("RelaisAndroid se crée sur le fil d'Unity, où ses réponses reviennent.");
            using var joueur = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activite = joueur.GetStatic<AndroidJavaObject>("currentActivity");
            pont = new AndroidJavaObject(
                NomsDuPont.Classes.Pont, NomsDuPont.Methodes.Arguments(NomsDuPont.Methodes.Constructeur, activite));
        }

        /// <inheritdoc/>
        public Task<ReponseDuRelais> SeConnecter() =>
            Appeler(NomsDuPont.Methodes.SeConnecter, configuration.ClientWeb, configuration.RacineApi);

        /// <inheritdoc/>
        public Task<ReponseDuRelais> JetonAcces(bool forcer) => Appeler(NomsDuPont.Methodes.JetonAcces, forcer);

        /// <inheritdoc/>
        public Task<ReponseDuRelais> SeDeconnecter() => Appeler(NomsDuPont.Methodes.SeDeconnecter);

        /// <inheritdoc/>
        public Task<ReponseDuRelais> SupprimerCompte() => Appeler(NomsDuPont.Methodes.SupprimerCompte);

        /// <summary>
        /// Le <c>versionCode</c> de l'application, que le C# porte en <c>X-Client-Build</c> sur ses
        /// requêtes, comme <c>:capture</c> sur les siennes.
        /// </summary>
        public long NumeroDeBuild() =>
            pont.Call<long>(NomsDuPont.Methodes.NumeroDeBuild, NomsDuPont.Methodes.Arguments(NomsDuPont.Methodes.NumeroDeBuild));

        /// <summary>Un retour haptique léger, si le joueur n'a pas coupé celui du téléphone.</summary>
        public void Vibrer() => pont.Call(NomsDuPont.Methodes.Vibrer, NomsDuPont.Methodes.Arguments(NomsDuPont.Methodes.Vibrer));

        // Appelle la méthode de Pont avec ses arguments, puis un rappel qui termine la tâche.
        Task<ReponseDuRelais> Appeler(string methode, params object[] arguments)
        {
            var reponse = new TaskCompletionSource<ReponseDuRelais>();
            var rappel = new Rappel(recue => filDUnity.Post(_ => reponse.TrySetResult(recue), null));
            pont.Call(methode, NomsDuPont.Methodes.Arguments(methode, arguments.Append(rappel).ToArray()));
            return reponse.Task;
        }

        // L'interface Rappel de Pont. Une méthode qui n'est pas un rappel — toString, que Java
        // appelle sur tout objet — passe au traitement d'AndroidJavaProxy.
        sealed class Rappel : AndroidJavaProxy
        {
            readonly Action<ReponseDuRelais> recevoir;

            public Rappel(Action<ReponseDuRelais> recevoir) : base(NomsDuPont.Classes.Rappel)
            {
                this.recevoir = recevoir;
            }

            public override AndroidJavaObject Invoke(string methodName, object[] args)
            {
                var reponse = ReponseDuRelais.DuRappel(methodName, args);
                if (reponse == null)
                    return base.Invoke(methodName, args);
                recevoir(reponse);
                return null;
            }
        }
    }
}
