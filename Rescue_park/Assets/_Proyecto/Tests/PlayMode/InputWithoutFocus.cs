using System;
using UnityEngine.InputSystem;

namespace RescueRanch.Tests
{
    /// En modo batch la ventana del juego no tiene foco y Unity descarta el teclado, el mouse y los toques simulados. Mientras
    /// esto está abierto, llegan todos; al cerrarlo, los ajustes quedan como estaban.
    public sealed class InputWithoutFocus : IDisposable
    {
        private readonly InputSettings.BackgroundBehavior _background = InputSystem.settings.backgroundBehavior;
        private readonly InputSettings.EditorInputBehaviorInPlayMode _editor = InputSystem.settings.editorInputBehaviorInPlayMode;

        public InputWithoutFocus() => Set(InputSettings.BackgroundBehavior.IgnoreFocus, InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView);

        /// Devuelve los ajustes.
        public void Dispose() => Set(_background, _editor);

        private static void Set(InputSettings.BackgroundBehavior background, InputSettings.EditorInputBehaviorInPlayMode editor) =>
            (InputSystem.settings.backgroundBehavior, InputSystem.settings.editorInputBehaviorInPlayMode) = (background, editor);
    }
}
