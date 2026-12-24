using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Audio;
using RescueRanch.Core;
using RescueRanch.Game;
using RescueRanch.Playtest;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace RescueRanch.Tests
{
    /// La música conectada al juego de verdad: el menú, el parque, la hora, el modo edición, dormir y el nivel.
    public class GameMusicTests
    {
        private string _savePath;

        [SetUp]
        public void SetUp() => _savePath = Path.Combine(Application.temporaryCachePath, $"musica-{Guid.NewGuid():N}.json");

        [TearDown]
        public void TearDown()
        {
            if (GameRoot.Instance != null) Object.Destroy(GameRoot.Instance.gameObject);
            if (File.Exists(_savePath)) File.Delete(_savePath);
        }

        [UnityTest]
        public IEnumerator MenuAndPark_EachPlaceBringsItsTrack()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/Boot.unity");
            yield return GameFlowTests.WaitForScene(GameRoot.MenuScene);
            var root = GameRoot.Instance;
            root.SavePath = _savePath;
            var music = root.Music.Manager;
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length, "Sin nadie que escuche, el menú queda mudo");
            yield return Plays(music, "aguas_tibias");

            root.NewGame();
            yield return GameFlowTests.SkipPrologue();
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length);
            var scene = Object.FindAnyObjectByType<SanctuaryController>();
            Assert.AreSame(root.Music, scene.Music);
            yield return Plays(music, MusicRules.Track(new MusicState { Place = MusicPlace.Park, Hour = scene.Session.Clock.Hour }, music.Library.Settings));
            CollectionAssert.AreEqual(new[] { true, true, false }, new[] { "guitarra", "melodia", "bajo" }.Select(l => MusicRules.LayerVolume(Layer(music, l), music.State) > 0f), "El refugio suena solo con guitarra y melodía");

            scene.Session.Tick(scene.Session.Clock.SecondsUntil(20f));
            yield return null;
            Assert.AreEqual("parque_noche", music.Coming.name);

            root.BackToMenu();
            yield return GameFlowTests.WaitForScene(GameRoot.MenuScene);
            yield return Plays(music, "aguas_tibias");
        }

        [UnityTest]
        public IEnumerator Park_EditingSleepingAndLevel_ReachTheMusic()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/PruebaDiaUno.unity");
            yield return null;
            var scene = Object.FindAnyObjectByType<SanctuaryController>();
            var music = scene.Music.Manager;
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length);
            var editMode = Object.FindAnyObjectByType<EditModeController>();
            editMode.SetEditing(true);
            Assert.IsTrue(music.State.Editing);
            editMode.SetEditing(false);
            Assert.IsFalse(music.State.Editing);

            // El nivel nuevo se escucha recién a la mañana siguiente, cuando callan los jingles.
            scene.Session.Tick(scene.Session.Clock.SecondsUntil(scene.Session.Content.Economy.sleepFromHour));
            scene.Session.Level.AddSatisfiedVisitors(1000);
            Assert.IsTrue(scene.Session.Level.Sleep(new[] { scene.Session.Animals[0], scene.Session.Animals[0], scene.Session.Animals[0] }, _ => Animals.Zone.Forest, scene.Session.Wallet));
            Assert.AreEqual(1, music.State.Level);
            Assert.AreEqual(SleepResult.Slept, scene.Sleep());
            var jingles = music.GetComponents<AudioSource>()[0];
            yield return Until(() => jingles.isPlaying && jingles.clip == Layer(music, "jingle_dormir", "mezcla").Clip(Season.Spring), "suene la canción de cuna");
            Assert.AreEqual(1, music.State.Level, "Bajo un jingle no se oiría entrar la capa nueva");
            // Se salta lo que queda de la canción de cuna, para no esperar.
            jingles.Stop();
            yield return Until(() => jingles.isPlaying && jingles.clip == Layer(music, "jingle_nivel", "mezcla").Clip(Season.Spring), "suene la fanfarria del nivel");
            jingles.Stop();
            yield return Until(() => music.State.Level == 2, "suba el nivel de la música");
        }

        [UnityTest]
        public IEnumerator Park_SeasonSceneAndSilence_ReachTheMusic()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/PruebaDiaUno.unity");
            yield return null;
            var scene = Object.FindAnyObjectByType<SanctuaryController>();
            var music = scene.Music.Manager;
            scene.Session.Tick(7 * GameClock.SecondsPerDay);
            Assert.AreEqual(Season.Summer, scene.Session.Clock.Season);
            Assert.AreEqual(Season.Summer, music.State.Season);

            music.PlayJingle("jingle_nivel");
            scene.Music.EnterScene("rosa");
            Assert.IsFalse(music.HasJingles, "Lo que esperaba en el parque no suena en la escena");
            yield return Plays(music, "rosa");
            scene.Music.Silence();
            Assert.IsNull(music.Playing);
            // La partida ya no manda: las horas que pasan no traen de vuelta la música del parque.
            scene.Session.Tick(scene.Session.Clock.SecondsUntil(20f));
            yield return null;
            Assert.IsNull(music.Coming);
            scene.Music.Enter(scene.Session, MusicPlace.Park);
            yield return Plays(music, "parque_noche");
        }

        // La sala de música detiene el reloj y, al cerrarse, devuelve la música del parque.
        [UnityTest]
        public IEnumerator MusicRoom_OpensListensAndGivesTheMusicBack()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/PruebaDiaUno.unity");
            yield return null;
            var scene = Object.FindAnyObjectByType<SanctuaryController>();
            var music = scene.Music.Manager;
            var room = Object.FindAnyObjectByType<MusicRoom>();
            room.Toggle();
            Assert.IsTrue(scene.Session.Clock.IsPaused);
            Assert.IsFalse(scene.Controls.FindActionMap("Jugador").enabled, "Con la sala abierta no se entra al modo edición");
            music.State.Scene = "rosa";
            music.Muted.Add("guitarra");
            music.Refresh();
            yield return Plays(music, "rosa");
            room.Toggle();
            Assert.IsFalse(scene.Session.Clock.IsPaused);
            Assert.IsTrue(scene.Controls.FindActionMap("Jugador").enabled);
            CollectionAssert.IsEmpty(music.Muted);
            Assert.IsNull(music.State.Scene);
            Assert.That(music.Coming.name, Does.StartWith("parque_"));
        }

        private static MusicLayer Layer(MusicManager music, string layer) => music.Playing.Layers.First(l => l.Name == layer);

        private static MusicLayer Layer(MusicManager music, string track, string layer) => music.Library.Find(track).Layers.First(l => l.Name == layer);

        private static IEnumerator Plays(MusicManager music, string track) => Until(() => music.Playing != null && music.Playing.name == track, $"suene {track}");

        private static IEnumerator Until(Func<bool> done, string what)
        {
            for (var start = Time.realtimeSinceStartup; !done();)
            {
                if (Time.realtimeSinceStartup - start > 20f) Assert.Fail($"Se esperaba que {what}");
                yield return null;
            }
        }
    }
}
