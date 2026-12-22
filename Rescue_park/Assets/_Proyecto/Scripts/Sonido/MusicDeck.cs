using System.Collections.Generic;
using System.Linq;
using RescueRanch.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace RescueRanch.Audio
{
    /// Una pista sonando: un AudioSource por capa, todos programados para el mismo instante, así que nunca se desfasan.
    internal sealed class MusicDeck
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // Los clips mono se guardan 3 dB más fuertes, porque Unity los baja al centrarlos (MusicMix.ForUnity). El navegador no los baja.
        private const float MonoGain = 0.7071f;
#else
        private const float MonoGain = 1f;
#endif

        private readonly List<AudioSource> _sources = new List<AudioSource>();
        private readonly float[] _layerVolumes;
        private float _volume;

        /// layerVolume y volume dicen cuánto suenan al partir cada capa y la pista entera.
        public MusicDeck(MusicTrack track, Season season, GameObject host, AudioMixerGroup group, System.Func<MusicLayer, float> layerVolume, float volume)
        {
            Track = track;
            Season = season;
            _volume = volume;
            _layerVolumes = track.Layers.Select(layerVolume).ToArray();
            foreach (var layer in track.Layers)
            {
                var source = host.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.outputAudioMixerGroup = group;
                source.clip = layer.Clip(season);
                source.loop = track.Loops;
                source.volume = 0f;
                source.clip.LoadAudioData();
                _sources.Add(source);
            }
        }

        public MusicTrack Track { get; }
        public Season Season { get; }
        /// Lo que tarda en entrar o en irse.
        public float FadeSeconds { get; set; }
        public IReadOnlyList<AudioSource> Sources => _sources;
        /// Cuándo parte, en el reloj del audio; null si todavía no se programa.
        public double? StartTime { get; private set; }
        public bool IsLoaded => Count(AudioDataLoadState.Loaded) == _sources.Count;
        public bool Failed => Count(AudioDataLoadState.Failed) > 0;
        public bool IsSilent => _volume <= 0f;
        /// Si es una pista que no se repite y ya terminó.
        public bool IsOver => !Track.Loops && StartTime != null && !_sources[0].isPlaying;

        /// Si es esta pista, con los instrumentos de esa estación.
        public bool Plays(MusicTrack track, Season season) => Track == track && (Season == season || !Track.Layers.Any(l => l.Seasonal));

        /// Si alguna capa de ese nivel ya suena entera.
        public bool HasHeard(int level)
        {
            for (var i = 0; i < _layerVolumes.Length; i++)
                if (Track.Layers[i].Level == level && _layerVolumes[i] >= 1f) return true;
            return false;
        }

        // Se pregunta en cada cuadro mientras la pista espera: un for y no LINQ, para no pedir memoria.
        private int Count(AudioDataLoadState state)
        {
            var count = 0;
            for (var i = 0; i < _sources.Count; i++)
                if (_sources[i].clip.loadState == state) count++;
            return count;
        }

        /// Programa todas las capas para el mismo instante del reloj del audio, ya con su volumen. Se puede cambiar mientras no parta.
        public void Schedule(double time, float master)
        {
            StartTime = time;
            SetVolumes(master);
            foreach (var source in _sources) source.PlayScheduled(time);
        }

        /// Acerca el volumen de la pista y el de cada capa a lo que tienen que sonar. Los pasos dicen cuánto avanza cada fundido
        /// en este cuadro, de 0 a 1; las capas de newLevel, el nivel recién ganado, tienen el suyo.
        public void Fade(float target, float step, System.Func<MusicLayer, float> layerVolume, float layerStep, int newLevel, float newLevelStep, float master)
        {
            _volume = Mathf.MoveTowards(_volume, target, step);
            for (var i = 0; i < _layerVolumes.Length; i++) _layerVolumes[i] = Mathf.MoveTowards(_layerVolumes[i], layerVolume(Track.Layers[i]), Track.Layers[i].Level == newLevel ? newLevelStep : layerStep);
            SetVolumes(master);
        }

        // En un cruce de rectas las dos pistas bajan a la mitad al medio y se oye un hoyo; con el seno, la suma no cambia.
        private void SetVolumes(float master)
        {
            for (var i = 0; i < _sources.Count; i++)
                _sources[i].volume = Mathf.Sin(_volume * Mathf.PI / 2f) * _layerVolumes[i] * master * (_sources[i].clip.channels == 1 ? MonoGain : 1f);
        }

        /// Corta la pista y suelta la memoria de sus clips, menos los que sigue usando otra de las que están sonando.
        public void Stop(IEnumerable<MusicDeck> others)
        {
            var used = others.Where(o => o != this).SelectMany(o => o._sources).Select(s => s.clip).ToList();
            foreach (var source in _sources)
            {
                source.Stop();
                if (!used.Contains(source.clip)) source.clip.UnloadAudioData();
                Object.Destroy(source);
            }
        }
    }
}
