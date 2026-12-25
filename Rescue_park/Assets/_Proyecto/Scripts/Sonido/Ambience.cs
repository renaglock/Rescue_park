using System;
using RescueRanch.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace RescueRanch.Audio
{
    /// El ambiente de la escena: pájaros, grillos, viento y agua suenan a la vez y solo cambia su volumen (AmbienceRules).
    public sealed class Ambience : MonoBehaviour
    {
        // Buscar el agua recorre las casillas de alrededor: no hace falta en cada cuadro.
        private const float SecondsBetweenLooks = 0.25f;
        // Lo que dura el fundido de la pantalla (SceneFader).
        private const float LeaveSeconds = 0.3f;

        [SerializeField] private AudioClip _birds;
        [SerializeField] private AudioClip _crickets;
        [SerializeField] private AudioClip _wind;
        [SerializeField] private AudioClip _water;
        [SerializeField] private AudioMixerGroup _group;
        [Tooltip("Quién oye: el jugador")]
        [SerializeField] private Transform _listener;
        [Tooltip("A balancear: el volumen de cada ambiente cuando suena entero")]
        [SerializeField, Range(0f, 1f)] private float _volume = 0.35f;
        [Tooltip("Cuánto demora en entrar o salir un ambiente")]
        [SerializeField] private float _fadeSeconds = 2f;

        private AudioSource _birdsSource, _cricketsSource, _windSource, _waterSource;
        private GameClock _clock;
        private Func<int, int, bool> _isWater;
        private AmbienceMix _target;
        private float _wait;
        private bool _leaving;

        /// Cuánto suena ahora cada uno, sin el volumen general.
        public AmbienceMix Playing => new AmbienceMix(_birdsSource.volume / _volume, _cricketsSource.volume / _volume, _windSource.volume / _volume, _waterSource.volume / _volume);

        /// Conecta el reloj y en qué casillas hay agua.
        public void Bind(GameClock clock, Func<int, int, bool> isWater)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _isWater = isWater ?? throw new ArgumentNullException(nameof(isWater));
        }

        private void Awake() => (_birdsSource, _cricketsSource, _windSource, _waterSource) = (Loop(_birds), Loop(_crickets), Loop(_wind), Loop(_water));

        private AudioSource Loop(AudioClip clip)
        {
            var source = gameObject.AddComponent<AudioSource>();
            (source.clip, source.loop, source.volume, source.outputAudioMixerGroup) = (clip, true, 0f, _group);
            source.Play();
            return source;
        }

        private void OnEnable() => AudioSettings.OnAudioConfigurationChanged += OnAudioReset;

        private void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= OnAudioReset;

        // Al conectar unos audífonos Unity corta todo lo que sonaba.
        private void OnAudioReset(bool deviceChanged)
        {
            foreach (var source in new[] { _birdsSource, _cricketsSource, _windSource, _waterSource }) source.Play();
        }

        /// Se va de la escena: calla junto con el fundido de la pantalla.
        public void Leave() => (_leaving, _target) = (true, default);

        private void Update()
        {
            if (_clock == null) return;
            if (!_leaving && (_wait -= Time.unscaledDeltaTime) <= 0f)
            {
                _wait = SecondsBetweenLooks;
                _target = AmbienceRules.Mix(_clock.Hour, _clock.Season, AmbienceRules.WaterDistance(_listener.position, _isWater));
            }

            var step = _volume * Time.unscaledDeltaTime / Mathf.Max(0.01f, _leaving ? LeaveSeconds : _fadeSeconds);
            Fade(_birdsSource, _target.Birds, step);
            Fade(_cricketsSource, _target.Crickets, step);
            Fade(_windSource, _target.Wind, step);
            Fade(_waterSource, _target.Water, step);
        }

        private void Fade(AudioSource source, float level, float step) => source.volume = Mathf.MoveTowards(source.volume, level * _volume, step);
    }
}
