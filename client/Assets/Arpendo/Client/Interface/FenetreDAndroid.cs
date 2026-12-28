using UnityEngine;
using UnityEngine.Android;

namespace Arpendo.Client.Interface
{
    /// <summary>La fenêtre de l'activité courante, lue par JNI. Sur Android seulement.</summary>
    static class FenetreDAndroid
    {
        /// <summary>Le niveau d'API du téléphone.</summary>
        public static int Api
        {
            get
            {
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                return version.GetStatic<int>("SDK_INT");
            }
        }

        /// <summary>Sa vue racine, à libérer par qui la demande.</summary>
        public static AndroidJavaObject VueRacine()
        {
            using var fenetre = AndroidApplication.currentActivity.Call<AndroidJavaObject>("getWindow");
            return fenetre.Call<AndroidJavaObject>("getDecorView");
        }
    }
}
