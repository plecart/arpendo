namespace Arpendo.Domaine.Carte
{
    /// <summary>Ce que la caméra fait du point suivi.</summary>
    public enum EtatDeCamera
    {
        /// <summary>Elle garde le point suivi au centre.</summary>
        Suivi,

        /// <summary>Elle reste où le joueur l'a menée.</summary>
        Libre,
    }
}
