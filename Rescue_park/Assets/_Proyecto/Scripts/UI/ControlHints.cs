using System;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace RescueRanch.UI
{
    /// Con qué se juega ahora (teclado, mando o dedo) y cómo se llaman sus botones en los textos. En la tabla, [accion] es la clave
    /// control_accion_Keyboard, _Gamepad o _Touch; con mayúscula ([Presiona]) sale igual, con la primera letra en mayúscula.
    public static class ControlHints
    {
        private const float StickPressed = 0.5f;
        private static readonly Regex Token = new Regex(@"\[(\w+)\]");
        private static ControlScheme? _current;

        /// En el teléfono parte con el dedo; en lo demás, con el teclado.
        public static ControlScheme Current
        {
            get => _current ??= Application.isMobilePlatform ? ControlScheme.Touch : ControlScheme.Keyboard;
            set => _current = value;
        }

        /// Cambia Current si se tocó la pantalla, una tecla o el mando. La llama ScreenLayoutView en cada cuadro.
        public static void Watch()
        {
            var (keyboard, mouse) = (Keyboard.current, Mouse.current);
            if (Touchscreen.current != null && Touchscreen.current.press.wasPressedThisFrame) Current = ControlScheme.Touch;
            // En el teléfono no cuentan el teclado ni el mouse: Atrás llega como Escape, los nombres se escriben con el teclado de la
            // pantalla y el navegador repite cada toque como un clic.
            else if (keyboard != null && !Application.isMobilePlatform && keyboard.anyKey.wasPressedThisFrame) Current = ControlScheme.Keyboard;
            else if (mouse != null && !Application.isMobilePlatform && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) Current = ControlScheme.Keyboard;
            else
                foreach (var pad in Gamepad.all)
                    if (IsUsed(pad)) Current = ControlScheme.Gamepad;
        }

        /// Cambia los [nombres] de text por lo que da la tabla (get) para ese control.
        public static string Resolve(string text, ControlScheme scheme, Func<string, string> get)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            if (!text.Contains('[')) return text;
            return Token.Replace(text, match =>
            {
                var name = match.Groups[1].Value;
                var value = get($"control_{name.ToLowerInvariant()}_{scheme}");
                return char.IsUpper(name[0]) ? char.ToUpperInvariant(value[0]) + value.Substring(1) : value;
            });
        }

        // El joystick y los botones de la pantalla también son un mando para el Input System: esos no cuentan.
        private static bool IsUsed(Gamepad pad) =>
            !pad.usages.Contains(TouchControl.Usage)
            && (pad.buttonSouth.isPressed || pad.buttonNorth.isPressed || pad.buttonEast.isPressed || pad.buttonWest.isPressed || pad.startButton.isPressed
                || pad.leftShoulder.isPressed || pad.rightShoulder.isPressed || pad.dpad.ReadValue() != Vector2.zero
                || pad.leftStick.ReadValue().magnitude > StickPressed || pad.rightStick.ReadValue().magnitude > StickPressed);
    }
}
