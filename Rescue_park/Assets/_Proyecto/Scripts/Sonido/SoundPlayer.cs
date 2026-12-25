using System.Collections.Generic;
using UnityEngine;

namespace RescueRanch.Audio
{
    /// Toca los efectos de sonido por el grupo Efectos del mezclador. Cada vista que suena lo recibe por el Inspector.
    [RequireComponent(typeof(AudioSource))]
    public sealed class SoundPlayer : MonoBehaviour
    {
        [Tooltip("Un clip por cada valor de Sfx, en el mismo orden")]
        [SerializeField] private AudioClip[] _clips;
        [Tooltip("La voz de cada especie; el nombre del clip es su id")]
        [SerializeField] private AudioClip[] _voices;
        [Tooltip("Variación de tono al azar de los pasos, para que no suenen todos iguales")]
        [SerializeField] private float _pitchJitter = 0.06f;

        private readonly Dictionary<string, AudioClip> _voiceOf = new Dictionary<string, AudioClip>();
        private AudioSource _source;
        // Los pasos van por su propia fuente: el tono al azar cambia toda la fuente, también lo que ya está sonando.
        private AudioSource _steps;
        // Una sola voz a la vez: cuidar varias veces seguidas no las amontona.
        private AudioSource _speaker;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _steps = AddSource();
            _speaker = AddSource();
            if (_voices == null) return;
            foreach (var voice in _voices)
                if (voice != null) _voiceOf[voice.name] = voice;
        }

        private AudioSource AddSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.outputAudioMixerGroup = _source.outputAudioMixerGroup;
            source.playOnAwake = false;
            return source;
        }

        /// La voz de esa especie. El okapi no tiene: no se le oye (musica.md).
        public void PlayVoice(string speciesId, float volume = 1f)
        {
            if (!_voiceOf.TryGetValue(speciesId, out var voice)) return;
            (_speaker.clip, _speaker.volume) = (voice, volume);
            _speaker.Play();
        }

        public void Play(Sfx sound, float volume = 1f)
        {
            var index = (int)sound;
            if (_clips == null || index >= _clips.Length || _clips[index] == null) return;
            if (sound != Sfx.Step)
            {
                _source.PlayOneShot(_clips[index], volume);
                return;
            }

            _steps.pitch = 1f + Random.Range(-_pitchJitter, _pitchJitter);
            _steps.PlayOneShot(_clips[index], volume);
        }
    }
}
