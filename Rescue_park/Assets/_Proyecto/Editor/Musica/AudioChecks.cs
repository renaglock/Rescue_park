using System;
using System.Collections.Generic;
using System.Linq;

namespace RescueRanch.EditorTools
{
    /// Los oídos: lo que se puede medir de un sonido ya hecho. Las metas están en MusicTargets.
    public static class AudioChecks
    {
        private const double NoteWindowSeconds = 0.35;
        private const double ShortestWindowSeconds = 0.1;
        // Bajo esta altura dos notas vecinas quedan muy juntas para separarlas en un tercio de segundo: se miran sus armónicos.
        private const double LowHz = 200;
        private const int LowHarmonics = 4;
        // 50 ms a cada lado de la unión.
        private const int SeamWindow = SynthVoices.Rate / 20;
        // Entre dos silencios cualquier salto es enorme: bajo esto no se oye.
        private const float InaudibleStep = 0.001f;

        /// Lo que se midió de una pista, para el informe.
        public sealed class Report
        {
            public double Lufs { get; internal set; }
            public double TruePeak { get; internal set; }
            /// El salto entre la última muestra y la primera, frente a los que tiene cerca.
            public double Seam { get; internal set; }
            /// Qué parte de las notas de la partitura se encuentra en la toma peor, de 0 a 1. Null si no se midió, porque la pista
            /// llegó ya mezclada.
            public double? NotesFound { get; internal set; }
            /// Cuánto sobresale la melodía del resto mientras canta, en LU. Null si no se midió o si va sola.
            public double? MelodyLift { get; internal set; }
            public List<string> Problems { get; } = new List<string>();
        }

        /// Revisa una pista ya armada: sus archivos y cada una de sus tomas.
        public static Report Check(MusicBuild build, int rate, MusicTargets targets)
        {
            var (score, mix) = (build.Score, build.FullMix);
            var report = new Report { Lufs = Loudness.Integrated(mix, rate), TruePeak = Loudness.TruePeak(mix) };
            void Fail(bool wrong, string problem)
            {
                if (wrong) report.Problems.Add(problem);
            }

            var target = targets.LufsOf(score);
            Fail(Math.Abs(report.Lufs - target) > targets.LufsTolerance, $"suena a {report.Lufs:0.0} LUFS y la meta es {target:0.0}");
            Fail(report.TruePeak > targets.MaxTruePeak, $"el pico real es {report.TruePeak:0.0} dBTP (máximo {targets.MaxTruePeak:0.0})");
            var silence = MusicMix.StartOf(mix) * 1000.0 / rate;
            Fail(silence > targets.MaxStartSilenceMs, $"parte con {silence:0} ms de silencio");
            var length = MusicFiles.LengthOf(score, rate);
            foreach (var name in build.Clipped) Fail(true, $"{name}: llega saturado de LMMS");
            foreach (var file in build.Files)
            {
                Fail(file.Audio.Any(c => c.Length != length), $"{file.Name}: mide {file.Audio[0].Length} muestras y la partitura {length}");
                Fail(file.Audio.Any(c => c.Any(s => Math.Abs(s) >= 0.999f)), $"{file.Name}: está saturado");
                Fail(file.Audio.Any(c => Math.Abs(c.Average()) > targets.MaxDc), $"{file.Name}: tiene corriente continua");
                if (!score.Loops) continue;
                var seam = file.Audio.Max(Seam);
                report.Seam = Math.Max(report.Seam, seam);
                Fail(seam > targets.MaxSeam, $"{file.Name}: la unión del loop salta {seam:0.0} veces lo que hay cerca");
            }

            foreach (var take in build.Takes.Where(t => t.Take.Layer.Notes.Count > 0)) CheckNotes(report, take, score, rate, targets);
            report.MelodyLift = MelodyLift(build.Takes, rate, score);
            Fail(report.MelodyLift < targets.MinMelodyLift, $"la melodía queda {-report.MelodyLift:0.0} LU bajo el resto (máximo {-targets.MinMelodyLift:0.0})");
            return report;
        }

        private static void CheckNotes(Report report, MusicFile take, Score score, int rate, MusicTargets targets)
        {
            if (MusicMix.IsSilent(take.Audio))
            {
                report.Problems.Add($"{take.Name}: no suena");
                return;
            }

            var found = NotesFound(take.Audio, rate, score, take.Take.Layer);
            report.NotesFound = Math.Min(report.NotesFound ?? 1, found);
            if (found < targets.MinNotesFound) report.Problems.Add($"{take.Name}: solo se encuentra el {found:P0} de las notas de la partitura");
        }

