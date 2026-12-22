using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace RescueRanch.Audio
{
    /// Toca la música del juego y la cambia según lo que pasa (docs/musica.md). No sabe nada de la partida: quien la conoce le
    /// cambia State y llama a Refresh. Las pistas se cambian al terminar el compás y se cruzan.
    public sealed class MusicManager : MonoBehaviour
    {
        // Lo que necesita el audio para dejar programadas todas las capas antes de que partan.
        private const double ScheduleMargin = 0.1;

        [SerializeField] private MusicLibrary _library;
        [SerializeField] private AudioMixerGroup _group;

        private readonly List<MusicDeck> _leaving = new List<MusicDeck>();
        private readonly Queue<AudioClip> _waiting = new Queue<AudioClip>();
        private Func<MusicLayer, float> _layerVolume;
        private MusicDeck _current;
        // La que viene: se está cargando o espera el final del compás.
        private MusicDeck _next;
        private AudioSource _jingle;
        private float _master = 1f;
        private float _duck = 1f;
        private float _duckUntil;
        // El nivel recién ganado, hasta que se escuche entera alguna de sus capas; 0 si no hay ninguno.
        private int _newLevel;

        /// Lo que la música sabe del juego. Después de cambiar de lugar, de hora, de estación o de escena hay que llamar a Refresh.
        public MusicState State { get; } = new MusicState();
        public MusicLibrary Library => _library;
        private MusicSettings Settings => _library.Settings;

        /// La pista que suena; null si no hay ninguna.
        public MusicTrack Playing => _current?.Track;
        /// La que espera el final del compás; null si no hay cambio en camino.
        public MusicTrack Coming => _next?.Track;
        /// Las capas de la pista que suena, en el orden de MusicTrack.Layers.
        public IReadOnlyList<AudioSource> Sources => _current?.Sources ?? Array.Empty<AudioSource>();
        /// Cuándo partió la pista que suena y cuándo parte la que viene, en el reloj del audio.
        public double? StartTime => _current?.StartTime;
        public double? ComingStartTime => _next?.StartTime;
        /// Si suena un jingle o hay alguno esperando.
        public bool HasJingles => _jingle.isPlaying || _waiting.Count > 0;

        /// Las capas que la sala de música (F3) apagó a mano.
        public ISet<string> Muted { get; } = new HashSet<string>();

        private IEnumerable<MusicDeck> Decks => _leaving.Append(_current).Append(_next).Where(d => d != null);

        /// Arma el manager sin escena; lo usan las pruebas.
        public void Set(MusicLibrary library, AudioMixerGroup group)
        {
            _library = library;
            _group = group;
        }

        private void Awake()
        {
            _layerVolume = LayerVolume;
            _jingle = gameObject.AddComponent<AudioSource>();
            _jingle.playOnAwake = false;
        }

        private void OnEnable() => AudioSettings.OnAudioConfigurationChanged += OnAudioReset;

        private void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= OnAudioReset;

        private void Start()
        {
            _jingle.outputAudioMixerGroup = _group;
            // Los jingles y los motivos suenan en el momento: se cargan antes.
            foreach (var track in _library.Tracks.Where(t => !t.Loops)) ClipOf(track).LoadAudioData();
        }

        /// Revisa qué pista toca ahora. Si cambió, la carga y la deja lista para el próximo compás.
        public void Refresh()
        {
            var name = MusicRules.Track(State, Settings);
            if (name == null)
            {
                Silence();
                return;
            }

            var track = Find(name);
            if (track == null) return;
            if (_next != null)
            {
                if (_next.Plays(track, State.Season)) return;
                _next.Stop(Decks);
                _next = null;
            }

            // Si volvió a pedir la que ya suena, no hay nada que cambiar.
            if (_current != null && _current.Plays(track, State.Season) && !_current.IsOver) return;
            // Sin otra pista con la que cruzarse, parte a todo volumen: con el fundido se perderían sus primeras notas.
            _next = new MusicDeck(track, State.Season, gameObject, _group, l => l.Level == _newLevel ? 0f : LayerVolume(l), _current == null ? 1f : 0f)
            {
                FadeSeconds = Settings.trackFade
            };
        }

        /// El parque se escucha desde ahora en su nivel nuevo: la capa que gana entra de a poco, en la pista de ahora o en la
        /// primera que la tenga.
        public void RaiseLevel(int level) => State.Level = _newLevel = level;

        /// En otro lugar todas las capas entran con su pista: ya no hay un nivel recién ganado.
        public void ForgetNewLevel() => _newLevel = 0;

        /// Un jingle: la música casi desaparece mientras suena. Si hay otro sonando, espera su turno.
        public void PlayJingle(string score)
        {
            var track = Find(score);
            if (track != null) _waiting.Enqueue(ClipOf(track));
        }

        /// Calla el jingle que suena y los que esperan: en otro lugar ya no vienen al caso.
        public void StopJingles()
        {
            _waiting.Clear();
            _jingle.Stop();
            _duckUntil = 0f;
        }

        /// Un remate de comedia: suena en el momento, encima de todo, y la música baja a la mitad un rato.
        public void PlayStinger(string score)
        {
            var track = Find(score);
            if (track == null) return;
            _jingle.PlayOneShot(ClipOf(track));
            Duck(Settings.stingerVolume, Settings.stingerSeconds);
        }

        // Una pista que falta nunca corta el juego: avisa y sigue lo que suena.
        private MusicTrack Find(string score)
        {
            var track = _library.Find(score);
            if (track == null) Debug.LogWarning($"[MusicManager] No está la pista {score}: sigue la que suena");
            return track;
        }

        // Un jingle no cambia con la estación ni tiene capas: es un solo clip.
        private static AudioClip ClipOf(MusicTrack track) => track.Layers[0].Clip(Season.Spring);

        private float LayerVolume(MusicLayer layer) => Muted.Contains(layer.Name) ? 0f : MusicRules.LayerVolume(layer, State);

        private void Duck(float volume, float seconds)
        {
            // Dos a la vez: manda el que más la baja, y dura hasta que termine el último.
            _duck = Time.unscaledTime < _duckUntil ? Mathf.Min(_duck, volume) : volume;
            _duckUntil = Mathf.Max(_duckUntil, Time.unscaledTime + seconds);
        }

        private void Silence()
        {
            _next?.Stop(Decks);
            _next = null;
            if (_current == null) return;
            _current.FadeSeconds = Settings.silenceFade;
            _leaving.Add(_current);
            _current = null;
        }

        // Al conectar unos audífonos, Unity puede reiniciar el audio y corta todo lo que sonaba: la pista parte de nuevo.
        private void OnAudioReset(bool deviceChanged)
        {
            if (_current == null && _next == null) return;
            foreach (var deck in Decks.ToList()) deck.Stop(Array.Empty<MusicDeck>());
            _leaving.Clear();
            (_current, _next) = (null, null);
            Refresh();
        }

        private void Update()
        {
            AdvanceNext();
            if (_waiting.Count > 0 && !_jingle.isPlaying)
            {
                _jingle.clip = _waiting.Dequeue();
                _jingle.Play();
                Duck(Settings.jingleVolume, _jingle.clip.length);
            }

            // Mientras quede un jingle esperando, la música no asoma entre uno y otro.
            var goal = (Time.unscaledTime < _duckUntil || _waiting.Count > 0 ? _duck : 1f) * (State.Management ? Settings.managementVolume : 1f);
            _master = Mathf.MoveTowards(_master, goal, Step(Settings.duckFade));
            var layerStep = Step(Settings.editFade);
            var newLevelStep = Step(Settings.levelFade);
            _current?.Fade(1f, Step(_current.FadeSeconds), _layerVolume, layerStep, _newLevel, newLevelStep, _master);
            if (_current != null && _current.HasHeard(_newLevel)) _newLevel = 0;
            for (var i = _leaving.Count - 1; i >= 0; i--)
            {
                _leaving[i].Fade(0f, Step(_leaving[i].FadeSeconds), _layerVolume, layerStep, _newLevel, newLevelStep, _master);
                if (!_leaving[i].IsSilent) continue;
                _leaving[i].Stop(Decks);
                _leaving.RemoveAt(i);
            }
        }

        // Cuánto avanza en este cuadro un fundido que dura eso. Un fundido en 0 es inmediato.
        private static float Step(float seconds) => Time.unscaledDeltaTime / Mathf.Max(0.001f, seconds);

        // Programa la pista que viene cuando termina de cargar, y cuando le llega la hora la pone en lugar de la que suena.
        private void AdvanceNext()
        {
            if (_next == null) return;
            var now = AudioSettings.dspTime;
            if (_next.StartTime == null && _next.IsLoaded)
                _next.Schedule(_current == null ? now + ScheduleMargin : MusicRules.NextBar(now, _current.StartTime.Value, _current.Track.BarSeconds, ScheduleMargin), _master);
            else if (_next.Failed)
            {
                Debug.LogWarning($"[MusicManager] No se pudo cargar {_next.Track.name}: sigue la que suena");
                _next.Stop(Decks);
                _next = null;
            }
            else if (_next.StartTime <= now)
            {
                if (_current != null) _leaving.Add(_current);
                (_current, _next) = (_next, null);
            }
        }
    }
}
