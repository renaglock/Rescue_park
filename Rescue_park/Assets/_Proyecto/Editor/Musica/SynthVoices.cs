using System;

namespace RescueRanch.EditorTools
{
    /// Los instrumentos del sintetizador propio (docs/musica.md): cada método toca una nota entera, con su cola, en mono. La
    /// misma nota sale siempre igual, así que regenerar no cambia los archivos.
    public static class SynthVoices
    {
        public const int Rate = 44100;
        private const double Tau = 2 * Math.PI;

        /// Una nota del instrumento: pitch en número MIDI, los segundos que está apretada y su fuerza de 0 a 1.
        public static float[] Play(string instrument, int pitch, double seconds, double velocity)
        {
            var hz = 440.0 * Math.Pow(2, (pitch - 69) / 12.0);
            switch (instrument)
            {
                case "guitarra": return Guitar(hz, seconds, velocity);
                case "onda_cuadrada": return Square(hz, seconds, velocity);
                case "onda_triangular": return Triangle(hz, seconds, velocity);
                case "marimba": return Marimba(hz, velocity);
                case "flauta": return Flute(hz, seconds, velocity);
                case "acordeon": return Accordion(hz, seconds, velocity);
                case "caja_de_musica": return MusicBox(hz, velocity);
                case "campanitas": return Bells(hz, velocity);
                case "colchon": return Pad(hz, seconds, velocity);
                case "percusion": return SynthDrums.Play(pitch, velocity);
                default: throw new ArgumentException($"El sintetizador no toca \"{instrument}\"");
            }
        }

        /// Ruido parejo de -1 a 1 que se repite igual en cada corrida.
        public static double Noise(int seed, int i)
        {
            var n = unchecked((uint)(seed * 374761393 + i * 668265263));
            n = unchecked((n ^ (n >> 13)) * 1274126177u);
            return ((n ^ (n >> 16)) & 0xFFFFFF) / 8388607.5 - 1;
        }

        // Cuerda pulsada de Karplus y Strong: un soplo de ruido que da vueltas por una línea del largo de la cuerda y pierde
        // brillo en cada vuelta. Al soltarla se apaga con la mano, como en un rasgueo.
        private static float[] Guitar(double hz, double seconds, double velocity)
        {
            const double damping = 0.42;
            const double release = 0.12;
            var ring = Math.Max(1.4, 3.6 - hz / 220);
            var samples = new float[(int)((seconds + 0.35) * Rate)];
            // El filtro del final de la vuelta ya atrasa "damping" muestras: la línea se acorta eso para que afine.
            var delay = Rate / hz - damping;
            var whole = (int)delay;
            var part = delay - whole;
            var line = new double[whole + 1];
            Pluck(line, hz, velocity);
            var body = Biquad.BandPass(110, 1.2, Rate);
            var wood = Biquad.BandPass(230, 1.5, Rate);
            var top = Biquad.LowPass(3200 + 3000 * velocity, 0.6, Rate);
            // Lo más lento de la cuerda es la corriente continua, que solo se come el volumen.
            var rumble = Biquad.HighPass(50, 0.7, Rate);
            var held = (int)(seconds * Rate);
            var open = Math.Pow(10, -3 / (hz * ring));
            var muted = Math.Pow(10, -3 / (hz * release));
            double last = 0;
            for (int i = 0, at = 0; i < samples.Length; i++)
            {
                // Lo que sale es la mezcla de hace whole y whole + 1 muestras: así afina también entre muestras.
                var next = at + 1 == line.Length ? 0 : at + 1;
                var x = line[at] * part + line[next] * (1 - part);
                line[at] = ((1 - damping) * x + damping * last) * (i < held ? open : muted);
                last = x;
                samples[i] = (float)(rumble.Next(top.Next(x) + body.Next(x) * 0.5 + wood.Next(x) * 0.35) * velocity * 0.6);
                at = next;
            }

            return Fade(samples, 0.03);
        }

        // La cuerda parte estirada en punta desde donde la toma el dedo, con un poco de ruido de la uña: más si se toca más
        // fuerte. La forma fija hace que todas las notas suenen parejas.
        private static void Pluck(double[] line, double hz, double velocity)
        {
            const double finger = 0.22;
            double mean = 0, smooth = 0;
            for (var i = 0; i < line.Length; i++)
            {
                var along = i / (double)line.Length;
                var shape = along < finger ? along / finger : (1 - along) / (1 - finger);
                smooth += (Noise((int)(hz * 10), i) - smooth) * 0.5;
                mean += line[i] = shape * 1.1 + smooth * (0.12 + 0.3 * velocity);
            }

            for (var i = 0; i < line.Length; i++) line[i] -= mean / line.Length;
        }

