using UnityEngine;

namespace RescueRanch.Audio
{
    /// Toca los efectos de sonido por el grupo Efectos del mezclador. Cada vista que suena lo recibe por el Inspector.
    [RequireComponent(typeof(AudioSource))]
    public sealed class SoundPlayer : MonoBehaviour
    {
        [Tooltip("Un clip por cada valor de Sfx, en el mismo orden")]
        [SerializeField] private AudioClip[] _clips;
        [Tooltip("Variación de tono al azar de los pasos, para que no suenen todos iguales")]
        [SerializeField] private float _pitchJitter = 0.06f;

        private AudioSource _source;
        // Los pasos van por su propia fuente: el tono al azar cambia toda la fuente, también lo que ya está sonando.
        private AudioSource _steps;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _steps = gameObject.AddComponent<AudioSource>();
            _steps.outputAudioMixerGroup = _source.outputAudioMixerGroup;
            _steps.playOnAwake = false;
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
