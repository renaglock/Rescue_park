using System;
using System.Linq;
using RescueRanch.Audio;
using RescueRanch.Core;
using RescueRanch.Game;
using UnityEngine;

namespace RescueRanch.Playtest
{
    /// La sala de música: para escuchar cada pista y cambiar sus capas, la hora, la estación y el nivel. Se abre con el botón
    /// "Música" del panel de depuración (F3), así que tampoco existe en la build final.
    public sealed class MusicRoom : MonoBehaviour
    {
        // Fuera del #if: así la escena se serializa igual en todas las builds.
        [SerializeField] private GameMusic _music;
        [SerializeField] private SanctuaryController _scene;
        [SerializeField] private bool _open;

        /// Si la sala está abierta.
        public bool IsOpen => _open;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private const int Columns = 4;
        // Lo más corto que esto suena encima de la música, como en el juego; lo demás, en su lugar.
        private const float ShortSeconds = 10f;
        private static readonly string[] SeasonLabels = { "Primavera", "Verano", "Otoño", "Invierno" };

        private MusicManager Manager => _music.Manager;

        /// Abre o cierra la sala. Mientras está abierta el reloj se detiene, para que la hora no cambie la pista sola; al cerrarla, la
        /// música vuelve a seguir al juego.
        public void Toggle()
        {
            _open = !_open;
            _scene.Session.Clock.IsPaused = _open || _scene.Session.SummaryOpen;
            // Con la sala abierta no se entra al modo edición, que también detiene el reloj: se pisarían.
            var player = _scene.Controls.FindActionMap("Jugador", true);
            if (_open)
            {
                player.Disable();
                return;
            }

            player.Enable();
            Manager.Muted.Clear();
            _music.Enter(_scene.Session, MusicPlace.Park);
        }

        private void OnGUI()
        {
            if (!_open) return;
            var skin = GUI.skin;
            skin.label.fontSize = skin.button.fontSize = skin.toggle.fontSize = Mathf.Max(11, Screen.height / 50);
            GUILayout.BeginArea(new Rect(Screen.width * 0.05f, Screen.height * 0.05f, Screen.width * 0.9f, Screen.height * 0.9f), skin.box);
            GUILayout.Label(NowPlaying(Manager));
            Tracks(Manager);
            Layers(Manager);
            GameState(Manager);
            if (GUILayout.Button("Cerrar y volver a la música del juego")) Toggle();
            GUILayout.EndArea();
        }

        private static string NowPlaying(MusicManager music)
        {
            if (music.Playing == null) return "Nada";
            var bar = (AudioSettings.dspTime - music.StartTime.Value) / music.Playing.BarSeconds;
            return $"Suena {music.Playing.Title} · {music.Playing.Tempo:0} bpm · compás {Math.Floor(bar) + 1:0}" + (music.Coming == null ? "" : $" · viene {music.Coming.Title} al terminar el compás");
        }

        private static void Tracks(MusicManager music)
        {
            var tracks = music.Library.Tracks;
            for (var i = 0; i < tracks.Count; i += Columns)
            {
                GUILayout.BeginHorizontal();
                foreach (var track in tracks.Skip(i).Take(Columns))
                    if (GUILayout.Button(track.Title, GUILayout.Width(Screen.width * 0.9f / Columns - 8f))) Listen(music, track);
                GUILayout.EndHorizontal();
            }
        }

        private static void Listen(MusicManager music, MusicTrack track)
        {
            if (track.name.StartsWith("motivo_", StringComparison.Ordinal))
            {
                music.PlayStinger(track.name);
                return;
            }

            if (!track.Loops && track.Layers[0].Clip(Season.Spring).length < ShortSeconds)
            {
                music.PlayJingle(track.name);
                return;
            }

            music.State.Scene = track.name;
            music.Refresh();
        }

        private static void Layers(MusicManager music)
        {
            if (music.Playing == null) return;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Capas:", GUILayout.ExpandWidth(false));
            foreach (var layer in music.Playing.Layers)
            {
                var on = !music.Muted.Contains(layer.Name);
                if (GUILayout.Toggle(on, $"{layer.Name} (nivel {layer.Level})", GUILayout.ExpandWidth(false)) == on) continue;
                if (on) music.Muted.Add(layer.Name);
                else music.Muted.Remove(layer.Name);
            }

            GUILayout.EndHorizontal();
        }

        // Lo mismo que cambia el juego, a mano. La hora solo se nota al soltar la pista elegida: se vuelve a la del parque.
        private static void GameState(MusicManager music)
        {
            var state = music.State;
            GUILayout.Label($"Nivel {state.Level}");
            state.Level = Mathf.RoundToInt(GUILayout.HorizontalSlider(state.Level, 1, 5));
            GUILayout.Label($"Hora {state.Hour}:00 (mueve la hora para escuchar las pistas del parque)");
            var hour = Mathf.RoundToInt(GUILayout.HorizontalSlider(state.Hour, 0, 23));
            var season = GUILayout.Toolbar((int)state.Season, SeasonLabels);
            GUILayout.BeginHorizontal();
            var editing = GUILayout.Toggle(state.Editing, "Modo edición");
            state.Management = GUILayout.Toggle(state.Management, "Vista de gestión");
            var rescue = GUILayout.Toggle(state.Rescue, "Rescate");
            GUILayout.EndHorizontal();
            if (hour == state.Hour && season == (int)state.Season && editing == state.Editing && rescue == state.Rescue) return;
            if (hour != state.Hour || rescue != state.Rescue) state.Scene = null;
            (state.Hour, state.Season, state.Editing, state.Rescue) = (hour, (Season)season, editing, rescue);
            music.Refresh();
        }
#endif
    }
}
