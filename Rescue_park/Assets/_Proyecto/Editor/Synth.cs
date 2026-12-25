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
        public static float[] Eat() => Shape(0.36f, t => Noise(t) * Bite(t % 0.12f), lowPass: 0.4f);

        /// El clic de un botón: un golpecito agudo.
        public static float[] Click() => Shape(0.03f, t => Square(t, 1800f) * 0.65f * Decay(t, 0.03f, 4f));

        /// Quitar: un puf de aire que se deshace.
        public static float[] Remove() => Shape(0.18f, t => Noise(t) * 1.4f * Decay(t, 0.18f, 2f), lowPass: 0.15f);

        /// No se puede: un golpecito sordo.
        public static float[] Error() => Shape(0.16f, t => (Sine(t, 150f) + 0.4f * Sine(t, 95f)) * 0.6f * Decay(t, 0.16f, 2.5f));

        /// Deshacer: una cinta que rebobina, cada vez más aguda.
        public static float[] Undo() => Shape(0.26f, t => Sine(t, 500f + 1800f * t) * (0.5f + 0.3f * Sine(t, 38f)) * Math.Min(1f, t / 0.02f) * Decay(t, 0.26f, 0.7f));

        /// El viento de la tarde: ruido muy grave que sube y baja.
        public static float[] Wind() => Loop(8f, 1f, t => Noise(t) * (1.6f + 0.7f * Sine(t, 2f / 8f) + 0.4f * Sine(t, 5f / 8f)), 0.03f);

        // En la Web un loop mide bloques enteros: lo que falta para completar el último se rellena con silencio (musica.md).
        public const int Block = 1024;

        internal static int LoopLength(float seconds) => (int)(seconds * Rate) / Block * Block;

        /// Un sonido parejo que se repite: el final se funde con el comienzo.
        internal static float[] Loop(float seconds, float blend, Func<float, float> sound, float lowPass)
        {
            var wave = Shape(seconds + blend, sound, lowPass);
            var loop = new float[LoopLength(seconds)];
            Array.Copy(wave, loop, loop.Length);
            var fade = (int)(blend * Rate);
            for (var i = 0; i < fade; i++)
            {
                // Raíz: el ruido no se suma en fase, y así el volumen no baja en la unión.
                var k = i / (float)fade;
                loop[i] = wave[i] * (float)Math.Sqrt(k) + wave[loop.Length + i] * (float)Math.Sqrt(1f - k);
            }

            return loop;
        }

        /// El motor de un camión viejo que se aleja: explosiones graves y ruido, cada vez más bajo y lejano.
        public static float[] Truck()
        {
            const float seconds = 7.5f;
            return Shape(seconds, t =>
            {
                var beat = t * (26f - t * 0.6f) % 1f;
                var engine = Decay(beat, 1f, 3f) * (0.75f + 0.5f * Noise(t)) - 0.2f;
                return engine * Math.Min(1f, t / 0.3f) * Decay(t, seconds, 1.6f);
            }, lowPass: 0.12f);
        }

        /// El candado que cierra: el golpe del arco y el eco corto del fierro.
        public static float[] Padlock() =>
            Shape(0.5f, t => Noise(t) * 0.7f * Decay(t, 0.03f, 2f) + (Sine(t, 1730f) + 0.6f * Sine(t, 2670f) + 0.8f * Sine(t, 410f)) * 0.22f * Decay(t, 0.5f, 5f));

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
        internal static float Noise(float t)
        {
            var n = (int)(t * Rate) * 1103515245 + 12345;
            return ((n >> 8) & 0xFFFF) / 32768f - 1f;
        }

        private static float Decay(float t, float seconds, float curve) => (float)Math.Pow(Math.Max(0f, 1f - t / seconds), curve);

        private static float Bite(float t) => t < 0.05f ? Decay(t, 0.05f, 2f) : 0f;
    }
}
