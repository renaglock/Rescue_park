using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Audio;
using RescueRanch.Core;
using RescueRanch.EditorTools;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Los pájaros, los grillos, el viento, el agua y la voz de cada especie.
    public class AmbienceTests
    {
        private const float Far = float.PositiveInfinity;

        [Test]
        public void Mix_DayHasBirdsAndNightHasCrickets()
        {
            var day = AmbienceRules.Mix(12, Season.Summer, Far);
            Assert.AreEqual((1f, 0f), (day.Birds, day.Crickets));
            foreach (var hour in new[] { 20, 23, 0, 5 })
            {
                var night = AmbienceRules.Mix(hour, Season.Summer, Far);
                Assert.AreEqual((0f, 1f), (night.Birds, night.Crickets), $"A las {hour}");
            }
        }

        [Test]
        public void Mix_Winter_IsWindWithoutCricketsNorWater()
        {
            var night = AmbienceRules.Mix(23, Season.Winter, 0f);
            Assert.AreEqual((0f, 1f, 0f), (night.Crickets, night.Wind, night.Water));
            Assert.Less(AmbienceRules.Mix(12, Season.Winter, Far).Birds, 0.5f);
            Assert.Less(AmbienceRules.Mix(12, Season.Summer, Far).Wind, 0.5f);
        }

        [Test]
        public void Mix_WaterGrowsAsItGetsCloser()
        {
            Assert.AreEqual(0f, AmbienceRules.Mix(12, Season.Summer, Far).Water);
            Assert.AreEqual(1f, AmbienceRules.Mix(12, Season.Summer, 0f).Water);
            Assert.Greater(AmbienceRules.Mix(12, Season.Summer, 2f).Water, AmbienceRules.Mix(12, Season.Summer, 4f).Water);
        }

        [Test]
        public void WaterDistance_FindsTheNearestCellWithinReach()
        {
            Assert.AreEqual(2f, AmbienceRules.WaterDistance(new Vector2(0.5f, 0.5f), (x, y) => y == 0 && (x == 2 || x == -4)), 1e-4f);
            Assert.AreEqual(Far, AmbienceRules.WaterDistance(Vector2.zero, (x, y) => x > 20));
        }

        [Test]
        public void Voices_EverySpeciesHasItsOwn_ExceptTheOkapi()
        {
            var species = CsvParser.ParseWithHeader(TestData.Read("especies.csv")).Select(r => IdUtil.ToId(r["especie"]));
            CollectionAssert.AreEquivalent(species.Where(s => s != "Okapi"), SynthNature.Voices.Keys, "Al okapi no se le oye (musica.md)");
            CollectionAssert.AreEquivalent(SynthNature.Voices.Keys, SoundGenerator.VoiceClips().Select(c => c.name), "Corre Rescue Ranch > Generar sonidos");
        }

        [Test]
        public void Voices_AreShortAndDoNotSaturateNorClick()
        {
            foreach (var voice in SynthNature.Voices)
            {
                var samples = voice.Value();
                Assert.That(samples.Length, Is.InRange(Synth.Rate / 10, Synth.Rate), voice.Key);
                Assert.That(samples.Max(Math.Abs), Is.InRange(0.3f, 0.99f), voice.Key);
                Assert.Less(Math.Abs(samples[0]), 0.05f, voice.Key);
                Assert.Less(Math.Abs(samples[samples.Length - 1]), 0.05f, voice.Key);
            }
        }

        [Test]
        public void Ambiences_LoopWithoutAJump()
        {
            foreach (var ambience in SynthNature.Ambiences.Append(new System.Collections.Generic.KeyValuePair<string, Func<float[]>>("viento", Synth.Wind)))
            {
                var samples = ambience.Value();
                Assert.AreEqual(0, samples.Length % Synth.Block, $"{ambience.Key}: bloques enteros para la Web");
                Assert.That(samples.Max(Math.Abs), Is.InRange(0.05f, 0.99f), ambience.Key);
                // La unión se compara con lo que pasa justo al lado, no con toda la pista.
                var near = Synth.Rate / 20;
                var step = Enumerable.Range(1, near).Max(i => Math.Max(Math.Abs(samples[i] - samples[i - 1]), Math.Abs(samples[samples.Length - i] - samples[samples.Length - i - 1])));
                Assert.LessOrEqual(Math.Abs(samples[0] - samples[samples.Length - 1]), step + 0.01f, ambience.Key);
                CollectionAssert.AreEqual(samples, ambience.Value(), "El mismo WAV en cada corrida");
                Assert.IsTrue(File.Exists($"{SoundGenerator.EffectsFolder}/{ambience.Key}.wav"), ambience.Key);
            }
        }
    }
}
