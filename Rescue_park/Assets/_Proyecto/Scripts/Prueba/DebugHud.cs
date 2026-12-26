using RescueRanch.Game;
using RescueRanch.Inventory;
using RescueRanch.Missions;
using RescueRanch.Sanctuary;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRanch.Playtest
{
    /// Panel de depuración: los botones de prueba (abajo a la derecha) y, con F3, los datos de la partida. Solo existe en el Editor
    /// y en las builds de desarrollo; en la build final la clase queda vacía (no pasa por Localization: es solo para probar).
    public class DebugHud : MonoBehaviour
    {
        // Los campos quedan fuera del #if: así la escena se serializa igual en todas las builds.
        [SerializeField] private SanctuaryController _scene;
        [SerializeField] private EditModeController _editMode;
        [SerializeField] private MusicRoom _musicRoom;
        [SerializeField] private AutopilotRunner _autopilot;
        [Tooltip("El parque de muestra; vacío en el día 1")]
        [SerializeField] private SampleSession _sample;
        [SerializeField] private bool _visible;

        /// Si los datos se ven (F3). Se lee fuera del #if para que la build final, sin el panel, no avise que el campo sobra.
        public bool Visible => _visible;

#if UNITY_EDITOR
        private const string SampleParkPath = "Assets/_Proyecto/Escenas/Prueba.unity";
        private const string DayOnePath = "Assets/_Proyecto/Escenas/PruebaDiaUno.unity";
#endif
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Las velocidades del acelerador: ×1 es un día en 15 minutos.
        private static readonly float[] Speeds = { 1f, 10f, 60f, 240f };

        private GUIStyle _style;
        private UnlimitedCoins _coins;
        private DebugTriggers _triggers;

        private bool IsSamplePark => _sample != null;

        // El parque de muestra es para construir: parte con monedas ilimitadas.
        private void Start()
        {
            _coins = new UnlimitedCoins(_scene.Session.Wallet);
            _triggers = new DebugTriggers(_scene);
            if (IsSamplePark) _coins.Toggle();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame) _visible = !_visible;
        }

        private void OnGUI()
        {
            if (_scene.Session.Animals.Count == 0) return;
            // El modo edición tiene su panel, y detrás de la sala de música no se dibuja nada.
            if (_musicRoom.IsOpen || _editMode.IsEditing) return;
            Shortcuts();
            if (!_visible) return;
            TriggerButtons();
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(12, Screen.height / 45) };
            var clock = _scene.Session.Clock;
            var rabbit = _scene.Session.Animals[0];
            var minutes = (int)(clock.DayProgress * 24 * 60);
            var text =
                $"Monedas: {_scene.Session.Wallet.Coins}\n" +
                $"Día {clock.Day} ({clock.Season}) {minutes / 60:00}:{minutes % 60:00}{(clock.IsPaused ? "  [pausa]" : "")}  reloj ×{_scene.TimeScale}" +
                $"{(_scene.Session.CanSleepNow ? "  Ya puedes dormir" : "")}\n" +
                $"{rabbit.name}: comida {Bar(rabbit.food)}  agua {Bar(rabbit.water)}  diversión {Bar(rabbit.fun)}\n" +
                $"Felicidad {_scene.Session.Care.Happiness(_scene.Session.Animals[0]):0} ({_scene.Session.Care.MoodOf(_scene.Session.Animals[0])})  heces {_scene.Session.Cleaning.PoopsIn(rabbit.enclosureId)}  último cuidado: {_scene.LastCare}\n" +
                $"Nivel {_scene.Session.Level.Level}  atractivo {_scene.Session.Today.Attractiveness:0.#}  satisfechos {_scene.Session.Level.SatisfiedVisitors}\n" +
                $"Visitantes: {_scene.Session.Crowd.Visitors.Count} en el parque, {_scene.Session.Crowd.EnteredToday} de {_scene.Session.Crowd.ExpectedToday} hoy, satisfacción {_scene.Session.Today.Satisfaction:P0}" +
                $"{(_scene.Session.Today.MissingNeed != VisitorNeed.None ? $" (falta: {_scene.Session.Today.MissingNeed})" : "")}\n" +
                $"Mochila: bayas {_scene.Session.Forage.Backpack.Count(Forage.Berry)}  hierbas {_scene.Session.Forage.Backpack.Count(Forage.Herb)}  " +
                $"ramas {_scene.Session.Forage.Backpack.Count(Forage.Branch)}  piedras {_scene.Session.Forage.Backpack.Count(Forage.Stone)}  " +
                $"(arbusto: {_scene.Session.Forage.Forest.Available(Forage.Berry)} bayas)   {MissionLine(_scene.Session.Missions)}\n" +
                DayLine(_scene.Session.LastDay);
            text += "WASD camina · E cuida al animal más cercano (enfermo: a la clínica), limpia el recinto o duerme junto a la cama · B construye · F3 oculta esto";
            GUI.Label(new Rect(8, 8, Screen.width - 16, Screen.height - 16), text, _style);
        }

        // El acelerador y los atajos, abajo a la derecha.
        private void Shortcuts()
        {
            var size = new Vector2(Screen.height / 9f, Screen.height / 22f);
            var x = Screen.width - size.x * (Speeds.Length + 2) - 8;
            var y = Screen.height - size.y - 8;
            TestButtons(new Rect(x, y - size.y - 4, size.x * 2f, size.y));
            if (GUI.Button(new Rect(x, y, size.x, size.y), "Música")) _musicRoom.Toggle();
            x += size.x;
            foreach (var speed in Speeds)
            {
                if (GUI.Button(new Rect(x, y, size.x, size.y), $"×{speed}")) _scene.TimeScale = speed;
                x += size.x;
            }

            // Saltar a las 20:00 solo antes de esa hora: después saltaría al día siguiente y cerraría uno de paso.
            if (!_scene.Session.CanSleepNow && GUI.Button(new Rect(x, y, size.x, size.y), "20:00") && !_scene.Session.Clock.IsPaused)
                _scene.Session.Tick(_scene.Session.Clock.SecondsUntil(_scene.Session.Content.Economy.sleepFromHour));
        }

        // Un botón por cada cosa que se puede provocar, en columnas sobre los atajos.
        private void TriggerButtons()
        {
            var size = new Vector2(Screen.height / 4.5f, Screen.height / 24f);
            const int Rows = 10;
            for (var i = 0; i < _triggers.All.Count; i++)
            {
                var at = new Rect(Screen.width - size.x * (i / Rows + 1) - 8, Screen.height * 0.3f + size.y * (i % Rows), size.x, size.y);
                if (GUI.Button(at, _triggers.All[i].label)) _triggers.All[i].run();
            }
        }

        // La fila de arriba: monedas, piloto automático y la otra escena de prueba.
        private void TestButtons(Rect button)
        {
            if (GUI.Button(button, _coins.IsOn ? "Monedas: ilimitadas" : "Monedas: normales")) _coins.Toggle();
            button.x += button.width;
            // El piloto ordena el parque a su manera: solo juega partidas que empiezan de cero.
            if (!IsSamplePark && GUI.Button(button, _autopilot.IsOn ? "Simular: sí" : "Simular: no")) _autopilot.Toggle();
            button.x += button.width;
#if UNITY_EDITOR
            if (GUI.Button(button, IsSamplePark ? "Ir al día 1" : "Ir al parque"))
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(IsSamplePark ? DayOnePath : SampleParkPath,
                    new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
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
