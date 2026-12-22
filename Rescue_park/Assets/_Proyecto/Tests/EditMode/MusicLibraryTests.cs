using System;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Audio;
using RescueRanch.Core;
using RescueRanch.EditorTools;
using RescueRanch.Game;
using UnityEditor;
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

        // La biblioteca de verdad: cada partitura con su audio, y todas las capas del mismo largo justo. Con una muestra de diferencia,
        // las capas se irían desfasando en cada vuelta del loop.
        [Test]
        public void Library_EveryScoreIsConnected_WithLayersOfTheExactLength()
        {
            var library = AssetDatabase.LoadAssetAtPath<MusicLibrary>(MusicLibraryBuilder.LibraryPath);
            foreach (var score in MusicScores.LoadAll())
            {
                var track = library.Find(score.Name);
                Assert.IsNotNull(track, score.Name);
                Assert.AreEqual(score.Samples(SynthVoices.Rate) / (double)SynthVoices.Rate / score.Bars, track.BarSeconds, 1e-5, score.Name);
                var length = MusicFiles.LengthOf(score, SynthVoices.Rate);
                foreach (var layer in track.Layers)
                    foreach (Season season in Enum.GetValues(typeof(Season)))
                        Assert.AreEqual((SynthVoices.Rate, length), (layer.Clip(season).frequency, layer.Clip(season).samples), $"{score.Name}/{layer.Name}");
            }
        }

        // Sin cargarse solas y comprimidas en memoria: si no, abrir el juego cargaría los 40 minutos de música. En la Web van
        // descomprimidas (MusicImportRules).
        [Test]
        public void Library_ClipsWaitToBeAsked()
        {
            var library = AssetDatabase.LoadAssetAtPath<MusicLibrary>(MusicLibraryBuilder.LibraryPath);
            var loadType = EditorUserBuildSettings.activeBuildTarget == BuildTarget.WebGL ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory;
            foreach (var clip in library.Tracks.SelectMany(t => t.Layers).SelectMany(l => new[] { l.Clip(Season.Spring), l.Clip(Season.Winter) }))
                Assert.AreEqual((loadType, false, true), (clip.loadType, clip.preloadAudioData, clip.loadInBackground), clip.name);
        }

        // La Web comprime en bloques de 1.024 muestras y rellena el último con silencio: un loop de otro largo deja un hueco en cada vuelta.
        [Test]
        public void Library_EveryLoopFillsWholeWebBlocks()
        {
            var library = AssetDatabase.LoadAssetAtPath<MusicLibrary>(MusicLibraryBuilder.LibraryPath);
            foreach (var track in library.Tracks.Where(t => t.Loops))
                Assert.AreEqual(0, track.Layers[0].Clip(Season.Spring).samples % 1024, track.name);
        }

        // Un nombre mal escrito solo avisa en la consola y deja la escena sin su música.
        [Test]
        public void Library_HasEveryTrackTheGameAsksFor()
        {
            var library = AssetDatabase.LoadAssetAtPath<MusicLibrary>(MusicLibraryBuilder.LibraryPath);
            var places = Enum.GetValues(typeof(MusicPlace)).Cast<MusicPlace>().SelectMany(place => Enumerable.Range(0, 24).Select(hour => new MusicState { Place = place, Hour = hour }));
            var names = places.Append(new MusicState { Rescue = true }).Select(state => MusicRules.Track(state, library.Settings)).Concat(GameMusic.Jingles).Distinct().ToList();
            Assert.Greater(names.Count, 10);
            foreach (var name in names) Assert.IsNotNull(library.Find(name), name);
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
