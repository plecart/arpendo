using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Interface;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Compte
{
    /// <summary>Une ligne des Paramètres qui se touche (spec UX §8).</summary>
    public enum LigneDesParametres
    {
        /// <summary>« Permissions » : les réglages Android de l'application.</summary>
        Permissions,

        /// <summary>« Confidentialité » : une page web.</summary>
        Confidentialite,

        /// <summary>« Conditions d'utilisation » : une page web.</summary>
        Conditions,

        /// <summary>« Signaler un joueur » : un e-mail déjà adressé.</summary>
        Signaler,

        /// <summary>La page web qui supprime un compte.</summary>
        SuppressionParLeWeb,

        /// <summary>« Se déconnecter de Google », au Menu seulement.</summary>
        Deconnexion,

        /// <summary>« Supprimer mon compte », dans l'application, au Menu seulement.</summary>
        Suppression,
    }

    /// <summary>
    /// Le corps des Paramètres (spec UX §8), dans une <see cref="FeuilleModale"/> : l'identité, « Permissions », les liens,
    /// puis, au Menu, la déconnexion et la suppression du compte. Il affiche l'état qu'on lui donne et n'en change pas de
    /// lui-même.
    /// </summary>
    /// <remarks>« Permissions » ne dit pas encore ce qui est autorisé (issue #229).</remarks>
    public sealed class VueDesParametres : VisualElement
    {
        readonly IReadOnlyDictionary<string, string> _textes;
        readonly Texte _pseudo = new Texte(Texte.Nombre);
        readonly Texte _adresse = new Texte(Texte.Etiquette);
        readonly Texte _version;
        readonly Dictionary<LigneDesParametres, Bouton> _lignes = new Dictionary<LigneDesParametres, Bouton>();
        readonly LigneDeMessage _sousSignaler = Message();
        readonly LigneDeMessage _sousDeconnexion = Message();

        /// <param name="textes">La table des textes (<see cref="Textes"/>).</param>
        /// <param name="enPartie">Vrai pour un joueur en partie : ni déconnexion ni suppression dans l'application, et le
        /// lien vers la page web prend le nom de la seconde.</param>
        /// <param name="version">La version de l'application.</param>
        public VueDesParametres(IReadOnlyDictionary<string, string> textes, bool enPartie, string version)
        {
            _textes = textes;
            AddToClassList("parametres");
            _adresse.AddToClassList("parametres__adresse");
            _version = new Texte(Texte.Etiquette, string.Format(textes["parametresVersion"], version));
            _version.AddToClassList("parametres__version");

            Add(new Bloc("parametres__identite", _pseudo, _adresse));
            Add(Groupe(Ligne(LigneDesParametres.Permissions, "parametresPermissions", glyphe: Icone.Permissions)));
            Add(Groupe(
                Lien(LigneDesParametres.Confidentialite, "connexionLienConfidentialite"),
                Lien(LigneDesParametres.Conditions, "avertissementLien"),
                Lien(LigneDesParametres.Signaler, "parametresSignaler"),
                _sousSignaler,
                Lien(LigneDesParametres.SuppressionParLeWeb, enPartie ? "parametresSupprimer" : "parametresSupprimerDepuisLeWeb")));
            if (!enPartie)
                Add(Groupe(Ligne(LigneDesParametres.Deconnexion, "parametresDeconnexion", glyphe: Icone.Deconnexion), _sousDeconnexion, Suppression()));
            Add(_version);
        }

        /// <summary>Le joueur a touché une ligne.</summary>
        public event Action<LigneDesParametres> LigneTouchee;

        /// <summary>Montre le joueur.</summary>
        /// <param name="pseudo">Son pseudo.</param>
        /// <param name="adresse">L'adresse de son compte Google, ou <c>null</c> : sa ligne est absente.</param>
        public void Identifier(string pseudo, string adresse)
        {
            _pseudo.text = pseudo;
            _adresse.text = adresse ?? "";
            _adresse.style.display = adresse == null ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>Affiche un état des lignes ; sans argument, l'état normal.</summary>
        /// <param name="sousSignaler">Le message sous « Signaler un joueur », ou une chaîne vide.</param>
        /// <param name="deconnexionEnCours">La déconnexion est en cours : sa ligne passe en indicateur, et aucune ne se
        /// touche.</param>
        /// <param name="echecDeDeconnexion">Le message sous « Se déconnecter de Google », ou une chaîne vide.</param>
        public void Afficher(string sousSignaler = "", bool deconnexionEnCours = false, string echecDeDeconnexion = "")
        {
            _sousSignaler.Afficher(sousSignaler);
            _sousDeconnexion.Afficher(echecDeDeconnexion, IconeDeMessage.Avertissement);
            foreach (var (ligne, bouton) in _lignes)
            {
                bouton.Actif = !deconnexionEnCours;
                bouton.EnCours = deconnexionEnCours && ligne == LigneDesParametres.Deconnexion;
            }
        }

        /// <summary>Ajoute à la hiérarchie d'accessibilité ce que le corps affiche, de haut en bas.</summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            Accessibilite.AjouterLeTexte(hierarchie, _pseudo);
            Accessibilite.AjouterLeTexte(hierarchie, _adresse);
            foreach (var element in this.Query(className: "parametres__groupe").ToList().SelectMany(groupe => groupe.Children()))
            {
                if (element is Bouton ligne)
                    ligne.AjouterA(hierarchie);
                else
                    ((LigneDeMessage)element).AjouterA(hierarchie);
            }
            Accessibilite.AjouterLeTexte(hierarchie, _version);
        }

        // Un filet le sépare de ce qui le précède.
        static Bloc Groupe(params VisualElement[] lignes) => new Bloc("parametres__groupe", lignes);

        static LigneDeMessage Message()
        {
            var message = new LigneDeMessage();
            message.AddToClassList("parametres__message");
            message.AmenerEnVue(message);
            return message;
        }

        Bouton Lien(LigneDesParametres ligne, string cle) => Ligne(ligne, cle, glypheDeFin: Icone.Sortie);

        Bouton Suppression()
        {
            var bouton = Ligne(LigneDesParametres.Suppression, "parametresSupprimer", style: Texte.CorpsGras);
            bouton.AddToClassList("parametres__supprimer");
            return bouton;
        }

        Bouton Ligne(LigneDesParametres ligne, string cle, string glyphe = null, string glypheDeFin = null, string style = Texte.Corps)
        {
            var bouton = Bouton.Ligne(_textes[cle], glyphe, glypheDeFin, style);
            bouton.clicked += () => LigneTouchee?.Invoke(ligne);
            _lignes.Add(ligne, bouton);
            return bouton;
        }
    }
}
