using System;
using System.Collections.Generic;
using System.Linq;

namespace RescueRanch.EditorTools
{
    /// Las cuentas de la mezcla: largo exacto, volúmenes y suma de capas.
    public static class MusicMix
    {
        /// Cuánto se deja sonar un jingle después de su último compás.
        public const double JingleTailSeconds = 1.5;
        private const float Audible = 0.003f;
        private const float Full = 0.9999f;
        private const double LoopFadeSeconds = 0.05;
        private const double JingleFadeSeconds = 0.5;
        // Bajo lo que se oye: solo quita la corriente continua que traen algunas muestras del SoundFont.
        private const double RumbleHz = 20;

        // El lugar de cada capa en el estéreo: lo que lleva el pulso va al centro y el acompañamiento, a los lados de la melodía.
        private static readonly Dictionary<string, double> Pans = new Dictionary<string, double>
        {
            ["guitarra"] = -0.2,
            ["marimba"] = 0.35,
            ["acordeon"] = 0.3,
            ["caja"] = 0.3,
            ["contracanto"] = -0.35,
            ["melodia"] = 0.05,
            ["flauta"] = 0.3
        };

        /// Dónde suena una capa, de -1 (izquierda) a 1; 0 es el centro.
        public static double PanOf(string layer) => Pans.TryGetValue(layer, out var pan) ? pan : 0;

        /// En un loop, pliega la cola sobre el comienzo, para que la vuelta no corte ninguna nota. En un jingle, la deja al final
        /// con un fundido.
        public static float[][] Fit(float[][] channels, int length, bool loops, int rate) => channels.Select(samples =>
        {
            var rumble = Biquad.HighPass(RumbleHz, 0.7, rate);
            var kept = new float[loops ? length : length + (int)(rate * JingleTailSeconds)];
            var count = loops ? samples.Length : Math.Min(samples.Length, kept.Length);
            // Lo que todavía suene donde se corta la cola se apaga de a poco: un corte seco se oye como un clic.
            var fade = (int)(rate * (loops ? LoopFadeSeconds : JingleFadeSeconds));
            for (var i = 0; i < count; i++) kept[i % kept.Length] += (float)rumble.Next(samples[i]) * (count > length ? Math.Min(1f, (count - 1 - i) / (float)fade) : 1f);
            if (loops) SmoothEdges(kept, rate / 1000);
            return kept;
        }).ToArray();

        // La Web corta el loop en milisegundos enteros: con el último en silencio, ese corte no hace clic. Son 5 ms entre el final y el
        // comienzo, que el oído no separa.
        private static void SmoothEdges(float[] loop, int millisecond)
        {
            for (var i = 0; i < 4 * millisecond; i++) loop[loop.Length - 1 - i] *= Math.Max(0, i - millisecond) / (3f * millisecond);
            for (var i = 0; i < millisecond; i++) loop[i] *= i / (float)millisecond;
        }

        /// Los dos lados promediados: el bajo y la percusión van al centro y así pesan la mitad.
        public static float[][] ToMono(float[][] channels) => channels.Length == 1 ? channels : new[] { channels[0].Zip(channels[1], (l, r) => (l + r) / 2f).ToArray() };

        /// Como se guarda para Unity, que baja 3 dB un clip mono al ponerlo al centro (en la Web no, y lo compensa MusicDeck).
        public static float[][] ForUnity(float[][] channels) => channels.Length > 1 ? channels : new[] { channels[0].Select(s => s * (float)Math.Sqrt(2)).ToArray() };

        /// Si la onda llegó cortada: tres muestras seguidas pegadas al tope. El sintetizador puede pasarse de 1 sin perder nada, porque
        /// usa coma flotante y después se baja; LMMS exporta enteros, y ahí lo cortado no vuelve.
        public static bool IsClipped(float[][] channels) =>
            channels.Any(c => Enumerable.Range(2, Math.Max(0, c.Length - 2)).Any(i => Math.Abs(c[i]) >= Full && c[i] == c[i - 1] && c[i] == c[i - 2]));

        /// Si no suena nada.
        public static bool IsSilent(float[][] channels) => channels.All(c => c.All(s => Math.Abs(s) <= Audible));

        /// La primera muestra que se oye.
        public static int StartOf(float[][] channels) => Enumerable.Range(0, channels[0].Length).FirstOrDefault(i => channels.Any(c => Math.Abs(c[i]) > Audible));

        /// Adelanta un jingle para que parta justo cuando se le pide. En un loop no se puede: sus capas van juntas.
        public static void TrimStart(float[][] channels)
        {
            var start = StartOf(channels);
            foreach (var samples in channels)
            {
                Array.Copy(samples, start, samples, 0, samples.Length - start);
                Array.Clear(samples, samples.Length - start, start);
            }
        }

        /// El volumen de una capa sola, según lo que pide la partitura para ella.
        public static double LayerLufs(double targetLufs, float volume) => targetLufs + 20 * Math.Log10(volume);

        /// Cuánto hay que multiplicar el sonido para que quede en esos LUFS. Un silencio se deja como está.
        public static double GainTo(double lufs, float[][] channels, int rate)
        {
            var now = Loudness.Integrated(channels, rate);
            return now <= Loudness.Silence ? 1 : Math.Pow(10, (lufs - now) / 20);
        }

        /// Sube o baja el sonido hasta esos LUFS y devuelve por cuánto lo multiplicó.
        public static double SetLoudness(float[][] channels, double lufs, int rate)
        {
            var gain = GainTo(lufs, channels, rate);
            Scale(channels, gain);
            return gain;
        }

        /// Multiplica todas las muestras.
        public static void Scale(float[][] channels, double gain)
        {
            foreach (var samples in channels)
                for (var i = 0; i < samples.Length; i++) samples[i] = (float)(samples[i] * gain);
        }

        /// Todas las capas juntas, en estéreo.
        public static float[][] Sum(IReadOnlyList<float[][]> layers)
        {
            var length = layers.Max(l => l[0].Length);
            var mix = new[] { new float[length], new float[length] };
            foreach (var layer in layers)
                for (var side = 0; side < 2; side++)
                {
                    var from = layer[Math.Min(side, layer.Length - 1)];
                    for (var i = 0; i < from.Length; i++) mix[side][i] += from[i];
                }

            return mix;
        }
    }
}
