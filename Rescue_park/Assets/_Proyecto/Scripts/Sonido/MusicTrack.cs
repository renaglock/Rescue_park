using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RescueRanch.Audio
{
    /// Una pista de música, un jingle o un motivo: su tempo, su compás y sus capas. Los arma Rescue Ranch > Conectar música.
    public sealed class MusicTrack : ScriptableObject
    {
        [SerializeField] private string _title;
        [Tooltip("Negras por minuto")]
        [SerializeField] private float _tempo;
        [SerializeField] private int _beatsPerBar;
        [SerializeField] private int _beatUnit;
        [SerializeField] private bool _loops;
        [SerializeField] private MusicLayer[] _layers;

        public string Title => _title;
        public float Tempo => _tempo;
        public bool Loops => _loops;
        public IReadOnlyList<MusicLayer> Layers => _layers;

        /// Lo que dura un compás. Los cambios de pista esperan su final.
        public double BarSeconds => _beatsPerBar * 4.0 / _beatUnit * 60.0 / _tempo;

        /// Llena la pista: lo usan el generador y las pruebas.
        public void Set(string title, float tempo, int beatsPerBar, int beatUnit, bool loops, IEnumerable<MusicLayer> layers)
        {
            _title = title;
            _tempo = tempo;
            _beatsPerBar = beatsPerBar;
            _beatUnit = beatUnit;
            _loops = loops;
            _layers = layers.ToArray();
        }
    }
}
