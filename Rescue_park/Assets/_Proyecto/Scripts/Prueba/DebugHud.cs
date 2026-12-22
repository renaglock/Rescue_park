using RescueRanch.Inventory;
using RescueRanch.Missions;
using RescueRanch.Sanctuary;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRanch.Playtest
{
    /// Panel de depuración: se muestra y se oculta con F3, y trae el acelerador del reloj y los atajos. Solo existe en el Editor
    /// y en las builds de desarrollo; en la build final la clase queda vacía (no pasa por Localization: es solo para probar).
    public class DebugHud : MonoBehaviour
    {
        // Los campos quedan fuera del #if: así la escena se serializa igual en todas las builds.
        [SerializeField] private TestSceneController _scene;
        [SerializeField] private EditModeController _editMode;
        [SerializeField] private MusicRoom _musicRoom;
        [SerializeField] private bool _visible = true;

        /// Si el panel se ve (F3). Se lee fuera del #if para que la build final, sin el panel, no avise que el campo sobra.
        public bool Visible => _visible;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Las velocidades del acelerador: ×1 es un día en 15 minutos.
        private static readonly float[] Speeds = { 1f, 10f, 60f, 240f };

        private GUIStyle _style;

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame) _visible = !_visible;
        }

        private void OnGUI()
        {
            if (_scene.Rabbit == null) return;
            // La sala de música ocupa la pantalla: detrás no se dibuja nada.
            if (!_visible || _musicRoom.IsOpen) return;
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(12, Screen.height / 45) };
            var clock = _scene.Clock;
            var rabbit = _scene.Rabbit;
            var minutes = (int)(clock.DayProgress * 24 * 60);
            var text =
                $"Monedas: {_scene.Wallet.Coins}\n" +
                $"Día {clock.Day} ({clock.Season}) {minutes / 60:00}:{minutes % 60:00}{(clock.IsPaused ? "  [pausa]" : "")}  reloj ×{_scene.TimeScale}" +
                $"{(_scene.Session.CanSleepNow ? "  Ya puedes dormir" : "")}\n" +
                $"{rabbit.name}: comida {Bar(rabbit.food)}  agua {Bar(rabbit.water)}  diversión {Bar(rabbit.fun)}\n" +
                $"Felicidad {_scene.RabbitHappiness:0} ({_scene.RabbitMood})  heces {_scene.Cleaning.PoopsIn(rabbit.enclosureId)}  último cuidado: {_scene.LastCare}\n" +
                $"Nivel {_scene.Level.Level}  atractivo {_scene.Attractiveness:0.#}  satisfechos {_scene.Level.SatisfiedVisitors}\n" +
                $"Visitantes: {_scene.Crowd.Visitors.Count} en el parque, {_scene.Crowd.EnteredToday} de {_scene.Crowd.ExpectedToday} hoy, satisfacción {_scene.Today.Satisfaction:P0}" +
                $"{(_scene.Today.MissingNeed != VisitorNeed.None ? $" (falta: {_scene.Today.MissingNeed})" : "")}\n" +
                $"Mochila: bayas {_scene.Forage.Backpack.Count(Forage.Berry)}  hierbas {_scene.Forage.Backpack.Count(Forage.Herb)}  " +
                $"ramas {_scene.Forage.Backpack.Count(Forage.Branch)}  piedras {_scene.Forage.Backpack.Count(Forage.Stone)}  " +
                $"(arbusto: {_scene.Forage.Forest.Available(Forage.Berry)} bayas)   {MissionLine(_scene.Missions)}\n" +
                DayLine(_scene.LastDay);
            text += _editMode.IsEditing
                ? $"MODO EDICIÓN  {(_editMode.Carrying != null ? $"moviendo: {_editMode.Carrying.Item.Id}" : $"objeto: {_editMode.Selected.Id} ({_editMode.Selected.Cost})")}  casilla {_editMode.Cursor}  vista previa: {_editMode.PreviewResult}" +
                  (_editMode.PreviewLacksPath ? " (sin camino cerca: no atenderá a nadie)" : "") +
                  (_editMode.LastResult != EditError.None ? $"  último: {_editMode.LastResult}" : "") +
                  "\nClic coloca · clic derecho quita · M toma y suelta (mover) · Ctrl+Z deshace · Q/E cambia de objeto · B sale"
                : "WASD camina · E junto al conejo lo cuida, dentro del recinto usa la pala, junto a la cama duerme · B modo edición · F3 oculta";
            GUI.Label(new Rect(8, 8, Screen.width - 16, Screen.height - 16), text, _style);
            Shortcuts();
        }

        // El acelerador y los atajos, abajo a la derecha.
        private void Shortcuts()
        {
            var size = new Vector2(Screen.height / 9f, Screen.height / 22f);
            var x = Screen.width - size.x * (Speeds.Length + 2) - 8;
            var y = Screen.height - size.y - 8;
            if (!_editMode.IsEditing && GUI.Button(new Rect(x, y, size.x, size.y), "Música")) _musicRoom.Toggle();
            x += size.x;
            foreach (var speed in Speeds)
            {
                if (GUI.Button(new Rect(x, y, size.x, size.y), $"×{speed}")) _scene.TimeScale = speed;
                x += size.x;
            }

            // Saltar a las 20:00 solo antes de esa hora: después saltaría al día siguiente y cerraría uno de paso.
            if (!_scene.Session.CanSleepNow && GUI.Button(new Rect(x, y, size.x, size.y), "20:00") && !_scene.Clock.IsPaused)
                _scene.Session.Tick(_scene.Clock.SecondsUntil(_scene.EconomySettings.sleepFromHour));
        }

        // Las misiones abiertas con su paso; las claves de texto se ven tal cual hasta que llegue Localization.
        private static string MissionLine(MissionSystem missions)
        {
            var line = "Misiones abiertas:";
            foreach (var mission in missions.Missions)
                if (missions.IsOpen(mission.Number)) line += $" {mission.Number} ({mission.Steps[missions.Step(mission.Number)].textKey})";
            return line == "Misiones abiertas:" ? "Misiones: ninguna abierta" : line;
        }

        // El recuento del día anterior (RF-14), en una línea.
        private static string DayLine(DaySummary day)
        {
            if (day == null) return "Recuento: a medianoche se cierra el día\n";
            return $"Día {day.Day}: {day.Visitors} visitantes, satisfacción {day.Satisfaction:P0}, caja +{day.Income} −{day.RationCost}" +
                   $"{(day.RationsPaid ? "" : " (comida básica)")}, faltó: {day.MissingNeed}, crías {day.Births.Count}{(day.LeveledUp ? ", ¡subió de nivel!" : "")}\n";
        }

        private static string Bar(float value)
        {
            var filled = Mathf.RoundToInt(value / 10f);
            return $"[{new string('#', filled)}{new string('.', 10 - filled)}] {value:0}";
        }
#endif
    }
}
