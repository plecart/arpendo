using System;
using Arpendo.Domaine.Interface;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// L'entrée et la sortie d'un élément, en <c>motion-base</c> (spec UX §1.6). Il est affiché le temps
    /// qu'il est ouvert et que dure sa sortie ; la classe <see cref="ClasseOuverte"/> porte l'état ouvert,
    /// et sa feuille de style dit la transition de l'un à l'autre.
    /// </summary>
    sealed class OuvertureAnimee
    {
        /// <summary>La classe de l'élément ouvert.</summary>
        public const string ClasseOuverte = "ouvert";

        // La transition d'entrée part une mise en page après l'appel : sa fin se lit un peu plus tard,
        // une fois l'élément en place.
        const int MargeDEntreeMs = 50;

        readonly VisualElement _element;
        IVisualElementScheduledItem _fin;

        /// <summary><paramref name="element"/>, fermé.</summary>
        public OuvertureAnimee(VisualElement element)
        {
            _element = element;
            element.style.display = DisplayStyle.None;
            // Une transition part d'un style déjà résolu : la classe attend la première mise en page.
            element.RegisterCallback<GeometryChangedEvent>(_ => Marquer());
            // Hors d'un panneau, rien ne glisse : sa sortie est finie, au lieu de reprendre au retour de l'élément.
            element.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                if (Ouverte)
                    return;
                _fin?.Pause();
                Marquer();
                element.style.display = DisplayStyle.None;
            });
        }

        /// <summary>L'élément a fini d'entrer ou de sortir.</summary>
        public event Action Finie;

        /// <summary>Vrai de l'ouverture à la fermeture, transitions comprises.</summary>
        public bool Ouverte { get; private set; }

        /// <summary>Fait entrer l'élément ; sans effet s'il est ouvert.</summary>
        public void Ouvrir() => Passer(ouverte: true, Apparence.Duree(Mouvement.BaseEntreeMs) + MargeDEntreeMs);

        /// <summary>Fait sortir l'élément ; sans effet s'il est fermé.</summary>
        public void Fermer() => Passer(ouverte: false, Apparence.Duree(Mouvement.BaseSortieMs));

        void Passer(bool ouverte, int dureeMs)
        {
            if (Ouverte == ouverte)
                return;
            Ouverte = ouverte;
            _fin?.Pause();
            if (_element.resolvedStyle.display != DisplayStyle.None)
                Marquer();
            _element.style.display = DisplayStyle.Flex;
            _fin = _element.schedule.Execute(Finir);
            _fin.ExecuteLater(dureeMs);
        }

        void Marquer() => _element.EnableInClassList(ClasseOuverte, Ouverte);

        void Finir()
        {
            if (!Ouverte)
                _element.style.display = DisplayStyle.None;
            Finie?.Invoke();
        }
    }
}
