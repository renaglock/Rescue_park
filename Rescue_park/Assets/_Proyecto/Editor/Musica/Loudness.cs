using System;
using System.Collections.Generic;
using System.Linq;

namespace RescueRanch.EditorTools
{
    /// Volumen percibido (LUFS integrado, norma ITU-R BS.1770-4) y pico real de un sonido.
    public static class Loudness
    {
        /// Lo que devuelve un silencio.
        public const double Silence = -120;
        private const double AbsoluteGate = -70;
        private const double RelativeGate = -10;

        /// LUFS de los canales. Uno mono se mide como suena en el juego: igual por los dos parlantes.
        public static double Integrated(float[][] channels, int rate)
        {
            var loud = Blocks(channels, rate).Where(b => ToLufs(b) > AbsoluteGate).ToArray();
            if (loud.Length == 0) return Silence;
            var gate = ToLufs(loud.Average()) + RelativeGate;
            return ToLufs(loud.Where(b => ToLufs(b) > gate).Average());
        }

        /// La décima de segundo más fuerte: es la medida para un efecto, que dura menos que un bloque de la norma.
        public static double Loudest(float[][] channels, int rate) => ToLufs(Blocks(channels.Select(c => c.Concat(new float[rate / 10]).ToArray()).ToArray(), rate, 1).Max());

        // La energía media de cada bloque de tantas décimas de segundo, uno cada décima. La norma los pide de 400 ms.
        private static List<double> Blocks(float[][] channels, int rate, int tenthsPerBlock = 4)
        {
            var step = rate / 10;
            var tenths = channels.Select(c => Energy(c, rate, step)).ToArray();
            return Enumerable.Range(0, Math.Max(0, tenths[0].Length - tenthsPerBlock + 1))
                .Select(i => tenths.Sum(t => t.Skip(i).Take(tenthsPerBlock).Sum()) / (tenthsPerBlock * step) * (channels.Length == 1 ? 2 : 1)).ToList();
        }

        /// El pico entre muestras, en dBTP: el sonido se mira cuatro veces más fino, como lo reconstruye un parlante.
        public static double TruePeak(float[][] channels)
        {
            const int taps = 8;
            double peak = channels.Max(c => c.Max(s => Math.Abs(s)));
            foreach (var samples in channels)
                for (var i = 0; i + 1 < samples.Length; i++)
                {
                    // El pico real pasa poco del de las muestras vecinas: lejos del máximo no hace falta interpolar.
                    if (Math.Max(Math.Abs(samples[i]), Math.Abs(samples[i + 1])) < peak * 0.6) continue;
                    for (var quarter = 1; quarter < 4; quarter++) peak = Math.Max(peak, Math.Abs(Between(samples, i, quarter / 4.0, taps)));
                }

            return peak <= 0 ? Silence : 20 * Math.Log10(peak);
        }

        // El valor entre dos muestras: una sinc con ventana de Hann.
        private static double Between(float[] samples, int i, double part, int taps)
        {
            double sum = 0;
            for (var k = 1 - taps; k <= taps; k++)
            {
                if (i + k < 0 || i + k >= samples.Length) continue;
                var x = Math.PI * (part - k);
                sum += samples[i + k] * Math.Sin(x) / x * (0.5 + 0.5 * Math.Cos(x / taps));
            }

            return sum;
        }

        // La energía de cada décima de segundo con el filtro K: sube los agudos como la cabeza y quita los graves que no se oyen.
        private static double[] Energy(float[] samples, int rate, int step)
        {
            var shelf = Shelf(rate);
            var high = RemoveLow(rate);
            var energy = new double[samples.Length / step];
            for (var i = 0; i < energy.Length * step; i++)
            {
                var y = high.Next(shelf.Next(samples[i]));
                energy[i / step] += y * y;
            }

            return energy;
        }

        private static double ToLufs(double power) => power <= 0 ? Silence : -0.691 + 10 * Math.Log10(power);

        // Los dos filtros de la norma, calculados para cualquier frecuencia de muestreo.
        private static Biquad Shelf(int rate)
        {
            var k = Math.Tan(Math.PI * 1681.974450955533 / rate);
            const double q = 0.7071752369554196;
            var vh = Math.Pow(10, 3.999843853973347 / 20);
            var vb = Math.Pow(vh, 0.4996667741545416);
            var a0 = 1 + k / q + k * k;
            return new Biquad((vh + vb * k / q + k * k) / a0, 2 * (k * k - vh) / a0, (vh - vb * k / q + k * k) / a0, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0);
        }

        private static Biquad RemoveLow(int rate)
        {
            var k = Math.Tan(Math.PI * 38.13547087602444 / rate);
            const double q = 0.5003270373238773;
            var a0 = 1 + k / q + k * k;
            return new Biquad(1, -2, 1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0);
        }
    }
}
