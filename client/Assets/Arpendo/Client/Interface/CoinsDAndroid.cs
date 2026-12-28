using UnityEngine;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Les coins arrondis de l'écran, lus par JNI (<c>WindowInsets.getRoundedCorner</c>) : Unity 6000.3 ne les
    /// expose pas. Sur Android seulement.
    /// </summary>
    static class CoinsDAndroid
    {
        const int ApiDesCoins = 31;

        // Les positions d'android.view.RoundedCorner vont de 0, en haut à gauche, à 3, en bas à gauche.
        const int NombreDeCoins = 4;

        /// <summary>
        /// Le plus grand rayon des quatre, en pixels : la doc d'Android n'en dit pas l'unité, et le Nothing Phone (1)
        /// rend 115 à 2,34375 pixels par dp, soit 49 dp (mesuré le 28 décembre 2026) ; <c>null</c> avant
        /// Android 12, ou si aucun coin n'est arrondi.
        /// </summary>
        public static float? PlusGrandRayon()
        {
            if (FenetreDAndroid.Api < ApiDesCoins)
                return null;
            using var racine = FenetreDAndroid.VueRacine();
            // Nul tant que la vue n'est pas attachée à sa fenêtre.
            using var insets = racine.Call<AndroidJavaObject>("getRootWindowInsets");
            if (insets == null)
                return null;
            var rayon = 0;
            for (var position = 0; position < NombreDeCoins; position++)
            {
                using var coin = insets.Call<AndroidJavaObject>("getRoundedCorner", position);
                rayon = Mathf.Max(rayon, coin?.Call<int>("getRadius") ?? 0);
            }
            return rayon > 0 ? rayon : (float?)null;
        }
    }
}
