using UnityEngine;
using UnityEngine.Android;

namespace Arpendo.Client.Interface
{
    /// <summary>La fenêtre de l'activité courante, par JNI. Sur Android seulement.</summary>
    static class FenetreDAndroid
    {
        // Depuis l'API 30, WindowInsetsController porte les barres, leur aspect compris ; avant, des drapeaux de la vue racine.
        const int ApiDuControleur = 30;

        // Depuis l'API 29, le système pose un voile sous une barre de navigation à boutons qui est transparente.
        const int ApiDuVoile = 29;

        // Une barre claire a une heure, des icônes ou des boutons foncés. WindowInsetsController.APPEARANCE_LIGHT_STATUS_BARS et
        // APPEARANCE_LIGHT_NAVIGATION_BARS, puis View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR et SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR
        // (sources d'Android, API 36).
        static readonly (int DEtat, int DeNavigation) ClairesDuControleur = (8, 16), ClairesDeLaVue = (0x2000, 0x10);

        // View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY, FULLSCREEN et HIDE_NAVIGATION : ceux dont Unity masque les barres avant
        // l'API 30. Il pose avec eux ceux qui étendent la page sous elles, qui restent.
        const int BarresMasqueesDeLaVue = 0x1000 | 0x4 | 0x2;

        // WindowManager.LayoutParams.FLAG_FULLSCREEN et FLAG_DRAWS_SYSTEM_BAR_BACKGROUNDS.
        const int PleinEcran = 0x400, FondDesBarresParLaFenetre = int.MinValue;

        const int Transparent = 0;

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

        /// <summary>Montre les barres du système par-dessus la page, ou les masque ; fonce l'heure et les icônes de la barre
        /// d'état, et les boutons de la barre de navigation, ou les rend clairs. Sur le fil d'interface d'Android, le seul à
        /// pouvoir toucher une fenêtre, donc un peu plus tard.</summary>
        /// <remarks>
        /// <c>Screen.fullScreen</c> n'y suffit pas (Unity 6000.3.30f1, <c>classes.jar</c> et <c>libunity.so</c> désassemblés le
        /// 31 décembre 2026) : à faux, Unity laisse la barre d'état masquée tant que le rendu passe sous l'encoche, et arrête
        /// la page au-dessus de la barre de navigation. En plein écran, il masque les barres chaque fois que la fenêtre
        /// reprend le focus, avant d'en prévenir le C# : la relecture qui suit les remet.
        /// </remarks>
        public static void PoserLesBarres(bool visibles, bool heureFoncee, bool boutonsFonces) => AndroidApplication.InvokeOnUIThread(() =>
        {
            using var fenetre = Fenetre();
            if (visibles)
                OuvrirAuxBarres(fenetre);
            if (Api >= ApiDuControleur)
                PoserParLeControleur(fenetre, visibles, Aspect(ClairesDuControleur, heureFoncee, boutonsFonces));
            else
                PoserParLaVue(visibles, Aspect(ClairesDeLaVue, heureFoncee, boutonsFonces));
        });

        /// <summary>Ce que les barres du système couvrent à chaque bord de l'écran quand elles sont visibles, en pixels,
        /// qu'elles le soient à cet instant ou non.</summary>
        public static (int Gauche, int Haut, int Droite, int Bas) EpaisseurDesBarres()
        {
            using var racine = VueRacine();
            // Nul tant que la vue n'est pas attachée à sa fenêtre.
            using var insets = racine.Call<AndroidJavaObject>("getRootWindowInsets");
            if (insets == null)
                return default;
            if (Api < ApiDuControleur)
                return (insets.Call<int>("getStableInsetLeft"), insets.Call<int>("getStableInsetTop"), insets.Call<int>("getStableInsetRight"), insets.Call<int>("getStableInsetBottom"));
            using var barres = insets.Call<AndroidJavaObject>("getInsetsIgnoringVisibility", TypeDesBarres());
            return (barres.Get<int>("left"), barres.Get<int>("top"), barres.Get<int>("right"), barres.Get<int>("bottom"));
        }

        // Le drapeau de plein écran, qu'Unity pose au démarrage, masque à lui seul la barre d'état ; et sans couleurs
        // transparentes, celles du thème couvriraient la page avant l'API 35.
        static void OuvrirAuxBarres(AndroidJavaObject fenetre)
        {
            fenetre.Call("clearFlags", PleinEcran);
            fenetre.Call("addFlags", FondDesBarresParLaFenetre);
            fenetre.Call("setStatusBarColor", Transparent);
            fenetre.Call("setNavigationBarColor", Transparent);
            if (Api >= ApiDuVoile)
                fenetre.Call("setNavigationBarContrastEnforced", false);
        }

        static void PoserParLeControleur(AndroidJavaObject fenetre, bool visibles, int aspect)
        {
            using var controleur = fenetre.Call<AndroidJavaObject>("getInsetsController");
            // Nul tant que la fenêtre n'a pas de vue.
            controleur?.Call("setSystemBarsAppearance", aspect, Aspect(ClairesDuControleur, true, true));
            controleur?.Call(visibles ? "show" : "hide", TypeDesBarres());
        }

        static void PoserParLaVue(bool visibles, int aspect)
        {
            using var vue = VueRacine();
            var drapeaux = vue.Call<int>("getSystemUiVisibility") & ~(BarresMasqueesDeLaVue | Aspect(ClairesDeLaVue, true, true));
            vue.Call("setSystemUiVisibility", drapeaux | (visibles ? 0 : BarresMasqueesDeLaVue) | aspect);
        }

        static int Aspect((int DEtat, int DeNavigation) claires, bool heureFoncee, bool boutonsFonces) =>
            (heureFoncee ? claires.DEtat : 0) | (boutonsFonces ? claires.DeNavigation : 0);

        static int TypeDesBarres()
        {
            using var types = new AndroidJavaClass("android.view.WindowInsets$Type");
            return types.CallStatic<int>("systemBars");
        }

        static AndroidJavaObject Fenetre() => AndroidApplication.currentActivity.Call<AndroidJavaObject>("getWindow");
    }
}
