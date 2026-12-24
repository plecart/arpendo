using UnityEngine;
using UnityEngine.Android;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// La hauteur du clavier logiciel, lue par JNI : <c>TouchScreenKeyboard.area</c> est toujours nul sur
    /// Android (doc Unity 6000.3).
    /// </summary>
    /// <remarks>
    /// Elle peut se lire à chaque image : ce qui ne change pas d'une lecture à l'autre est gardé, le reste
    /// libéré.
    /// </remarks>
    sealed class ClavierDAndroid
    {
        // Avant l'API 30, WindowInsets ne dit pas ce qui vient du clavier.
        const int ApiDesTypesDInsets = 30;

        readonly AndroidJavaObject _vueRacine;
        readonly AndroidJavaObject _cadreVisible;
        readonly int _typeDuClavier;

        /// <summary>Le clavier de l'activité courante. Sur Android seulement.</summary>
        public ClavierDAndroid()
        {
            using var fenetre = AndroidApplication.currentActivity.Call<AndroidJavaObject>("getWindow");
            _vueRacine = fenetre.Call<AndroidJavaObject>("getDecorView");
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            if (version.GetStatic<int>("SDK_INT") < ApiDesTypesDInsets)
            {
                _cadreVisible = new AndroidJavaObject("android.graphics.Rect");
                return;
            }
            using var types = new AndroidJavaClass("android.view.WindowInsets$Type");
            _typeDuClavier = types.CallStatic<int>("ime");
        }

        /// <summary>Les pixels qu'il couvre en bas de l'écran, barre de navigation comprise ; 0 fermé.</summary>
        public float Hauteur => _cadreVisible == null ? ParLesInsets() : ParLeCadreVisible();

        float ParLesInsets()
        {
            // Nul tant que la vue n'est pas attachée à sa fenêtre.
            using var insets = _vueRacine.Call<AndroidJavaObject>("getRootWindowInsets");
            using var clavier = insets?.Call<AndroidJavaObject>("getInsets", _typeDuClavier);
            return clavier?.Get<int>("bottom") ?? 0;
        }

        // Le cadre visible s'arrête aussi au-dessus de la barre de navigation : elle seule n'est pas un
        // clavier.
        float ParLeCadreVisible()
        {
            _vueRacine.Call("getWindowVisibleDisplayFrame", _cadreVisible);
            var couvert = Screen.height - _cadreVisible.Get<int>("bottom");
            return couvert > Screen.safeArea.yMin ? couvert : 0f;
        }
    }
}
