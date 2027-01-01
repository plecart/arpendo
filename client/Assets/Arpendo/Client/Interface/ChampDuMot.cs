using System;
using Arpendo.Domaine.Interface;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Le champ du mot à écrire pour confirmer une action sans retour (spec UX §2.6) : un rectangle droit, où aucun
    /// bouton ne s'emboîte.
    /// </summary>
    public sealed class ChampDuMot : ChampDeSaisie
    {
        readonly string _mot;

        /// <summary>Le champ, vide.</summary>
        /// <param name="libelle">La consigne, que le lecteur d'écran annonce.</param>
        /// <param name="mot">Le mot à écrire.</param>
        public ChampDuMot(string libelle, string mot) : base(libelle, "", TouchScreenKeyboardType.Default, new Bloc(ClasseUss + "__contour"))
        {
            _mot = mot;
            AddToClassList(ClasseUss + "--mot");
            EchelleDePolice.Suivre(Saisie.Q(className: TextField.inputUssClassName));
            Saisie.RegisterValueChangedCallback(_ => Frappe?.Invoke());
        }

        /// <summary>Le joueur a changé la saisie.</summary>
        public event Action Frappe;

        /// <summary>Vrai si le mot est écrit (<see cref="MotAConfirmer"/>).</summary>
        public bool Confirme => MotAConfirmer.Correspond(Saisie.value, _mot);

        /// <summary>Vide le champ, sans lever <see cref="Frappe"/>.</summary>
        public void Vider() => Remplacer("");
    }
}
