using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Audio;
using RescueRanch.Core;
using RescueRanch.EditorTools;
using RescueRanch.Story;
using RescueRanch.View;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// La historia contada con imágenes: el paso del tiempo, los toques, el sonido en su momento y el prólogo como datos.
    public class StoryTests
    {
        private StoryData _story;
        private StoryPlayer _player;
        private int _cues;

        // Una imagen sin globos (2 s) y otra con dos globos de 10 letras, que corta la música a 1 s. Fundido de 0,5 s y 10 letras por segundo.
        [SetUp]
        public void SetUp()
        {
            _story = ScriptableObject.CreateInstance<StoryData>();
            _story.fadeSeconds = 0.5f;
            _story.lettersPerSecond = 10f;
            _story.panels = new[]
            {
                new StoryPanel { seconds = 2f },
                new StoryPanel { linesAfter = 1.5f, cueAt = 1f, cutsMusic = true, lines = new[] { new StoryLine { textKey = "a" }, new StoryLine { textKey = "b" } } }
            };
            _player = new StoryPlayer(_story, key => new string(key[0], 10));
            _cues = 0;
            _player.CueReached += _ => _cues++;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_story);

        [Test]
        public void Tick_PanelWithoutLines_PassesByItself()
        {
            _player.Tick(2f);
            Assert.AreEqual(0, _player.PanelIndex, "Todavía se apaga");
            _player.Tick(0.5f);
            Assert.AreEqual(1, _player.PanelIndex);
            Assert.AreEqual(0f, _player.PanelTime);
        }

        [Test]
        public void Darkness_FadesInAndOut()
        {
            Assert.AreEqual(1f, _player.Darkness);
            _player.Tick(0.25f);
            Assert.AreEqual(0.5f, _player.Darkness, 0.001f);
            _player.Tick(1.75f);
            Assert.AreEqual(0f, _player.Darkness, 0.001f);
            _player.Tick(0.25f);
            Assert.AreEqual(0.5f, _player.Darkness, 0.001f);
        }

        [Test]
        public void Tick_PanelWithLines_WaitsForThePlayer()
        {
            GoToLines();
            _player.Tick(1.5f);
            Assert.AreEqual("aaaaaaaaaa", _player.Text);
            _player.Tick(0.5f);
            Assert.AreEqual(5, _player.VisibleLetters);
            _player.Tick(100f);
            Assert.AreEqual(10, _player.VisibleLetters);
            Assert.AreEqual(0, _player.LineIndex, "Nadie lee al mismo ritmo: el globo espera");
        }

        [Test]
        public void Advance_CompletesTheLineThenGoesOnUntilTheEnd()
        {
            GoToLines();
            _player.Tick(1.5f);
            _player.Advance();
            Assert.AreEqual((0, 10), (_player.LineIndex, _player.VisibleLetters));
            _player.Advance();
            Assert.AreEqual((1, 0), (_player.LineIndex, _player.VisibleLetters));
            _player.Advance();
            _player.Advance();
            Assert.IsFalse(_player.IsFinished, "Primero se apaga la imagen");
            _player.Tick(0.5f);
            Assert.IsTrue(_player.IsFinished);
            Assert.AreEqual(1f, _player.Darkness);
        }

        [Test]
        public void Cue_SoundsOnceInItsMoment()
        {
            GoToLines();
            _player.Tick(0.9f);
            Assert.AreEqual(0, _cues);
            _player.Tick(0.2f);
            _player.Tick(5f);
            Assert.AreEqual(1, _cues);
        }

        [Test]
        public void Advance_BeforeTheCue_StillReachesIt()
        {
            GoToLines();
            _player.Advance();
            Assert.AreEqual(0, _player.LineIndex);
            Assert.AreEqual(1, _cues, "Sin esto la música seguiría después de cerrar el candado");
        }

        [Test]
        public void Advance_WhileThePanelAppears_FadesOutFromThere()
        {
            _player.Tick(0.1f);
            _player.Advance();
            Assert.AreEqual(0.8f, _player.Darkness, 0.001f, "La imagen no destella");
            _player.Tick(0.1f);
            Assert.AreEqual(1, _player.PanelIndex);
        }

        [Test]
        public void PanelLeft_IsRaisedBeforeTheNextPanelsCue()
        {
            var events = new List<string>();
            _story.panels[1].cueAt = 0f;
            _player.PanelLeft += () => events.Add("sale");
            _player.CueReached += _ => events.Add("suena");
            GoToLines();
            Assert.AreEqual(new[] { "sale", "suena" }, events.ToArray(), "Al revés, el corte callaría el sonido que recién parte");
        }

        // Decisión 24: en vertical, el prólogo y el parque quedarían en una franja.
        [Test]
        public void Phone_NeverTurnsToPortrait()
        {
            Assert.AreEqual(UIOrientation.AutoRotation, PlayerSettings.defaultInterfaceOrientation);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortrait || PlayerSettings.allowedAutorotateToPortraitUpsideDown);
            Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeLeft && PlayerSettings.allowedAutorotateToLandscapeRight);
        }

        [Test]
        public void Skip_FinishesAtOnce()
        {
            _player.Skip();
            _player.Tick(1f);
            _player.Advance();
            Assert.IsTrue(_player.IsFinished);
            Assert.AreEqual(0, _player.PanelIndex);
        }

        [Test]
        public void Layer_MovesInWholePixelsAndFollowsTheCameraByItsParallax()
        {
            var layer = new StoryLayer { to = new Vector2(10f, 0f), moveStart = 1f, moveSeconds = 2f, parallax = 0.5f, fps = 4f };
            Assert.AreEqual(new Vector2Int(0, 0), layer.PositionAt(1f, Vector2.zero));
            Assert.AreEqual(new Vector2Int(5, 0), layer.PositionAt(2f, Vector2.zero));
            Assert.AreEqual(new Vector2Int(14, 0), layer.PositionAt(9f, new Vector2(8f, 0f)));
            Assert.AreEqual(new[] { 0, 1, 0 }, new[] { 0f, 0.3f, 0.5f }.Select(t => layer.FrameAt(t, 2)).ToArray());
        }

        [Test]
        public void Prologue_HasItsArtItsMusicAndItsTexts()
        {
            var story = AssetDatabase.LoadAssetAtPath<StoryData>(StoryAssetCreator.ProloguePath);
            var art = AssetDatabase.LoadAssetAtPath<ArtLibrary>(ArtGenerator.LibraryPath);
            Assert.IsNotNull(story, "Corre Rescue Ranch > Armar escenas del juego");
            foreach (var layer in story.panels.SelectMany(p => p.layers))
                if (layer.fps > 0f) Assert.Greater(art.Sequence(layer.sheet, layer.frame).Length, 1, layer.sheet);
                else Assert.IsNotNull(art.Get(layer.sheet, layer.frame), layer.sheet);

            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<MusicLibrary>(MusicLibraryBuilder.LibraryPath).Find(story.music), story.music);
            Assert.IsNotNull(story.ambience);
            Assert.AreEqual(1, story.panels.Count(p => p.cutsMusic), "La música se corta al cerrar el candado, y solo ahí");
            var keys = new HashSet<string>(File.ReadLines(LocalizationBuilder.SourcePath).Select(l => l.Split('\t')[0]));
            foreach (var line in story.panels.SelectMany(p => p.lines))
            {
                Assert.Contains(line.speakerKey, keys.ToList());
                Assert.Contains(line.textKey, keys.ToList());
            }
        }

        [Test]
        public void EveryLineOfANeighbor_HasItsPortrait_AndNoOneElseDoes()
        {
            var art = AssetDatabase.LoadAssetAtPath<ArtLibrary>(ArtGenerator.LibraryPath);
            var neighbors = new[] { "persona_rosa", "persona_ana", "persona_tito" };
            var lines = AssetDatabase.FindAssets("t:StoryData", new[] { StoryAssetCreator.Folder }).Select(id => AssetDatabase.LoadAssetAtPath<StoryData>(AssetDatabase.GUIDToAssetPath(id)))
                .SelectMany(s => s.panels).SelectMany(p => p.lines).ToList();
            foreach (var line in lines)
            {
                var sheet = TalkingFace.SheetOf(line);
                Assert.AreEqual(neighbors.Contains(line.speakerKey), sheet != null, $"{line.speakerKey} en {line.textKey}");
                if (sheet == null) continue;
                foreach (var moment in new[] { "", TalkingFace.Talking, TalkingFace.Blinking }) Assert.IsNotNull(art.Get(sheet, line.expression + moment), line.textKey);
            }

            Assert.Greater(lines.Count(l => TalkingFace.SheetOf(l) != null), 30);
        }

        // PC de 16:9 y 16:10, monitor y teléfono de 21:9, el móvil de las maquetas y tableta de 4:3.
        [TestCase(1280, 720)]
        [TestCase(1440, 900)]
        [TestCase(3440, 1440)]
        [TestCase(2520, 1080)]
        [TestCase(844, 390)]
        [TestCase(1024, 768)]
        [TestCase(2048, 1536)]
        public void Prologue_BackgroundsCoverTheScreenDuringTheWholePan(int width, int height)
        {
            var (_, seenWidth, seenHeight) = PixelFit.For(width, height);
            var story = AssetDatabase.LoadAssetAtPath<StoryData>(StoryAssetCreator.ProloguePath);
            var art = AssetDatabase.LoadAssetAtPath<ArtLibrary>(ArtGenerator.LibraryPath);
            var checkedLayers = 0;
            foreach (var panel in story.panels)
                foreach (var layer in panel.layers.Where(l => l.fps <= 0f && art.Get(l.sheet, l.frame).rect.width == 480f))
                    foreach (var time in new[] { 0f, panel.panSeconds })
                    {
                        var camera = panel.CameraAt(time);
                        var offset = layer.PositionAt(time, camera) - camera;
                        Assert.LessOrEqual(Mathf.Abs(offset.x), (480 - seenWidth) / 2, layer.sheet);
                        Assert.LessOrEqual(Mathf.Abs(offset.y), (320 - seenHeight) / 2, layer.sheet);
                        checkedLayers++;
                    }

            Assert.Greater(checkedLayers, 0);
        }

        private void GoToLines()
        {
            _player.Tick(2f);
            _player.Tick(0.5f);
        }
    }
}
