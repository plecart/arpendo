using System;
using System.Collections.Generic;
using Arpendo.Client;
using Arpendo.Client.Carte;
using Arpendo.Domaine.Carte;
using UnityEngine;

namespace Arpendo.Carte
{
    /// <summary>
    /// La carte du SDK Mapbox derrière <see cref="ICarte"/> (ADR client-03, décision 3), avec les
    /// couches de <see cref="ReglagesCarte"/> : routes, eau et bâti, puis celle des tuiles. Elle se construit
    /// par le code, sans scène ni échantillon du SDK (issue #156, décision 6).
    /// </summary>
    public sealed class CarteMapbox : ICarte
    {
        // Avant le chargement de la première scène, donc avant le Start d'Amorce.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Enregistrer() => Cartes.Enregistrer(() => new CarteMapbox());

        // Dès la création : elle reçoit des tuiles avant même l'affichage, inactive jusque-là.
        readonly CoucheDesTuiles _tuiles;

        /// <summary>Une carte sans rien à l'écran, avant <see cref="Afficher"/>.</summary>
        public CarteMapbox()
        {
            var objet = new GameObject("Tuiles");
            objet.SetActive(false);
            _tuiles = objet.AddComponent<CoucheDesTuiles>();
        }

        /// <inheritdoc />
        public Texture2D Logo { get; private set; }

        /// <summary>
        /// Crée la carte sous un objet <c>Carte</c>, et pose la caméra principale sur la vue. La carte
        /// s'initialise ensuite, dans une coroutine du SDK.
        /// </summary>
        /// <param name="camera">La caméra dont la carte montre la vue.</param>
        /// <param name="jetonCourant">Le jeton des tuiles, relu à chaque requête ; <c>null</c> dans
        /// l'éditeur : le SDK prend alors le fichier de jeton du poste, et sans lui s'arrête à sa
        /// lecture, sans tuiles.</param>
        /// <param name="vibrer">Appelé à chaque capture.</param>
        /// <exception cref="InvalidOperationException">Les réglages de la carte manquent.</exception>
        public void Afficher(CameraDeCarte camera, Func<string> jetonCourant, Action vibrer)
        {
            var reglages = Resources.Load<ReglagesCarte>(nameof(ReglagesCarte));
            if (reglages == null)
                throw new InvalidOperationException(
                    "Réglages de la carte introuvables : rejouer Arpendo.Carte.ProductionDeLaCarte.Produire().");
            Logo = reglages.Logo;

            var objet = new GameObject("Carte");
            objet.SetActive(false);
            objet.AddComponent<ModuleDesCouches>().Couches = reglages.Couches;
            var carte = objet.AddComponent<CarteDuSdk>();
            carte.Regler(camera, reglages.Sol, jetonCourant);
            objet.AddComponent<SuiviDeLaVue>().Suivre(camera, carte.Montrer);
            _tuiles.Suivre(camera, reglages, vibrer, () => Time.unscaledTimeAsDouble);
            _tuiles.transform.SetParent(objet.transform);
            _tuiles.gameObject.SetActive(true);
            objet.SetActive(true);
        }

        /// <inheritdoc />
        public void RemplacerLesTuiles(int? maCouleur, IEnumerable<EtatDeTuile> ensemble) => _tuiles.Remplacer(maCouleur, ensemble);

        /// <inheritdoc />
        public void ChangerLesTuiles(IEnumerable<EtatDeTuile> changements) => _tuiles.Changer(changements);

        /// <inheritdoc />
        public void CapturerLaTuile(ulong tuile) => _tuiles.Capturer(tuile);
    }
}
