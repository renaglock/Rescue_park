using System.Collections.Generic;
using RescueRanch.Audio;
using RescueRanch.Core;
using RescueRanch.Missions;
using RescueRanch.Sanctuary;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace RescueRanch.Game
{
    /// Le cuenta a la música lo que pasa en la partida: escucha sus eventos y cambia el estado del MusicManager. Vive en Boot,
    /// junto a GameRoot, y también en la escena de prueba.
    [RequireComponent(typeof(MusicManager))]
    public sealed class GameMusic : MonoBehaviour
    {
        private const string SleepJingle = "jingle_dormir";
        private const string BirthJingle = "jingle_cria";
        private const string LevelJingle = "jingle_nivel";
        private const string MissionJingle = "jingle_mision";

        /// Las partituras que pide el juego por su nombre, aparte de las de MusicRules.
        public static readonly IReadOnlyList<string> Jingles = new[] { SleepJingle, BirthJingle, LevelJingle, MissionJingle };

        private SanctuarySession _session;
        // Al dormir pasan muchas horas en un cuadro. Los eventos solo marcan: LateUpdate cambia la pista una vez y pide los
        // jingles en orden (dormir, cría y nivel).
        private bool _changed, _slept, _born, _leveled;
        // Desde la mañana: el nivel nuevo espera a que callen los jingles, para que se oiga entrar su capa.
        private bool _raisesLevel;

        public MusicManager Manager { get; private set; }

        private void Awake() => Manager = GetComponent<MusicManager>();

        private void OnDisable() => Forget();

        // El navegador no deja sonar nada antes del primer clic o la primera tecla (musica.md, "Aguas Tibias"). Si el manager no espera,
        // al hacer clic la pista entra por la mitad, como si hubiera estado sonando.
        private void Start()
        {
            if (Application.platform != RuntimePlatform.WebGLPlayer) return;
            Manager.enabled = false;
            InputSystem.onAnyButtonPress.CallOnce(_ =>
            {
                if (Manager != null) Manager.enabled = true;
            });
        }

        /// El menú: su pista, y nada que escuchar.
        public void EnterMenu()
        {
            LeavePlace();
            Manager.State.Place = MusicPlace.Menu;
            Manager.Refresh();
        }

        /// Una escena que trae su propia pista, como el prólogo. Lo que sonaba calla primero: así la pista parte a todo volumen y
        /// no se pierden sus primeras notas en un fundido. La música del lugar vuelve con Enter o EnterMenu.
        public void EnterScene(string track)
        {
            Silence();
            Manager.State.Silent = false;
            Manager.State.Scene = track;
            Manager.Refresh();
        }

        /// Corta la música, como cuando se cierra el candado del prólogo. Vuelve al entrar a un lugar o a otra escena.
        public void Silence()
        {
            LeavePlace();
            Manager.State.Silent = true;
            Manager.Refresh();
        }

        /// Entra a un lugar con esta partida.
        public void Enter(SanctuarySession session, MusicPlace place)
        {
            LeavePlace();
            _session = session;
            session.Clock.HourChanged += OnHourChanged;
            session.Clock.SeasonChanged += OnSeasonChanged;
            session.Level.LevelChanged += OnLevelChanged;
            session.Missions.MissionCompleted += OnMissionCompleted;
            session.DayClosed += OnDayClosed;
            session.Slept += OnSlept;
            var state = Manager.State;
            (state.Place, state.Hour, state.Season, state.Level) = (place, session.Clock.Hour, session.Clock.Season, session.Level.Level);
            Manager.Refresh();
        }

        /// Entra o sale del modo edición.
        public void SetEditing(bool editing) => Manager.State.Editing = editing;

        /// Empieza o termina un rescate: su pista tapa la del bosque.
        public void SetRescue(bool rescuing)
        {
            if (Manager.State.Rescue == rescuing) return;
            Manager.State.Rescue = rescuing;
            Manager.Refresh();
        }

        // Lo que quedó a medias en el lugar anterior (el modo edición, un rescate, una escena, los jingles) no sigue en el nuevo. No
        // se llama Reset porque Unity corre sola la función con ese nombre al agregar el componente en el Editor.
        private void LeavePlace()
        {
            Forget();
            Manager.StopJingles();
            Manager.ForgetNewLevel();
            _changed = _slept = _born = _leveled = _raisesLevel = false;
            var state = Manager.State;
            (state.Editing, state.Management, state.Rescue, state.Scene, state.Silent) = (false, false, false, null, false);
        }

        private void Forget()
        {
            if (_session == null) return;
            _session.Clock.HourChanged -= OnHourChanged;
            _session.Clock.SeasonChanged -= OnSeasonChanged;
            _session.Level.LevelChanged -= OnLevelChanged;
            _session.Missions.MissionCompleted -= OnMissionCompleted;
            _session.DayClosed -= OnDayClosed;
            _session.Slept -= OnSlept;
            _session = null;
        }

        private void LateUpdate()
        {
            if (_changed) Manager.Refresh();
            if (_slept) Manager.PlayJingle(SleepJingle);
            if (_born) Manager.PlayJingle(BirthJingle);
            if (_leveled) Manager.PlayJingle(LevelJingle);
            _changed = _slept = _born = _leveled = false;
            if (!_raisesLevel || Manager.HasJingles) return;
            Manager.RaiseLevel(_session.Level.Level);
            _raisesLevel = false;
        }

        private void OnHourChanged(int hour)
        {
            Manager.State.Hour = hour;
            _changed = true;
            // La capa del nivel nuevo entra en la mañana (musica.md, "Capas por nivel del parque").
            if (hour == Manager.Library.Settings.morningHour) _raisesLevel = _session.Level.Level != Manager.State.Level;
        }

        private void OnSeasonChanged(Season season)
        {
            Manager.State.Season = season;
            _changed = true;
        }

        private void OnLevelChanged(int level) => _leveled = true;

        private void OnMissionCompleted(MissionData mission) => Manager.PlayJingle(MissionJingle);

        private void OnDayClosed(DaySummary day) => _born |= day.Births.Count > 0;

        private void OnSlept() => _slept = true;
    }
}
