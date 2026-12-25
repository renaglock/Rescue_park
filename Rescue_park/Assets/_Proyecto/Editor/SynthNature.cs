using System;
using System.Collections.Generic;

namespace RescueRanch.EditorTools
{
    /// La voz de cada especie y los ambientes, hechos con ondas como los de Synth. Provisorios: musica.md propone grabar los
    /// ambientes en el sur.
    public static class SynthNature
    {
        private const float VoicePeak = 0.5f;

        /// La voz de cada especie, por su id. El okapi no está: se comunica con sonidos que no oímos (musica.md).
        public static readonly IReadOnlyDictionary<string, Func<float[]>> Voices = new Dictionary<string, Func<float[]>>
        {
            { "Conejo", () => Voice(0.24f, k => 950f + 350f * (k * 2f % 1f), k => Syllable(k, 2)) },
            { "Erizo", () => Voice(0.42f, k => 260f, k => Syllable(k, 3), breath: 0.9f) },
            { "Ardilla", () => Voice(0.36f, k => 2400f - 900f * (k * 4f % 1f), k => Syllable(k, 4)) },
            { "Tortuga", () => Voice(0.5f, k => 150f, k => Syllable(k, 1), breath: 0.8f) },
            { "Mapache", () => Voice(0.45f, k => 520f + 160f * Hump(k), k => Syllable(k, 1) * Flutter(k, 11f), buzz: 0.4f) },
            { "ZorroRojo", () => Voice(0.4f, k => 650f + 600f * Hump(k * 2f % 1f), k => Syllable(k, 2), buzz: 0.25f) },
            { "Ciervo", () => Voice(0.6f, k => 250f - 60f * k + 8f * Wave(k, 6f), k => Syllable(k, 1), breath: 0.1f, buzz: 0.6f) },
            { "PandaRojo", () => Voice(0.42f, k => (k < 0.5f ? 1300f : 1050f) + 250f * Hump(k * 2f % 1f), k => Syllable(k, 2)) },
            { "Tucan", () => Voice(0.46f, k => 380f - 90f * (k * 2f % 1f), k => Syllable(k, 2) * Flutter(k, 14f), buzz: 0.7f) },
            { "Capibara", () => Voice(0.4f, k => 1100f + 700f * k, k => Syllable(k, 1) * Flutter(k, 5f)) },
            { "Coati", () => Voice(0.36f, k => 1700f + 500f * (k * 3f % 1f), k => Syllable(k, 3), breath: 0.1f) },
            { "Perezoso", () => Voice(0.8f, k => 900f - 250f * k, k => Syllable(k, 1), breath: 0.1f) },
            { "Guacamayo", () => Voice(0.5f, k => 820f - 200f * (k * 2f % 1f), k => Syllable(k, 2) * Flutter(k, 20f), breath: 0.25f, buzz: 0.8f) },
            { "MonoCapuchino", () => Voice(0.42f, k => 1000f + 900f * (k * 3f % 1f), k => Syllable(k, 3), buzz: 0.1f) },
            // El tapir silba de verdad.
            { "Tapir", () => Voice(0.55f, k => 1900f + 700f * Hump(k), k => Syllable(k, 1)) }
        };

        /// Los ambientes que se repiten. El viento es el de la historia (Synth.Wind).
        public static readonly IReadOnlyDictionary<string, Func<float[]>> Ambiences = new Dictionary<string, Func<float[]>>
        {
            { "pajaros", Birds }, { "grillos", Crickets }, { "agua", Water }
        };

