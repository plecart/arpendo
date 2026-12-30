namespace Arpendo.Domaine.Interface
{
    /// <summary>
    /// Les constantes de mouvement de la spec UX (§1.6, et §3.3 pour <see cref="PulsationMs"/>), seule
    /// source : durées, échelle et profondeur d'appui (ADR client-07, « Mouvement »). Les durées sont en
    /// millisecondes, et chaque jeton garde le nom que la spec lui donne (<c>motion-press</c> → <c>Press</c>).
    /// </summary>
    /// <remarks>
    /// La sortie dure 75 % de l'entrée, une règle que le code calcule au lieu de la recopier ; la
    /// spec n'en chiffre que deux, celles de <c>motion-press</c> et de <c>motion-base</c>. Aucun
    /// test ne compare ces valeurs à la spec : leur fidélité se relit (PRD #4, « Décisions de
    /// test »). Les courbes — <i>ease-out cubic</i> à l'entrée, <i>ease-in cubic</i> à la sortie —
    /// ne sont pas des constantes du domaine : elles relèvent des transitions USS. Les variables
    /// <c>--motion-*</c> de <c>Commun.uss</c> recopient les durées et l'échelle d'interface, et une
    /// garde les compare à ces constantes (<c>InterfaceTests</c>, sous <c>client/dotnet/</c>). Le
    /// réglage système qui coupe les animations ramène toutes les durées à 0 ms ; celles-ci sont les
    /// durées hors de ce réglage.
    /// </remarks>
    public static class Mouvement
    {
        // La part de l'entrée que dure la sortie, en pour cent.
        const int SortiePourCent = 75;

        /// <summary><c>motion-press</c>, entrée : retour d'appui sur toute cible tactile.</summary>
        public const int PressEntreeMs = 120;

        /// <summary><c>motion-press</c>, sortie : 75 % de <see cref="PressEntreeMs"/>.</summary>
        public const int PressSortieMs = PressEntreeMs * SortiePourCent / 100;

        /// <summary><c>motion-fast</c> : apparition d'une pastille.</summary>
        public const int FastMs = 120;

        /// <summary><c>motion-base</c>, entrée : ouverture d'une feuille, d'un bandeau.</summary>
        public const int BaseEntreeMs = 240;

        /// <summary><c>motion-base</c>, sortie : fermeture, 75 % de <see cref="BaseEntreeMs"/>.</summary>
        public const int BaseSortieMs = BaseEntreeMs * SortiePourCent / 100;

        /// <summary><c>motion-map</c> : transition de couleur d'un hexagone capturé.</summary>
        public const int MapMs = 300;

        /// <summary>La pulsation du bord d'une tuile capturée, aller et retour (spec UX §3.3) : sans jeton.</summary>
        public const int PulsationMs = 400;

        /// <summary><c>motion-camera</c> : recentrage, glissement vers la tuile d'un joueur.</summary>
        public const int CameraMs = 600;

        /// <summary>
        /// L'échelle d'une cible sous le doigt, pendant <c>motion-press</c> : 0,98, sans ombre ni
        /// changement d'élévation.
        /// </summary>
        public const float EchelleDAppui = 0.98f;

        /// <summary>
        /// Le plafond de la profondeur d'appui, en dp : un composant qui en réclame vraiment une
        /// ne dépasse pas 1 dp.
        /// </summary>
        public const int ProfondeurDAppuiMaxDp = 1;
    }
}
