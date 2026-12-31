using UnityEngine;
using UnityEngine.Android;

namespace Arpendo.Client.Interface
{
    /// <summary>La fenêtre de l'activité courante, par JNI. Sur Android seulement.</summary>
    static class FenetreDAndroid
    {
        // Depuis l'API 30, WindowInsetsController porte l'aspect des barres ; avant, un drapeau de la vue racine.
        const int ApiDuControleur = 30;

        // WindowInsetsController.APPEARANCE_LIGHT_STATUS_BARS et View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR (android.jar,
        // API 37) : une barre claire a une heure et des icônes foncées.
        const int BarreClaireDuControleur = 8, BarreClaireDeLaVue = 0x2000;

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
            using var fenetre = Fenetre();
            return fenetre.Call<AndroidJavaObject>("getDecorView");
        }

        /// <summary>Fonce l'heure et les icônes de la barre d'état, ou les rend claires : sur le fil d'interface d'Android,
        /// le seul à pouvoir toucher une fenêtre, donc un peu plus tard.</summary>
        public static void FoncerLaBarreDEtat(bool foncee) => AndroidApplication.InvokeOnUIThread(() =>
        {
            if (Api >= ApiDuControleur)
            {
                using var fenetre = Fenetre();
                using var controleur = fenetre.Call<AndroidJavaObject>("getInsetsController");
                // Nul tant que la fenêtre n'a pas de vue.
                controleur?.Call("setSystemBarsAppearance", foncee ? BarreClaireDuControleur : 0, BarreClaireDuControleur);
                return;
            }
            using var vue = VueRacine();
            var drapeaux = vue.Call<int>("getSystemUiVisibility");
            vue.Call("setSystemUiVisibility", foncee ? drapeaux | BarreClaireDeLaVue : drapeaux & ~BarreClaireDeLaVue);
        });

        static AndroidJavaObject Fenetre() => AndroidApplication.currentActivity.Call<AndroidJavaObject>("getWindow");
    }
}
