using System;
using System.Collections.Generic;

namespace RescueRanch.EditorTools
{
    /// Toca una capa de la partitura con los instrumentos de SynthVoices, su lugar en el estéreo y su eco. Deja la cola de las
    /// últimas notas después del final: MusicMix la pliega al comienzo en los loops.
    public static class MusicSynth
    {
        /// Lo que se deja sonar después del último compás.
        public const double TailSeconds = 3.0;

        // De -1 (izquierda) a 1: lo que lleva el pulso va al centro y los acompañamientos, a los lados.
        private static readonly Dictionary<string, double> Pans = new Dictionary<string, double>
        {
            ["guitarra"] = -0.3, ["marimba"] = 0.35, ["acordeon"] = 0.3, ["caja"] = 0.3, ["contracanto"] = -0.35, ["melodia"] = 0.05, ["flauta"] = -0.3
        };

        private static readonly Dictionary<string, double> Echoes = new Dictionary<string, double>
        {
            ["guitarra"] = 0.16, ["onda_cuadrada"] = 0.2, ["onda_triangular"] = 0.03, ["marimba"] = 0.2, ["flauta"] = 0.32, ["acordeon"] = 0.18,
            ["caja_de_musica"] = 0.36, ["campanitas"] = 0.34, ["colchon"] = 0.35, ["percusion"] = 0.1
        };

        /// La capa entera, en uno o dos canales según el instrumento. instrument puede ser otro que el de la partitura: la
        /// melodía cambia con la estación.
        public static float[][] Render(Score score, ScoreLayer layer, string instrument)
        {
            const int rate = SynthVoices.Rate;
            var dry = new float[score.Samples(rate) + (int)(TailSeconds * rate)];
            // La misma nota se repite cientos de veces en un loop: se toca una vez y se copia.
            var played = new Dictionary<(int pitch, int length, float velocity), float[]>();
            foreach (var note in layer.Notes)
            {
                var key = (note.Pitch, (int)Math.Round(note.Length * 100), note.Velocity);
                if (!played.TryGetValue(key, out var sound))
                    played[key] = sound = SynthVoices.Play(instrument, note.Pitch, note.Length * score.SecondsPerStep, note.Velocity);
                var start = (int)Math.Round((double)note.Start * score.SecondsPerStep * rate);
                var count = Math.Min(sound.Length, dry.Length - start);
                for (var i = 0; i < count; i++) dry[start + i] += sound[i];
            }

            Pans.TryGetValue(layer.Name, out var pan);
            var echo = Echoes[instrument];
            return MusicInstruments.Get(instrument).Mono
                ? new[] { Mix(dry, Reverb.Wet(dry, 0), 1, echo) }
                : new[] { Mix(dry, Reverb.Wet(dry, 0), Side(-pan), echo), Mix(dry, Reverb.Wet(dry, 1), Side(pan), echo) };
        }

        // Paneo de potencia constante, con el centro en 1.
        private static double Side(double pan) => Math.Sin((pan + 1) * Math.PI / 4) * Math.Sqrt(2);

        private static float[] Mix(float[] dry, float[] wet, double gain, double echo)
        {
            for (var i = 0; i < dry.Length; i++) wet[i] = (float)(dry[i] * gain + wet[i] * echo);
            return wet;
        }
    }
}
