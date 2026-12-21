using System;
using RescueRanch.Core;
using UnityEngine;

namespace RescueRanch.Audio
{
    /// Una capa de una pista: su clip y desde qué nivel del parque suena.
    [Serializable]
    public sealed class MusicLayer
    {
        [SerializeField] private string _name;
        [Tooltip("Desde qué nivel del parque suena (1 = siempre)")]
        [SerializeField] private int _level = 1;
        [Tooltip("Un clip, o cuatro si el instrumento cambia con la estación (primavera, verano, otoño e invierno)")]
        [SerializeField] private AudioClip[] _clips;

        public MusicLayer(string name, int level, AudioClip[] clips)
        {
            _name = name;
            _level = level;
            _clips = clips;
        }

        public string Name => _name;
        public int Level => _level;
        /// Si el instrumento cambia con la estación.
        public bool Seasonal => _clips.Length > 1;

        /// El clip que suena en esa estación.
        public AudioClip Clip(Season season) => Seasonal ? _clips[(int)season] : _clips[0];
    }
}
