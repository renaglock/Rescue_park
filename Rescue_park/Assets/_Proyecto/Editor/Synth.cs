using System;

namespace RescueRanch.EditorTools
{
    /// Sonidos chicos hechos con ondas, para no depender de archivos de afuera mientras llega el audio de verdad. Devuelve
    /// muestras de -1 a 1, y Wav las guarda como WAV de 16 bits mono.
    public static class Synth
    {
        public const int Rate = 22050;

        /// Un paso sobre tierra: ruido corto, grave, que se apaga rápido.
        public static float[] Step() => Shape(0.07f, t => Noise(t) * 0.6f * Decay(t, 0.07f, 3f), lowPass: 0.25f);

        /// El pop del objeto recién puesto: un tono que sube rápido.
        public static float[] Pop() => Shape(0.09f, t => Sine(t, 300f + 900f * t / 0.09f) * Decay(t, 0.09f, 2f));

        /// La moneda: dos notas brillantes (si y mi).
        public static float[] Coin() =>
            Shape(0.28f, t => (t < 0.07f ? Square(t, 988f) : Square(t, 1319f)) * 0.35f * Decay(t, 0.28f, 1.5f));

        /// Comer: tres mordiscos cortos de ruido.
        public static float[] Eat() => Shape(0.36f, t => Noise(t) * 0.5f * Bite(t % 0.12f), lowPass: 0.4f);

        /// El clic de un botón: un golpecito agudo.
        public static float[] Click() => Shape(0.03f, t => Square(t, 1800f) * 0.4f * Decay(t, 0.03f, 4f));

        private static float[] Shape(float seconds, Func<float, float> wave, float lowPass = 1f)
        {
            var samples = new float[(int)(seconds * Rate)];
            var smooth = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                var value = wave(i / (float)Rate);
                smooth += (value - smooth) * lowPass;
                samples[i] = Math.Max(-1f, Math.Min(1f, smooth));
            }

            return samples;
        }

        private static float Sine(float t, float hz) => (float)Math.Sin(2 * Math.PI * hz * t);

        private static float Square(float t, float hz) => (t * hz) % 1f < 0.5f ? 1f : -1f;

        // Ruido que se repite igual en cada corrida: el mismo WAV sale idéntico y no ensucia el diff.
        private static float Noise(float t)
        {
            var n = (int)(t * Rate) * 1103515245 + 12345;
            return ((n >> 8) & 0xFFFF) / 32768f - 1f;
        }

        private static float Decay(float t, float seconds, float curve) => (float)Math.Pow(Math.Max(0f, 1f - t / seconds), curve);

        private static float Bite(float t) => t < 0.05f ? Decay(t, 0.05f, 2f) : 0f;
    }
}
