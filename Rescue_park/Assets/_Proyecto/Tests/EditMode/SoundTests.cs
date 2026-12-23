using System;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Audio;
using RescueRanch.EditorTools;

namespace RescueRanch.Tests
{
    public class SoundTests
    {
        [Test]
        public void Synth_SoundsAreShortAndInRange()
        {
            foreach (var sound in new Func<float[]>[] { Synth.Step, Synth.Pop, Synth.Coin, Synth.Eat, Synth.Click })
            {
                var samples = sound();
                Assert.That(samples.Length, Is.InRange(Synth.Rate / 100, Synth.Rate / 2));
                Assert.That(samples.Max(Math.Abs), Is.InRange(0.05f, 1f), "Se oye y no satura");
            }

            Assert.AreEqual(Synth.Step(), Synth.Step(), "El mismo WAV en cada corrida");
        }

        [Test]
        public void Synth_StorySoundsDoNotSaturateAndTheWindLoops()
        {
            foreach (var sound in new Func<float[]>[] { Synth.Wind, Synth.Truck, Synth.Padlock })
            {
                var samples = sound();
                Assert.That(samples.Max(Math.Abs), Is.InRange(0.05f, 0.99f), "Se oye y no satura");
            }

            var wind = Synth.Wind();
            var step = Enumerable.Range(1, wind.Length - 1).Max(i => Math.Abs(wind[i] - wind[i - 1]));
            Assert.LessOrEqual(Math.Abs(wind[0] - wind[wind.Length - 1]), step, "La unión del loop no salta");
        }

        [Test]
        public void Wav_HasTheRightHeader()
        {
            var bytes = Wav.Encode(new[] { 0f, 1f, -1f }, 22050);
            Assert.AreEqual(44 + 6, bytes.Length);
            Assert.AreEqual("RIFF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
            Assert.AreEqual(22050, BitConverter.ToInt32(bytes, 24));
            Assert.AreEqual(short.MaxValue, BitConverter.ToInt16(bytes, 46));
        }

        [Test]
        public void Volumes_AreDecibelsWithSilenceAtZero()
        {
            Assert.AreEqual(0f, AudioVolumes.ToDecibels(1f), 1e-4f);
            Assert.AreEqual(-6.02f, AudioVolumes.ToDecibels(0.5f), 0.01f);
            Assert.AreEqual(AudioVolumes.SilenceDb, AudioVolumes.ToDecibels(0f));
            foreach (var slider in RescueRanch.UI.OptionsView.Volumes) Assert.IsNotNull(AudioVolumes.Parameter(slider), slider);
        }

        [Test]
        public void Mixer_HasTheGroupsAndTheExposedVolumes()
        {
            var mixer = SoundGenerator.Mixer();
            Assert.IsNotNull(mixer, "Corre Rescue Ranch > Generar sonidos");
            foreach (var group in SoundGenerator.Groups) Assert.IsNotNull(SoundGenerator.Group(group), group);
            foreach (var slider in RescueRanch.UI.OptionsView.Volumes)
                Assert.IsTrue(mixer.GetFloat(AudioVolumes.Parameter(slider), out _), slider);
            Assert.AreEqual(SoundGenerator.Files.Count, Enum.GetValues(typeof(Sfx)).Length);
            Assert.IsTrue(SoundGenerator.Clips().All(c => c != null));
        }
    }
}
