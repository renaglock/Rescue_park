using System;

namespace RescueRanch.EditorTools
{
    /// Un filtro de segundo orden (las recetas de Robert Bristow-Johnson, "Audio EQ Cookbook").
    public sealed class Biquad
    {
        private readonly double _b0, _b1, _b2, _a1, _a2;
        private double _x1, _x2, _y1, _y2;

        /// Con los coeficientes ya divididos por a0.
        public Biquad(double b0, double b1, double b2, double a1, double a2)
        {
            _b0 = b0;
            _b1 = b1;
            _b2 = b2;
            _a1 = a1;
            _a2 = a2;
        }

        /// Deja pasar lo que está por debajo de hz.
        public static Biquad LowPass(double hz, double q, int rate) => Make(hz, q, rate, (cos, alpha) => ((1 - cos) / 2, 1 - cos, (1 - cos) / 2));

        /// Deja pasar lo que está por encima de hz.
        public static Biquad HighPass(double hz, double q, int rate) => Make(hz, q, rate, (cos, alpha) => ((1 + cos) / 2, -1 - cos, (1 + cos) / 2));

        /// Deja pasar una banda, con ganancia 1 en el centro.
        public static Biquad BandPass(double hz, double q, int rate) => Make(hz, q, rate, (cos, alpha) => (alpha, 0, -alpha));

        /// La muestra filtrada; hay que pasarlas en orden.
        public double Next(double x)
        {
            var y = _b0 * x + _b1 * _x1 + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
            _x2 = _x1;
            _x1 = x;
            _y2 = _y1;
            _y1 = y;
            return y;
        }

        private static Biquad Make(double hz, double q, int rate, Func<double, double, (double b0, double b1, double b2)> shape)
        {
            var w = 2 * Math.PI * Math.Min(hz, rate * 0.45) / rate;
            var alpha = Math.Sin(w) / (2 * q);
            var cos = Math.Cos(w);
            var (b0, b1, b2) = shape(cos, alpha);
            var a0 = 1 + alpha;
            return new Biquad(b0 / a0, b1 / a0, b2 / a0, -2 * cos / a0, (1 - alpha) / a0);
        }
    }
}
