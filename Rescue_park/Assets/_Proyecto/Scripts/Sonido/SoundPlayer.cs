using UnityEngine;

namespace RescueRanch.Audio
{
    /// Toca los efectos de sonido por el grupo Efectos del mezclador. Cada vista que suena lo recibe por el Inspector.
    [RequireComponent(typeof(AudioSource))]
    public sealed class SoundPlayer : MonoBehaviour
    {
        [Tooltip("Un clip por cada valor de Sfx, en el mismo orden")]
        [SerializeField] private AudioClip[] _clips;
        [Tooltip("Variación de tono al azar, para que los pasos no suenen todos iguales")]
        [SerializeField] private float _pitchJitter = 0.06f;

        private AudioSource _source;

        private void Awake() => _source = GetComponent<AudioSource>();

        public void Play(Sfx sound, float volume = 1f)
        {
            var index = (int)sound;
            if (_clips == null || index >= _clips.Length || _clips[index] == null) return;
            _source.pitch = 1f + Random.Range(-_pitchJitter, _pitchJitter);
            _source.PlayOneShot(_clips[index], volume);
        }
    }
}