        // La onda cuadrada de los 16 bits, con las puntas limadas para que no canse.
        private static float[] Square(double hz, double seconds, double velocity)
        {
            var soft = Biquad.LowPass(Math.Min(6500, hz * (3 + 3 * velocity)), 0.6, Rate);
            double phase = 0;
            return Held(seconds, 0.008, 0.09, (i, t) =>
            {
                phase += hz * Vibrato(t, 5.2, 0.0022) / Rate;
                return soft.Next(Pulse(phase, hz / Rate, 0.5)) * (0.72 + 0.28 * Math.Exp(-t / 0.18)) * velocity * 0.4;
            });
        }

        // El bajo redondo. La saturación suave le suma armónicos impares, para que se escuche en el parlante de un teléfono.
        private static float[] Triangle(double hz, double seconds, double velocity) =>
            Held(seconds, 0.006, 0.07, (i, t) =>
            {
                // Parte en el cruce por cero, así el ataque no chasquea.
                var phase = (hz * t + 0.25) % 1;
                var wave = 1 - 4 * Math.Abs(phase - 0.5);
                return Math.Tanh(1.6 * wave) * (0.7 + 0.3 * Math.Exp(-t / 0.25)) * velocity * 0.55;
            });

        // FM: la barra de madera es una nota con un golpe brillante dos octavas arriba que se apaga al tiro.
        private static float[] Marimba(double hz, double velocity)
        {
            var decay = 0.42 * Math.Pow(330 / hz, 0.55);
            return Free(decay * 6, t =>
            {
                var strike = (0.6 + 1.2 * velocity) * Math.Exp(-t / 0.035) * Partial(hz * 3.98, t);
                return (Math.Sin(Tau * hz * t + strike) + 0.12 * Partial(hz * 9.8, t) * Math.Exp(-t / 0.012)) * Math.Exp(-t / decay) * velocity * 0.6;
            });
        }

        // FM con una razón que no es entera: el metal del peine de la caja de música.
        private static float[] MusicBox(double hz, double velocity)
        {
            var decay = 1.1 * Math.Pow(700 / hz, 0.5);
            return Free(decay * 5, t =>
            {
                var tine = (0.5 + velocity) * Math.Exp(-t / 0.16) * Partial(hz * 5.41, t);
                return (Math.Sin(Tau * hz * t + tine) + 0.18 * Partial(hz * 2.003, t) * Math.Exp(-t / (decay * 0.5))) * Math.Exp(-t / decay) * velocity * 0.45;
            });
        }

        // Los modos de una barra de metal suelta: 1, 2,76, 5,4 y 8,9 veces la nota.
        private static float[] Bells(double hz, double velocity)
        {
            var decay = 1.0 * Math.Pow(900 / hz, 0.4);
            return Free(decay * 5, t =>
                (Math.Sin(Tau * hz * t) * Math.Exp(-t / decay)
                 + 0.32 * velocity * Partial(hz * 2.756, t) * Math.Exp(-t / (decay * 0.45))
                 + 0.16 * velocity * Partial(hz * 5.404, t) * Math.Exp(-t / (decay * 0.2))
                 + 0.07 * velocity * Partial(hz * 8.933, t) * Math.Exp(-t / (decay * 0.1))) * velocity * 0.45);
        }

        // Pocos armónicos, vibrato que llega tarde y un soplo de aire que se nota más en el ataque.
        private static float[] Flute(double hz, double seconds, double velocity)
        {
            var air = Biquad.BandPass(hz * 2, 1.4, Rate);
            double phase = 0;
            return Held(seconds, 0.045, 0.11, (i, t) =>
            {
                var vibrato = Vibrato(t, 4.9, 0.0035);
                phase += Tau * hz * vibrato / Rate;
                var tone = Math.Sin(phase) + 0.3 * Math.Sin(2 * phase) + (0.06 + 0.1 * velocity) * Math.Sin(3 * phase) + 0.03 * Math.Sin(4 * phase);
                var breath = air.Next(Noise((int)hz, i)) * (0.1 + 0.5 * Math.Exp(-t / 0.035));
                // El soplo también mueve el volumen, no solo la afinación.
                return (tone * (1 + (vibrato - 1) * 25) + breath) * velocity * 0.42;
            });
        }

