using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Story;

namespace RescueRanch.Tests
{
    /// El retrato que conversa: qué cuadro toca en cada momento.
    public class TalkingFaceTests
    {
        private const float Step = 1f / 60f;

        private readonly StoryLine _rosa = new StoryLine { speakerKey = "persona_rosa", expression = "alegre" };
        private TalkingFace _face;

        [SetUp]
        public void SetUp()
        {
            _face = new TalkingFace(new Random(7));
            _face.Turn(_rosa);
        }

        private List<string> Watch(float seconds, bool writing)
        {
            var frames = new List<string>();
            for (var time = 0f; time < seconds; time += Step)
            {
                _face.Tick(Step, writing);
                frames.Add(_face.Frame);
            }

            return frames;
        }

        [Test]
        public void Blinks_EveryThreeToSixSeconds()
        {
            var frames = Watch(120f, false);
            var starts = Enumerable.Range(1, frames.Count - 1).Where(i => frames[i].EndsWith(TalkingFace.Blinking) && !frames[i - 1].EndsWith(TalkingFace.Blinking)).ToList();
            Assert.Greater(starts.Count, 15);
            for (var i = 1; i < starts.Count; i++) Assert.That((starts[i] - starts[i - 1]) * Step, Is.InRange(TalkingFace.MinBlink, TalkingFace.MaxBlink + 0.3f));
            Assert.Less(frames.Count(f => f.EndsWith(TalkingFace.Blinking)), frames.Count / 10, "Parpadear es un instante");
        }

        [Test]
        public void MovesItsMouth_OnlyWhileTheTextIsWritten()
        {
            var talking = Watch(1f, true);
            Assert.AreEqual("alegre" + TalkingFace.Talking, talking[0], "Abre la boca con la primera letra");
            Assert.IsTrue(talking.Contains("alegre"), "Y la cierra entre palabras");
            Assert.AreEqual("alegre", Watch(1f, false).Distinct().Single(), "Callada, no la mueve");
        }

        [Test]
        public void Enters_OnlyWhenSomeoneElseSpeaks()
        {
            Assert.AreEqual("retratos/rosa", _face.Sheet);
            Assert.AreEqual(0f, _face.Entrance);
            Watch(1f, false);
            Assert.AreEqual(1f, _face.Entrance);
            _face.Turn(new StoryLine { speakerKey = "persona_rosa", expression = "pena" });
            Assert.AreEqual((1f, "pena"), (_face.Entrance, _face.Frame), "Es la misma persona: solo cambia la cara");
            _face.Turn(new StoryLine { speakerKey = "persona_ana", expression = "pena" });
            Assert.AreEqual((0f, "retratos/ana"), (_face.Entrance, _face.Sheet));
        }

        [Test]
        public void LinesWithoutAnExpression_HaveNoPortrait()
        {
            _face.Turn(new StoryLine { speakerKey = "persona_visitante" });
            Assert.IsNull(_face.Sheet);
            _face.Turn(null);
            Assert.IsNull(_face.Sheet);
            Assert.Throws<ArgumentNullException>(() => new TalkingFace(null));
        }
    }
}
