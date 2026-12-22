using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RescueRanch.Audio
{
    /// Todas las pistas del juego (Datos/Musica.asset). El nombre de cada una es el de su partitura.
    public sealed class MusicLibrary : ScriptableObject
    {
        [SerializeField] private MusicTrack[] _tracks;
        [SerializeField] private MusicSettings _settings = new MusicSettings();

        public IReadOnlyList<MusicTrack> Tracks => _tracks;
        /// Las horas y los tiempos de la música.
        public MusicSettings Settings => _settings;

        /// La pista de esa partitura; null si no está, y entonces el juego sigue en silencio.
        public MusicTrack Find(string score) => _tracks.FirstOrDefault(t => t != null && t.name == score);

        /// Cambia las pistas: lo usan el generador y las pruebas.
        public void Set(IEnumerable<MusicTrack> tracks) => _tracks = tracks.ToArray();
    }
}
