namespace RescueRanch.EditorTools
{
    /// Una sala chica de madera: ocho ecos cortos en paralelo y cuatro difusores en serie (el esquema de Schroeder y Moorer
    /// que usa Freeverb), con el lado derecho corrido para que suene ancho.
    public static class Reverb
    {
        private static readonly int[] Combs = { 1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617 };
        private static readonly int[] Diffusers = { 556, 441, 341, 225 };
        private const int Spread = 23;
        private const double Room = 0.78;
        private const double Damping = 0.35;
        private const double Diffusion = 0.5;

        /// El eco del sonido en el canal dado (0 izquierdo, 1 derecho), sin el sonido seco.
        public static float[] Wet(float[] dry, int channel)
        {
            var sum = new double[dry.Length];
            foreach (var length in Combs)
            {
                var line = new double[length + channel * Spread];
                double dark = 0;
                for (int i = 0, at = 0; i < dry.Length; i++)
                {
                    var echo = line[at];
                    dark = echo * (1 - Damping) + dark * Damping;
                    line[at] = dry[i] + dark * Room;
                    sum[i] += echo;
                    if (++at == line.Length) at = 0;
                }
            }

            foreach (var length in Diffusers)
            {
                var line = new double[length + channel * Spread];
                for (int i = 0, at = 0; i < sum.Length; i++)
                {
                    var echo = line[at];
                    line[at] = sum[i] + echo * Diffusion;
                    sum[i] = echo - sum[i] * (1 - Diffusion);
                    if (++at == line.Length) at = 0;
                }
            }

            var wet = new float[dry.Length];
            for (var i = 0; i < wet.Length; i++) wet[i] = (float)(sum[i] / Combs.Length);
            return wet;
        }
    }
}
