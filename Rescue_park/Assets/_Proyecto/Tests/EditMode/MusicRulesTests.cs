using System;
using NUnit.Framework;
using RescueRanch.Audio;

namespace RescueRanch.Tests
{
    public class MusicRulesTests
    {
        private static readonly MusicSettings Settings = new MusicSettings();

        [TestCase(5, "parque_noche")]
        [TestCase(6, "parque_manana")]
        [TestCase(10, "parque_dia")]
        [TestCase(17, "parque_tarde")]
        [TestCase(20, "parque_noche")]
        [TestCase(0, "parque_noche")]
        public void Track_InThePark_FollowsTheHour(int hour, string expected) => Assert.AreEqual(expected, MusicRules.Track(new MusicState { Place = MusicPlace.Park, Hour = hour }, Settings));

        [TestCase(MusicPlace.Menu, "aguas_tibias")]
        [TestCase(MusicPlace.Forest, "bosque")]
        [TestCase(MusicPlace.Jungle, "selva")]
        public void Track_OtherPlaces_HaveTheirOwn(MusicPlace place, string expected) => Assert.AreEqual(expected, MusicRules.Track(new MusicState { Place = place, Hour = 12 }, Settings));

        [Test]
        public void Track_SceneBeatsRescueAndRescueBeatsThePlace()
        {
            var state = new MusicState { Place = MusicPlace.Forest, Rescue = true };
            Assert.AreEqual("rescate", MusicRules.Track(state, Settings));
            state.Scene = "rosa";
            Assert.AreEqual("rosa", MusicRules.Track(state, Settings));
        }

        [Test]
        public void Track_Silence_BeatsEverything() =>
            Assert.IsNull(MusicRules.Track(new MusicState { Place = MusicPlace.Forest, Rescue = true, Scene = "rosa", Silent = true }, Settings));

        [TestCase("bajo", 2, 1, false, 0f)]
        [TestCase("bajo", 2, 2, false, 1f)]
        [TestCase("melodia", 1, 5, true, 0f)]
        [TestCase("percusion", 4, 5, true, 0f)]
        [TestCase("marimba", 3, 5, true, 1f)]
        public void LayerVolume_DependsOnLevelAndEditing(string layer, int layerLevel, int level, bool editing, float expected) =>
            Assert.AreEqual(expected, MusicRules.LayerVolume(new MusicLayer(layer, layerLevel, new UnityEngine.AudioClip[1]), new MusicState { Level = level, Editing = editing }));

        [TestCase(10.0, 10.0, 12.0)]
        [TestCase(11.0, 10.0, 12.0)]
        // Quedan 50 ms para el final del compás: no alcanza a prepararse y espera el siguiente.
        [TestCase(11.95, 10.0, 14.0)]
        [TestCase(9.0, 10.0, 10.0)]
        public void NextBar_IsTheFirstOneWithTimeToPrepare(double now, double start, double expected) => Assert.AreEqual(expected, MusicRules.NextBar(now, start, 2.0, 0.1), 1e-9);
    }
}
