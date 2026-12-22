using System.Collections.Generic;
using System.Linq;

namespace RescueRanch.EditorTools
{
    /// Una capa de la pista: su instrumento, desde qué nivel del parque suena y sus notas en orden.
    public sealed class ScoreLayer
    {
        public string Name { get; internal set; }
        public string Instrument { get; internal set; }
        /// Desde qué nivel del parque suena (1 = siempre).
        public int Level { get; internal set; } = 1;
        /// Si la melodía cambia de instrumento con la estación (musica.md, "Otros cambios").
        public bool Seasonal { get; internal set; }
        /// Cuánto suena frente a las demás capas, de 0 a 1.
        public float Volume { get; internal set; } = 1f;
        public List<ScoreNote> Notes { get; } = new List<ScoreNote>();
        public bool IsPercussion => Instrument == "percusion";

        /// La misma capa, tantos semitonos más arriba.
        internal ScoreLayer Raised(int semitones)
        {
            var raised = new ScoreLayer { Name = Name, Instrument = Instrument, Level = Level, Seasonal = Seasonal, Volume = Volume };
            raised.Notes.AddRange(Notes.Select(n => new ScoreNote(n.Pitch + semitones, n.Start, n.Length, n.Velocity, n.Chromatic)));
            return raised;
        }

        /// Ordena las notas y corta cada una donde la misma altura se vuelve a tocar: en una cuerda, la nota nueva calla a la
        /// anterior, y en MIDI el final de la primera apagaría a la segunda.
        internal void Tidy()
        {
            Notes.Sort((a, b) => a.Start != b.Start ? a.Start.CompareTo(b.Start) : a.Pitch.CompareTo(b.Pitch));
            var next = new Dictionary<int, float>();
            for (var i = Notes.Count - 1; i >= 0; i--)
            {
                var note = Notes[i];
                if (next.TryGetValue(note.Pitch, out var start))
                {
                    if (start <= note.Start)
                    {
                        Notes.RemoveAt(i);
                        continue;
                    }

                    if (note.End > start) Notes[i] = new ScoreNote(note.Pitch, note.Start, start - note.Start, note.Velocity, note.Chromatic);
                }

                next[note.Pitch] = note.Start;
            }
        }
    }
}
