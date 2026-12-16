using System;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Arpendo.Client.Tests
{
    /// <summary>
    /// Un panneau d'exécution, sans thème ni rendu, le temps d'un test : hors d'un panneau, un champ
    /// dont la valeur change n'appelle pas ses rappels.
    /// </summary>
    sealed class PanneauDeTest : IDisposable
    {
        readonly PanelSettings _reglages = ScriptableObject.CreateInstance<PanelSettings>();
        readonly GameObject _objet = new GameObject(nameof(PanneauDeTest));

        public PanneauDeTest(VisualElement contenu)
        {
            var document = _objet.AddComponent<UIDocument>();
            document.panelSettings = _reglages;
            document.rootVisualElement.Add(contenu);
        }

        public void Dispose()
        {
            Object.DestroyImmediate(_objet);
            Object.DestroyImmediate(_reglages);
        }
    }
}
