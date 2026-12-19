using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.Playtest
{
    /// Texto de depuración de la escena de prueba (no pasa por Localization: es solo para probar).
    public class DebugHud : MonoBehaviour
    {
        [SerializeField] private TestSceneController _scene;
        [SerializeField] private EditModeController _editMode;

        private GUIStyle _style;

        private void OnGUI()
        {
            if (_scene.Rabbit == null) return;
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(12, Screen.height / 45) };
            var clock = _scene.Clock;
            var rabbit = _scene.Rabbit;
            var minutes = (int)(clock.DayProgress * 24 * 60);
            var text =
                $"Monedas: {_scene.Wallet.Coins}\n" +
                $"Día {clock.Day} ({clock.Season}) {minutes / 60:00}:{minutes % 60:00}{(clock.IsPaused ? "  [pausa]" : "")}\n" +
                $"{rabbit.name}: comida {Bar(rabbit.food)}  agua {Bar(rabbit.water)}  diversión {Bar(rabbit.fun)}\n" +
                $"Felicidad {_scene.RabbitHappiness:0} ({_scene.RabbitMood})  heces {_scene.Cleaning.PoopsIn(rabbit.enclosureId)}  último cuidado: {_scene.LastCare}\n";
            text += _editMode.IsEditing
                ? $"MODO EDICIÓN  {(_editMode.Carrying != null ? $"moviendo: {_editMode.Carrying.Item.Id}" : $"objeto: {_editMode.Selected.Id} ({_editMode.Selected.Cost})")}  casilla {_editMode.Cursor}  vista previa: {_editMode.PreviewResult}" +
                  (_editMode.LastResult != EditError.None ? $"  último: {_editMode.LastResult}" : "") +
                  "\nClic coloca · clic derecho quita · M toma y suelta (mover) · Ctrl+Z deshace · Q/E cambia de objeto · B sale"
                : "WASD camina · E junto al conejo lo cuida, dentro del recinto usa la pala · B modo edición";
            GUI.Label(new Rect(8, 8, Screen.width - 16, Screen.height - 16), text, _style);
        }

        private static string Bar(float value)
        {
            var filled = Mathf.RoundToInt(value / 10f);
            return $"[{new string('#', filled)}{new string('.', 10 - filled)}] {value:0}";
        }
    }
}
