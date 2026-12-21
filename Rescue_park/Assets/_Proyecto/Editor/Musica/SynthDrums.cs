using System;

namespace RescueRanch.EditorTools
{
    /// La percusión suave de docs/musica.md: bombo blando, cascabel, semillas y maderas. Nada de tambores de batalla.
    public static class SynthDrums
    {
        private const double Tau = 2 * Math.PI;
        private const int Rate = SynthVoices.Rate;

        /// Un golpe del kit, por su número General MIDI.
        public static float[] Play(int drum, double velocity)
        {
            switch (drum)
            {
                case 36: return Kick(velocity);
                case 54: return Jingle(velocity, 0.16, 5200, 3);
                case 76: return Wood(velocity, 980);
                case 77: return Wood(velocity, 740);
                case 81: return Triangle(velocity);
                case 82: return Seeds(velocity);
                case 83: return Jingle(velocity, 0.28, 6400, 5);
                default: throw new ArgumentException($"El kit no tiene el golpe {drum}");
            }
        }

        // El tono baja de 120 a 52 Hz: un golpe con la palma, sin clic.
        private static float[] Kick(double velocity)
        {
            double phase = 0;
            return SynthVoices.Free(0.45, t =>
            {
                phase += Tau * (52 + 68 * Math.Exp(-t / 0.035)) / Rate;
                return Math.Tanh(1.4 * Math.Sin(phase)) * Math.Exp(-t / 0.11) * Math.Min(1, t / 0.004) * velocity;
            });
        }

        // Varias campanitas chicas que no caen justo juntas.
        private static float[] Jingle(double velocity, double seconds, double hz, int bells)
        {
            var air = Biquad.HighPass(5000, 0.7, Rate);
            return SynthVoices.Free(seconds * 1.6, t =>
            {
                double sum = 0;
                for (var i = 0; i < bells; i++)
                {
                    var late = t - i * 0.009;
                    if (late > 0) sum += Math.Sin(Tau * hz * (1 + i * 0.137) * late) * Math.Exp(-late / (seconds * 0.3));
                }

                var shake = air.Next(SynthVoices.Noise(83, (int)(t * Rate))) * Math.Exp(-t / (seconds * 0.18));
                return (sum / bells * 0.5 + shake * 0.35) * velocity * 0.6;
            });
        }

        // Un shaker de semillas: el ruido entra y sale, no golpea.
        private static float[] Seeds(double velocity)
        {
            var band = Biquad.BandPass(5600, 0.9, Rate);
            return SynthVoices.Free(0.14, t =>
                band.Next(SynthVoices.Noise(82, (int)(t * Rate))) * Math.Min(1, t / 0.022) * Math.Exp(-Math.Max(0, t - 0.022) / 0.028) * velocity);
        }

        private static float[] Wood(double velocity, double hz) =>
            SynthVoices.Free(0.16, t => (Math.Sin(Tau * hz * t) * Math.Exp(-t / 0.028) + 0.4 * Math.Sin(Tau * hz * 2.42 * t) * Math.Exp(-t / 0.011)) * velocity * 0.6);

        private static float[] Triangle(double velocity) =>
            SynthVoices.Free(1.6, t => (Math.Sin(Tau * 3900 * t) + 0.6 * Math.Sin(Tau * 6170 * t) + 0.4 * Math.Sin(Tau * 9050 * t)) * Math.Exp(-t / 0.4) * velocity * 0.16);
    }
}
