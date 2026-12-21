using System;
using System.Collections.Generic;
using System.Linq;

namespace RescueRanch.EditorTools
{
    /// Los controles de una partitura: lo que se puede revisar sin escucharla.
    public static class ScoreChecks
    {
        private const float Epsilon = 0.001f;
        private const int MaxMelodySpan = 18;
        private const int MaxLeap = 12;
        /// Cuántos pasos de la melodía tienen que ser chicos (una tercera mayor o menos).
        private const float MinSmooth = 0.75f;
        private const int SmallStep = 4;

        /// Los problemas de la partitura, en texto; vacío si está bien.
        public static IEnumerable<string> Problems(Score score) =>
            KeyProblems(score).Concat(RegisterProblems(score)).Concat(LengthProblems(score)).Concat(LoopProblems(score))
                .Concat(MelodyProblems(score)).Concat(ClashProblems(score));

        // Notas fuera del tono que no van marcadas con !.
        private static IEnumerable<string> KeyProblems(Score score)
        {
            var scale = MusicTheory.Scale(score.Key);
            foreach (var layer in Pitched(score))
                foreach (var note in layer.Notes.Where(n => !n.Chromatic && !scale.Contains(n.Pitch % 12)))
                    yield return $"{layer.Name}, {Where(score, note)}: la nota {note.Pitch} está fuera de {score.Key} y no lleva !";
        }

        private static IEnumerable<string> RegisterProblems(Score score)
        {
            foreach (var layer in score.Layers)
            {
                // Una melodía que cambia con la estación la tienen que poder tocar sus cuatro instrumentos.
                foreach (var name in layer.Instruments)
                {
                    var instrument = MusicInstruments.Get(name);
                    foreach (var note in layer.Notes.Where(n => n.Pitch < instrument.Low || n.Pitch > instrument.High))
                        yield return $"{layer.Name}, {Where(score, note)}: la nota {note.Pitch} no la toca {name}";
                }
            }
        }

        // Todas las capas miden lo mismo por construcción (los compases de la partitura): lo que puede fallar es que una nota se
        // pase del final, o que una capa quede vacía.
        private static IEnumerable<string> LengthProblems(Score score)
        {
            foreach (var layer in score.Layers)
            {
                if (layer.Notes.Count == 0) yield return $"{layer.Name}: no tiene ninguna nota";
                foreach (var note in layer.Notes.Where(n => n.End > score.Steps + Epsilon || n.Length <= 0f))
                    yield return $"{layer.Name}, {Where(score, note)}: la nota {note.Pitch} se pasa del final o no dura nada";
            }
        }

        // El último acorde tiene que llevar al primero: la misma fundamental, su quinta, su cuarta o su séptima menor.
        private static IEnumerable<string> LoopProblems(Score score)
        {
            if (!score.Loops) yield break;
            var first = score.Chords.First().First();
            var last = score.Chords.Last().Last();
            var step = (Root(last) - Root(first) + 12) % 12;
            if (step != 0 && step != 5 && step != 7 && step != 10) yield return $"el último acorde ({last}) no lleva al primero ({first})";
        }

        // Una melodía que se tararea: hasta una octava y media, casi siempre por pasos chicos y sin saltos de más de una octava.
        private static IEnumerable<string> MelodyProblems(Score score)
        {
            var melody = score.Layers.FirstOrDefault(l => l.Name == "melodia");
            if (!score.Loops) yield break;
            if (melody == null)
            {
                yield return "un loop tiene que tener una capa \"melodia\", sin tilde: sin ella no se revisa";
                yield break;
            }

            if (melody.Notes.Count == 0) yield break;
            var pitches = melody.Notes.Select(n => n.Pitch).ToArray();
            if (pitches.Max() - pitches.Min() > MaxMelodySpan) yield return $"la melodía abarca {pitches.Max() - pitches.Min()} semitonos (máximo {MaxMelodySpan})";
            // El salto del final al comienzo también cuenta: el loop pasa por ahí en cada vuelta.
            var leaps = pitches.Select((p, i) => Math.Abs(pitches[(i + 1) % pitches.Length] - p)).ToArray();
            // Un salto grande después de un respiro es el comienzo de otra frase: se canta sin problema.
            for (var i = 0; i < pitches.Length; i++)
            {
                var next = i + 1 < pitches.Length ? melody.Notes[i + 1].Start : melody.Notes[0].Start + score.Steps;
                if (leaps[i] > MaxLeap && next - melody.Notes[i].End < Epsilon)
                    yield return $"{Where(score, melody.Notes[i])}: la melodía salta {leaps[i]} semitonos sin respirar (máximo {MaxLeap})";
            }

            var smooth = leaps.Count(l => l <= SmallStep) / (float)leaps.Length;
            if (smooth < MinSmooth) yield return $"solo el {smooth:P0} de la melodía va por pasos chicos (mínimo {MinSmooth:P0})";
        }

        // En los tiempos fuertes, la melodía y el contracanto no pueden chocar a un tono o a un semitono.
        private static IEnumerable<string> ClashProblems(Score score)
        {
            var melody = score.Layers.FirstOrDefault(l => l.Name == "melodia");
            var counter = score.Layers.FirstOrDefault(l => l.Name == "contracanto");
            if (melody == null || counter == null) yield break;
            var strong = score.BeatsPerBar == 3 ? score.StepsPerBar : score.StepsPerBar / 2;
            for (var step = 0; step < score.Steps; step += strong)
            {
                var a = Sounding(melody, step);
                var b = Sounding(counter, step);
                if (a == null || b == null) continue;
                var apart = Math.Abs(a.Value.Pitch - b.Value.Pitch);
                if (apart == 1 || apart == 2 || apart % 12 == 1 || apart % 12 == 11)
                    yield return $"{Where(score, b.Value)}: la melodía ({a.Value.Pitch}) choca con el contracanto ({b.Value.Pitch})";
            }
        }

        private static int Root(string chord) => MusicTheory.Chord(chord.TrimEnd('!')).tones[0];

        private static ScoreNote? Sounding(ScoreLayer layer, float step)
        {
            foreach (var note in layer.Notes)
                if (note.Start <= step + Epsilon && note.End > step + Epsilon) return note;
            return null;
        }

        private static IEnumerable<ScoreLayer> Pitched(Score score) => score.Layers.Where(l => !l.IsPercussion);

        private static string Where(Score score, ScoreNote note) => $"compás {(int)(note.Start / score.StepsPerBar) + 1}";
    }
}
