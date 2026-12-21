using System;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Dibuja un sonido para revisarlo con los ojos: arriba la onda y abajo el espectrograma, con los graves abajo, de 40 Hz a
    /// 16 kHz. Un golpe se ve como una línea vertical; una nota, como una horizontal con sus armónicos encima.
    public static class Spectrogram
    {
        private const int Width = 1400;
        private const int WaveHeight = 60;
        private const int Height = 260;
        private const int Window = 4096;
        private const double LowHz = 40;
        private const double HighHz = 16000;
        // De aquí a 0 dB va del negro al amarillo.
        private const double FloorDb = -95;
        private const double RangeDb = 85;

        /// El PNG del sonido, con todos los canales sumados.
        public static byte[] Png(float[][] channels, int rate)
        {
            var mono = Mono(channels);
            var pixels = new Color32[Width * (WaveHeight + Height)];
            for (var x = 0; x < Width; x++)
            {
                var start = (int)((long)x * mono.Length / Width);
                DrawWave(pixels, x, mono, start, Math.Max(1, mono.Length / Width));
                DrawColumn(pixels, x, Magnitudes(mono, start), rate);
            }

            var texture = new Texture2D(Width, WaveHeight + Height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            var png = texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);
            return png;
        }

        private static float[] Mono(float[][] channels)
        {
            var mono = new float[channels[0].Length];
            foreach (var channel in channels)
                for (var i = 0; i < mono.Length; i++) mono[i] += channel[i] / channels.Length;
            return mono;
        }

        private static void DrawWave(Color32[] pixels, int x, float[] mono, int start, int count)
        {
            float low = 0, high = 0;
            for (var i = start; i < Math.Min(mono.Length, start + count); i++)
            {
                low = Math.Min(low, mono[i]);
                high = Math.Max(high, mono[i]);
            }

            for (var y = 0; y < WaveHeight; y++)
            {
                var value = (y - WaveHeight / 2f) / (WaveHeight / 2f);
                pixels[(Height + y) * Width + x] = value >= low && value <= high ? new Color32(150, 200, 120, 255) : new Color32(20, 22, 30, 255);
            }
        }

        private static void DrawColumn(Color32[] pixels, int x, double[] magnitudes, int rate)
        {
            for (var y = 0; y < Height; y++)
            {
                var hz = LowHz * Math.Pow(HighHz / LowHz, y / (double)Height);
                var decibels = 20 * Math.Log10(magnitudes[Math.Min(magnitudes.Length - 1, (int)(hz / rate * Window))] + 1e-6);
                var heat = Mathf.Clamp01((float)((decibels - FloorDb) / RangeDb));
                pixels[y * Width + x] = new Color(heat * 2.2f - 0.4f, heat * 1.9f - 0.8f, Mathf.Min(heat * 1.4f, 0.6f) * (1f - heat * 0.3f));
            }
        }

        // La energía de cada frecuencia alrededor de esa muestra (transformada rápida de Fourier con ventana de Hann).
        private static double[] Magnitudes(float[] mono, int start)
        {
            var real = new double[Window];
            var imaginary = new double[Window];
            for (int i = 0, j = 0; i < Window; i++)
            {
                real[j] = start + i < mono.Length ? mono[start + i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / Window)) : 0;
                // j avanza en el orden de bits invertidos que necesita la transformada.
                var bit = Window >> 1;
                while ((j & bit) != 0)
                {
                    j ^= bit;
                    bit >>= 1;
                }

                j |= bit;
            }

            for (var size = 2; size <= Window; size *= 2)
                for (var k = 0; k < size / 2; k++)
                {
                    var (cos, sin) = (Math.Cos(2 * Math.PI * k / size), -Math.Sin(2 * Math.PI * k / size));
                    for (var i = k; i < Window; i += size)
                    {
                        var j = i + size / 2;
                        var (r, m) = (real[j] * cos - imaginary[j] * sin, real[j] * sin + imaginary[j] * cos);
                        (real[j], imaginary[j]) = (real[i] - r, imaginary[i] - m);
                        (real[i], imaginary[i]) = (real[i] + r, imaginary[i] + m);
                    }
                }

            var magnitudes = new double[Window / 2];
            for (var i = 0; i < magnitudes.Length; i++) magnitudes[i] = Math.Sqrt(real[i] * real[i] + imaginary[i] * imaginary[i]) * 4 / Window;
            return magnitudes;
        }
    }
}
