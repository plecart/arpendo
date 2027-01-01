using System;
using System.Collections.Generic;
using Arpendo.Client.Interface;
using UnityEngine;
using UnityEngine.Accessibility;

namespace Arpendo.Client.Compte
{
    /// <summary>
    /// L'écran Connexion (spec UX §4), dans le calque <see cref="Calque.Ecran"/> : la page verte, le bouton de
    /// Google, la phrase d'acceptation et les deux liens juridiques sous lui. Il affiche l'état qu'on lui donne et
    /// n'en change pas de lui-même.
    /// </summary>
    public sealed class EcranDeConnexion : EcranDeMarque
    {
        readonly string _accroche;
        readonly Texte _phrase;
        readonly Bouton[] _liens;

        /// <param name="textes">La table des textes (<see cref="Domaine.Interface.Textes"/>).</param>
        /// <param name="adresseDeConfidentialite">L'adresse de « Confidentialité ».</param>
        /// <param name="adresseDesCgu">L'adresse de « CGU ».</param>
        /// <param name="ouvrir">Ouvre une adresse hors de l'application ; par défaut,
        /// <see cref="Application.OpenURL"/>.</param>
        public EcranDeConnexion(IReadOnlyDictionary<string, string> textes, string adresseDeConfidentialite, string adresseDesCgu, Action<string> ouvrir = null)
            : base(textes, Bouton.Google(textes["connexionAction"]))
        {
            _accroche = textes["marqueAccroche"];
            ouvrir ??= Application.OpenURL;
            ActionDeLaPage.clicked += () => ConnexionDemandee?.Invoke();
            _phrase = new Texte(Texte.Etiquette, textes["connexionAcceptation"]);
            _phrase.AddToClassList("connexion__phrase");
            _liens = new[] { Bouton.Lien(textes["connexionLienConfidentialite"], Texte.Etiquette), Bouton.Lien(textes["connexionLienCgu"], Texte.Etiquette) };
            _liens[0].clicked += () => ouvrir(adresseDeConfidentialite);
            _liens[1].clicked += () => ouvrir(adresseDesCgu);
            PoserSousLAction(_phrase);
            PoserSousLAction(new Bloc("connexion__liens", _liens));
        }

        /// <summary>Le joueur a touché le bouton de Google.</summary>
        public event Action ConnexionDemandee;

        /// <summary>
        /// Affiche un état du bouton de connexion (spec UX §4) ; sans argument, l'état normal. Rien d'autre
        /// ne change ni ne bouge.
        /// </summary>
        /// <param name="enCours">Une connexion est en cours : l'indicateur, et le bouton désactivé.</param>
        /// <param name="horsLigne">Pas de réseau : le bouton désactivé.</param>
        /// <param name="message">L'avertissement à la place de l'accroche, ou <c>null</c>.</param>
        /// <param name="annonce">Ce que le joueur vient d'obtenir, à la place de l'accroche et sans glyphe (spec UX §8.3), ou
        /// <c>null</c> ; un avertissement le cache.</param>
        public void Afficher(bool enCours = false, bool horsLigne = false, string message = null, string annonce = null)
        {
            ActionDeLaPage.EnCours = enCours;
            ActionDeLaPage.Actif = !horsLigne;
            EcrireLAccroche(annonce ?? _accroche);
            AfficherLeMessage(message);
        }

        /// <inheritdoc/>
        public override void AjouterA(AccessibilityHierarchy hierarchie)
        {
            base.AjouterA(hierarchie);
            Accessibilite.AjouterLeTexte(hierarchie, _phrase);
            foreach (var lien in _liens)
                lien.AjouterA(hierarchie);
        }
    }
}
