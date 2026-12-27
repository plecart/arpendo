using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>
    /// Un écran tactile branché jusqu'à <see cref="Dispose"/>, qui garde ses touchers d'une image à l'autre même si
    /// l'éditeur n'a pas le focus : l'Input System les efface sinon, et des tests en batch ne verraient que des
    /// doigts levés. Les événements du panneau, eux, viennent de <see cref="Doigt"/>.
    /// </summary>
    sealed class EcranTactileDEssai : IDisposable
    {
        readonly InputSettings.BackgroundBehavior _sansLeFocus = InputSystem.settings.backgroundBehavior;
        readonly InputSettings.EditorInputBehaviorInPlayMode _dansLEditeur = InputSystem.settings.editorInputBehaviorInPlayMode;
        readonly Touchscreen _ecran;

        public EcranTactileDEssai()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _ecran = InputSystem.AddDevice<Touchscreen>();
        }

        /// <summary>Change un toucher, lu dès maintenant.</summary>
        /// <param name="phase">Ce qui lui arrive.</param>
        /// <param name="place">Où, dans le panneau : un pixel de l'écran y vaut une unité, son origine en bas à
        /// gauche.</param>
        /// <param name="touche">Son numéro, propre à chaque doigt posé ; le premier posé prend le doigt 0 de
        /// <see cref="Doigt"/>.</param>
        public void Toucher(TouchPhase phase, Vector2 place, int touche = 1)
        {
            InputSystem.QueueStateEvent(_ecran, new TouchState { touchId = touche, phase = phase, position = new Vector2(place.x, Screen.height - place.y) });
            InputSystem.Update();
        }

        public void Dispose()
        {
            InputSystem.RemoveDevice(_ecran);
            InputSystem.settings.backgroundBehavior = _sansLeFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = _dansLEditeur;
        }
    }
}