        // Dos lengüetas desafinadas apenas (el temblor del acordeón) y una más suave una octava arriba.
        private static float[] Accordion(double hz, double seconds, double velocity)
        {
            var box = Biquad.LowPass(2600 + 1600 * velocity, 0.7, Rate);
            var nose = Biquad.BandPass(1100, 1.1, Rate);
            double low = 0, high = 0.3, octave = 0.6;
            return Held(seconds, 0.03, 0.08, (i, t) =>
            {
                low += hz * 0.9983 / Rate;
                high += hz * 1.0021 / Rate;
                octave += hz * 2.0009 / Rate;
                var reeds = Pulse(low, hz / Rate, 0.32) + Pulse(high, hz / Rate, 0.32) + 0.3 * Pulse(octave, 2 * hz / Rate, 0.4);
                return (box.Next(reeds) + 0.6 * nose.Next(reeds)) * velocity * 0.2;
            });
        }

        // Tres sierras apenas desafinadas detrás de un filtro cerrado: un colchón que entra y sale despacio.
        private static float[] Pad(double hz, double seconds, double velocity)
        {
            var dark = Biquad.LowPass(900, 0.6, Rate);
            var darker = Biquad.LowPass(1500, 0.6, Rate);
            return Held(seconds, 0.45, 0.9, (i, t) =>
            {
                var saws = Saw(hz * t, hz / Rate) + Saw(hz * 1.0032 * t + 0.33, hz / Rate) + Saw(hz * 0.9971 * t + 0.66, hz / Rate);
                return darker.Next(dark.Next(saws)) * velocity * 0.25;
            });
        }

        // Una nota que se mantiene: sube en attack segundos y al soltarla baja en release.
        private static float[] Held(double seconds, double attack, double release, Func<int, double, double> wave)
        {
            var samples = new float[(int)((seconds + release) * Rate)];
            for (var i = 0; i < samples.Length; i++)
            {
                var t = i / (double)Rate;
                var up = Math.Min(1, t / attack);
                var down = t < seconds ? 1 : Math.Max(0, 1 - (t - seconds) / release);
                samples[i] = (float)(wave(i, t) * up * up * (3 - 2 * up) * down * down);
            }

            return samples;
        }

        /// Un golpe que se apaga solo, sin importar cuánto se mantenga.
        internal static float[] Free(double seconds, Func<double, double> wave)
        {
            var samples = new float[(int)(seconds * Rate)];
            for (var i = 0; i < samples.Length; i++) samples[i] = (float)wave(i / (double)Rate);
            // Un ataque de 1 ms evita el chasquido de partir en seco.
            for (var i = 0; i < Rate / 1000 && i < samples.Length; i++) samples[i] *= i * 1000f / Rate;
            return Fade(samples, 0.05);
        }

        private static float[] Fade(float[] samples, double seconds)
        {
            var count = Math.Min(samples.Length, (int)(seconds * Rate));
            for (var i = 0; i < count; i++) samples[samples.Length - 1 - i] *= i / (float)count;
            return samples;
        }

        // Entra después de un cuarto de segundo, como lo hace una persona: las notas cortas van lisas.
        private static double Vibrato(double t, double hz, double depth) => 1 + depth * Math.Min(1, Math.Max(0, (t - 0.22) / 0.3)) * Math.Sin(Tau * hz * t);

        // Un parcial más agudo que lo que cabe en el archivo sonaría como otra nota: se calla.
        private static double Partial(double hz, double t) => hz < Rate * 0.45 ? Math.Sin(Tau * hz * t) : 0;

        private static double Pulse(double phase, double step, double width) => Saw(phase, step) - Saw(phase + 1 - width, step);

        // PolyBLEP: redondea el salto de la onda para que no aparezcan notas fantasma en los agudos.
        private static double Saw(double phase, double step)
        {
            var p = phase - Math.Floor(phase);
            var value = 2 * p - 1;
            if (p < step)
            {
                p /= step;
                return value - (2 * p - p * p - 1);
            }

            if (p <= 1 - step) return value;
            p = (p - 1) / step;
            return value - (p * p + 2 * p + 1);
        }
    }
}
