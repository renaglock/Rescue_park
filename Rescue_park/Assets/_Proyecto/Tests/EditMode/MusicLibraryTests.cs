using System;
using NUnit.Framework;
using RescueRanch.Audio;
using RescueRanch.Core;
using UnityEngine;

namespace RescueRanch.Tests
{
    public class MusicLibraryTests
    {
        private static AudioClip Clip(string name) => AudioClip.Create(name, 10, 1, 44100, false);

        [Test]
        public void Find_ByTheNameOfItsScore_OrNothing()
        {
            var track = ScriptableObject.CreateInstance<MusicTrack>();
            track.name = "parque_dia";
            var library = ScriptableObject.CreateInstance<MusicLibrary>();
            library.Set(new[] { null, track });
            Assert.AreSame(track, library.Find("parque_dia"));
            Assert.IsNull(library.Find("parque"), "Sin la pista, el juego sigue en silencio");
        }

        [TestCase(4, 4, 120, 2.0)]
        [TestCase(6, 8, 90, 2.0)]
        [TestCase(3, 4, 60, 3.0)]
        public void BarSeconds_FollowsTempoAndMeter(int beats, int unit, float tempo, double expected)
        {
            var track = ScriptableObject.CreateInstance<MusicTrack>();
            track.Set("Prueba", tempo, beats, unit, true, Array.Empty<MusicLayer>());
            Assert.AreEqual(expected, track.BarSeconds, 1e-9);
        }

        [Test]
        public void Layer_ChangesItsClipOnlyIfItIsSeasonal()
        {
            var clips = Array.ConvertAll(new[] { "flauta", "onda", "acordeon", "campanitas" }, Clip);
            var melody = new MusicLayer("melodia", 1, clips);
            var bass = new MusicLayer("bajo", 2, new[] { clips[0] });
            foreach (Season season in Enum.GetValues(typeof(Season)))
            {
                Assert.AreSame(clips[(int)season], melody.Clip(season));
                Assert.AreSame(clips[0], bass.Clip(season));
            }

            Assert.AreEqual((true, false, 2), (melody.Seasonal, bass.Seasonal, bass.Level));
        }
    }
}
