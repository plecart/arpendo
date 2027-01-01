using System;
using UnityEngine;
using UnityEngine.Android;

namespace Arpendo.Client.Interface
{
    /// <summary>Ce que l'application ouvre hors d'elle par une intention Android, par JNI. Sur Android seulement, sauf
    /// <see cref="AdresseDuCourriel"/>.</summary>
    public static class SortiesDAndroid
    {
        // Settings.ACTION_APPLICATION_DETAILS_SETTINGS et Intent.ACTION_SENDTO (sources d'Android, API 36).
        const string ReglagesDeLApplication = "android.settings.APPLICATION_DETAILS_SETTINGS", EcrireA = "android.intent.action.SENDTO";

        // Le texte de l'exception Java, qui commence par sa classe, est le message de celle d'Unity
        // (AndroidJNISafe.CheckException).
        const string SansApplication = "android.content.ActivityNotFoundException";

        /// <summary>Ouvre les réglages Android de l'application, où ses autorisations se donnent.</summary>
        public static void OuvrirLesReglages() => Ouvrir(ReglagesDeLApplication, "package:" + Application.identifier);

        /// <summary>Ouvre un e-mail à écrire, sans corps.</summary>
        /// <param name="adresse">Le destinataire.</param>
        /// <param name="objet">L'objet.</param>
        /// <returns>Faux si aucune application ne l'a ouvert.</returns>
        public static bool Ecrire(string adresse, string objet) => Ouvrir(EcrireA, AdresseDuCourriel(adresse, objet));

        /// <summary>L'adresse <c>mailto:</c> d'un e-mail à écrire. Fonction pure.</summary>
        /// <param name="adresse">Le destinataire.</param>
        /// <param name="objet">L'objet, encodé ici.</param>
        public static string AdresseDuCourriel(string adresse, string objet) => $"mailto:{adresse}?subject={Uri.EscapeDataString(objet)}";

        // Toute autre panne que l'absence d'application se consigne, et vaut elle aussi faux.
        static bool Ouvrir(string action, string adresse)
        {
            try
            {
                using var uris = new AndroidJavaClass("android.net.Uri");
                using var uri = uris.CallStatic<AndroidJavaObject>("parse", adresse);
                using var intention = new AndroidJavaObject("android.content.Intent", action, uri);
                AndroidApplication.currentActivity.Call("startActivity", intention);
                return true;
            }
            catch (AndroidJavaException exception)
            {
                if (!exception.Message.StartsWith(SansApplication, StringComparison.Ordinal))
                    Journal.Consigner("sortie de l'application", exception);
                return false;
            }
        }
    }
}