        // Trinos sueltos de tres pájaros, con silencios; empieza y termina callado, así la unión no se nota.
        private static float[] Birds()
        {
            var loop = new float[Synth.LoopLength(12f)];
            var trill = Voice(0.45f, k => 3300f + 500f * (k * 5f % 1f), k => Syllable(k, 5));
            var call = Voice(0.55f, k => k < 0.5f ? 2500f : 2050f, k => Syllable(k, 2));
            var whistle = Voice(0.7f, k => 1800f + 600f * Hump(k), k => Syllable(k, 1));
            foreach (var (song, second, volume) in new[]
                     {
                         (trill, 0.6f, 0.5f), (call, 1.9f, 0.7f), (trill, 3.7f, 0.3f), (whistle, 4.6f, 0.45f), (call, 6.4f, 0.4f),
                         (trill, 7.3f, 0.6f), (trill, 7.9f, 0.35f), (whistle, 9.4f, 0.3f), (call, 10.6f, 0.6f)
                     }) Add(loop, song, second, volume);
            return loop;
        }

        // Dos grillos que no van a la par.
        private static float[] Crickets()
        {
            var loop = new float[Synth.LoopLength(6f)];
            var near = Voice(0.18f, k => 4200f, k => Syllable(k, 3));
            var far = Voice(0.24f, k => 3700f, k => Syllable(k, 4));
            for (var i = 0; i < 10; i++) Add(loop, near, 0.1f + i * 0.6f, 0.5f);
            for (var i = 0; i < 6; i++) Add(loop, far, 0.42f + i, 0.25f);
            return loop;
        }

        // El arroyo: un soplo parejo y gotas que suben de tono.
        private static float[] Water()
        {
            var loop = Synth.Loop(6f, 0.5f, t => Synth.Noise(t) * 0.9f, 0.12f);
            var random = new Random(7);
            for (var i = 0; i < 40; i++)
            {
                var hz = 450f + 600f * (float)random.NextDouble();
                Add(loop, Voice(0.06f, k => hz * (1f + 0.5f * k), k => Syllable(k, 1)), 0.05f + 5.8f * (float)random.NextDouble(), 0.12f + 0.15f * (float)random.NextDouble());
            }

            return loop;
        }

        private static void Add(float[] loop, float[] sound, float second, float volume)
        {
            var start = (int)(second * Synth.Rate);
            for (var i = 0; i < sound.Length && start + i < loop.Length; i++) loop[start + i] = Math.Max(-0.98f, Math.Min(0.98f, loop[start + i] + sound[i] * volume));
        }

        // hz y volume reciben cuánto va del sonido, de 0 a 1. breath: cuánto es aire en vez de tono. buzz: qué tan áspero.
        private static float[] Voice(float seconds, Func<float, float> hz, Func<float, float> volume, float breath = 0f, float buzz = 0f)
        {
            var samples = new float[(int)(seconds * Synth.Rate)];
            var (phase, peak, air) = (0f, 0.001f, 0f);
            for (var i = 0; i < samples.Length; i++)
            {
                var k = i / (float)samples.Length;
                phase = (phase + hz(k) / Synth.Rate) % 1f;
                air += (Synth.Noise(i / (float)Synth.Rate) - air) * 0.35f;
                var tone = Wave(phase, 1f) * (1f - buzz) + (0.6f * Wave(phase, 2f) + 0.4f * Wave(phase, 3f)) * buzz;
                samples[i] = (tone * (1f - breath) + air * breath) * volume(k);
                peak = Math.Max(peak, Math.Abs(samples[i]));
            }

            for (var i = 0; i < samples.Length; i++) samples[i] *= VoicePeak / peak;
            return samples;
        }

        // Cada sílaba entra rápido y se apaga; nunca empieza ni termina de golpe.
        private static float Syllable(float k, int count)
        {
            var part = k * count % 1f;
            return Math.Min(1f, part / 0.15f) * (float)Math.Pow(1f - part, 0.8f);
        }

        private static float Flutter(float k, float times) => 0.65f + 0.35f * Wave(k, times);

        private static float Hump(float k) => (float)Math.Sin(Math.PI * k);

        private static float Wave(float k, float times) => (float)Math.Sin(2 * Math.PI * k * times);
    }
}
