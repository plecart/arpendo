using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using UnityEngine;

namespace Arpendo.Client
{
    /// <summary>
    /// La façade <c>Pont</c> de <c>Pont.androidlib</c>, une par processus, que partagent le relais de la session
    /// et la localisation : appelée par <c>AndroidJavaObject</c>, elle répond et prévient par des
    /// <c>AndroidJavaProxy</c>. Les noms et les signatures viennent de <see cref="NomsDuPont"/>, que
    /// <c>contrats/pont.json</c> épingle : chaque appel passe ses arguments par
    /// <see cref="NomsDuPont.Methodes.Arguments"/>.
    /// </summary>
    /// <remarks>
    /// Les rappels arrivent sur le fil principal d'Android : chacun est ramené sur le fil d'Unity, par le
    /// <see cref="SynchronizationContext"/> de la création, dans l'ordre. Application en arrière-plan, le fil
    /// d'Unity s'arrête : ils attendent son retour.
    /// </remarks>
    public sealed class FacadeDuPont
    {
        readonly AndroidJavaObject pont;
        readonly SynchronizationContext filDUnity;

        /// <summary>
        /// Crée la façade sur l'activité d'Unity, qui porte la feuille de Credential Manager ; <c>Pont</c> se
        /// lie alors au service de <c>:capture</c>. Sur Android seulement.
        /// </summary>
        /// <exception cref="InvalidOperationException">Créée hors du fil d'Unity, sans contexte de
        /// synchronisation où ramener les rappels.</exception>
        public FacadeDuPont()
        {
            filDUnity = SynchronizationContext.Current
                ?? throw new InvalidOperationException("FacadeDuPont se crée sur le fil d'Unity, où ses rappels reviennent.");
            using var joueur = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activite = joueur.GetStatic<AndroidJavaObject>("currentActivity");
            pont = new AndroidJavaObject(
                NomsDuPont.Classes.Pont, NomsDuPont.Methodes.Arguments(NomsDuPont.Methodes.Constructeur, activite));
        }

        /// <summary>
        /// Le <c>versionCode</c> de l'application, que le C# porte en <c>X-Client-Build</c> sur ses
        /// requêtes, comme <c>:capture</c> sur les siennes.
        /// </summary>
        public long NumeroDeBuild() =>
            pont.Call<long>(NomsDuPont.Methodes.NumeroDeBuild, NomsDuPont.Methodes.Arguments(NomsDuPont.Methodes.NumeroDeBuild));

        /// <summary>Appelle une méthode qui répond une fois.</summary>
        /// <param name="methode">L'une de <see cref="NomsDuPont.Methodes"/>.</param>
        /// <param name="arguments">Ses arguments, sans le rappel, le dernier de sa signature.</param>
        /// <returns>La réponse.</returns>
        public Task<ReponseDuRelais> Demander(string methode, params object[] arguments)
        {
            var reponse = new TaskCompletionSource<ReponseDuRelais>();
            Appeler(methode, arguments.Append(new Rappel(recue => filDUnity.Post(_ => reponse.TrySetResult(recue), null))).ToArray());
            return reponse.Task;
        }

        /// <summary>Reçoit, sans fin, les rappels de la capture, tels que Java les livre.</summary>
        /// <param name="recevoir">Reçoit, sur le fil d'Unity, le nom du rappel, l'un de
        /// <see cref="NomsDuPont.RappelsDeCapture"/>, et ses arguments.</param>
        public void AbonnerCapture(Action<string, object[]> recevoir) =>
            Appeler(NomsDuPont.Methodes.AbonnerCapture, new RappelDeCapture((nom, arguments) => filDUnity.Post(_ => recevoir(nom, arguments), null)));

        void Appeler(string methode, params object[] arguments) => pont.Call(methode, NomsDuPont.Methodes.Arguments(methode, arguments));

        // Les deux interfaces de Pont. Une méthode qui n'est pas un rappel — toString, que Java appelle sur tout
        // objet — passe au traitement d'AndroidJavaProxy.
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

        sealed class RappelDeCapture : AndroidJavaProxy
        {
            readonly Action<string, object[]> recevoir;

            public RappelDeCapture(Action<string, object[]> recevoir) : base(NomsDuPont.Classes.RappelDeCapture)
            {
                this.recevoir = recevoir;
            }

            public override AndroidJavaObject Invoke(string methodName, object[] args)
            {
                if (!NomsDuPont.RappelsDeCapture.Parametres.ContainsKey(methodName))
                    return base.Invoke(methodName, args);
                recevoir(methodName, args);
                return null;
            }
        }
    }
}
