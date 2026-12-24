using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.Utilities;

namespace RescueRanch.UI
{
    /// Un botón o un stick de la pantalla: le entrega su valor al Input System como si fuera un mando, así los controles del juego
    /// son uno solo. Al apagarse suelta lo que tenía apretado.
    public sealed class TouchControl : OnScreenControl
    {
        /// Cómo marca el Input System a estos mandos.
        public static readonly InternedString Usage = new InternedString("OnScreen");

        [SerializeField] private string _path;

        protected override string controlPathInternal
        {
            get => _path;
            set => _path = value;
        }

        /// El botón se apretó o se soltó.
        public void Press(bool pressed) => SendValueToControl(pressed ? 1f : 0f);

        /// El stick se movió: x a la derecha, y hacia arriba, de −1 a 1.
        public void Tilt(Vector2 value) => SendValueToControl(value);
    }
}