        /// Cuánto sobresale la melodía de todas las demás capas juntas, en LU, solo mientras canta y en la estación en que menos se
        /// oye. Null si no hay melodía o va sola. Encontrar sus notas no basta: pueden estar todas y no oírse bajo el acompañamiento.
        /// Es el promedio de la pista: una sección floja, o la que canta otra capa, no se ve aquí.
        public static double? MelodyLift(IReadOnlyList<MusicFile> takes, int rate, Score score)
        {
            var melodies = takes.Where(t => t.Take.Layer.Name == "melodia").ToList();
            var rest = takes.Where(t => t.Take.IsMain && !melodies.Contains(t)).Select(t => t.Audio).ToList();
            if (melodies.Count == 0 || rest.Count == 0) return null;
            var sings = new bool[melodies[0].Audio[0].Length];
            foreach (var note in melodies[0].Take.Layer.Notes)
                for (var i = (int)(note.Start * score.SecondsPerStep * rate); i < Math.Min(sings.Length, note.End * score.SecondsPerStep * rate); i++) sings[i] = true;
            double While(float[][] audio) => Loudness.Integrated(audio.Select(c => c.Select((s, i) => sings[i] ? s : 0f).ToArray()).ToArray(), rate);
            return melodies.Min(m => While(m.Audio)) - While(MusicMix.Sum(rest));
        }

        /// El salto del final al comienzo, frente al más grande que hay alrededor de la unión: si pasa de 1, se oye un clic. Se compara
        /// con lo cercano y no con toda la pista, porque los ataques de las notas fuertes esconderían una cola cortada.
        public static double Seam(float[] samples)
        {
            var near = Math.Min(SeamWindow, samples.Length / 2);
            var biggest = InaudibleStep;
            for (var i = 1; i < near; i++)
            {
                biggest = Math.Max(biggest, Math.Abs(samples[i] - samples[i - 1]));
                biggest = Math.Max(biggest, Math.Abs(samples[samples.Length - i] - samples[samples.Length - i - 1]));
            }

            return Math.Abs(samples[0] - samples[samples.Length - 1]) / biggest;
        }

        /// La parte de las notas de la capa que de verdad suenan en el audio: en cada una, su altura tiene más energía que las dos
        /// notas vecinas, al comienzo o al final (un colchón tarda en entrar, y la cola de la nota anterior puede tapar el comienzo). La percusión no tiene altura y cuenta como
        /// encontrada.
        public static double NotesFound(float[][] audio, int rate, Score score, ScoreLayer layer)
        {
            if (layer.IsPercussion || layer.Notes.Count == 0) return 1;
            var mono = audio.Length == 1 ? audio[0] : audio[0].Zip(audio[1], (l, r) => l + r).ToArray();
            var windows = new Dictionary<int, double[]>();
            bool Sounds(double from, double seconds, int pitch)
            {
                var count = (int)(seconds * rate);
                if (!windows.TryGetValue(count, out var window)) windows[count] = window = Hann(count);
                return Stands(mono, (int)(from * rate), window, rate, pitch);
            }

            var found = 0;
            var counted = 0;
            foreach (var note in layer.Notes)
            {
                var (start, length) = (note.Start * (double)score.SecondsPerStep, note.Length * (double)score.SecondsPerStep);
                // Una ventana muy corta no distingue una nota de su vecina.
                if (length < ShortestWindowSeconds) continue;
                counted++;
                var end = Math.Max(ShortestWindowSeconds, Math.Min(NoteWindowSeconds, length * 0.6));
                if (Sounds(start, Math.Min(NoteWindowSeconds, length), note.Pitch) || Sounds(start + length - end, end, note.Pitch)) found++;
            }

            return counted == 0 ? 1 : found / (double)counted;
        }

        private static double[] Hann(int count) => Enumerable.Range(0, count).Select(i => 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / count)).ToArray();

        private static bool Stands(float[] samples, int start, double[] window, int rate, int pitch)
        {
            var self = Energy(samples, start, window, rate, pitch);
            return self > Energy(samples, start, window, rate, pitch - 1) && self > Energy(samples, start, window, rate, pitch + 1);
        }

        // La energía de esa altura en ese pedazo de sonido (algoritmo de Goertzel).
        private static double Energy(float[] samples, int start, double[] window, int rate, int pitch)
        {
            var hz = 440 * Math.Pow(2, (pitch - 69) / 12.0);
            var count = Math.Min(window.Length, samples.Length - start);
            double energy = 0;
            for (var harmonic = 1; harmonic <= (hz < LowHz ? LowHarmonics : 1); harmonic++)
            {
                var k = 2 * Math.Cos(2 * Math.PI * hz * harmonic / rate);
                double a = 0, b = 0;
                for (var i = 0; i < count; i++)
                {
                    var next = samples[start + i] * window[i] + k * a - b;
                    b = a;
                    a = next;
                }

                energy += a * a + b * b - k * a * b;
            }

            return energy;
        }
    }
}
