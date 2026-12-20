using NUnit.Framework;
using RescueRanch.View;
using UnityEngine;

namespace RescueRanch.Tests
{
    public class FeelTests
    {
        [Test]
        public void Squash_StretchesThenSquashesAndEndsAtOne()
        {
            Assert.Greater(Feel.Squash(0.03f, 0.15f, 0.2f).y, 1f, "Primero se estira");
            Assert.Less(Feel.Squash(0.11f, 0.15f, 0.2f).y, 1f, "Después se aplasta");
            Assert.AreEqual(Vector2.one, Feel.Squash(0.15f, 0.15f, 0.2f));
            Assert.AreEqual(Vector2.one, Feel.Squash(0f, 0f, 0.2f), "Sin duración no se anima");
            var scale = Feel.Squash(0.05f, 0.15f, 0.2f);
            Assert.AreEqual(1f, scale.x * scale.y, 1e-4f, "Mantiene el área");
        }

        [Test]
        public void Bob_StaysOnWholePixelsAndNeverGoesBelowTheGround()
        {
            for (var t = 0f; t < 2f; t += 0.013f)
            {
                var y = Feel.Bob(t, 5f, 1f / 16f);
                Assert.That(y, Is.InRange(0f, 1f / 16f));
                Assert.AreEqual(0f, y * 16f - Mathf.Round(y * 16f), 1e-4f);
            }
        }

        [Test]
        public void Hop_StartsAndEndsOnTheGround()
        {
            Assert.AreEqual(0f, Feel.Hop(0f, 0.125f));
            Assert.AreEqual(0f, Feel.Hop(1f, 0.125f));
            Assert.AreEqual(0.125f, Feel.Hop(0.5f, 0.125f));
        }

        [Test]
        public void Reaction_RisesAndFadesOut()
        {
            Assert.AreEqual((0f, 1f), Feel.Reaction(0f, 1f, 0.75f));
            var (rise, alpha) = Feel.Reaction(1f, 1f, 0.75f);
            Assert.AreEqual(0.75f, rise, 1e-5f);
            Assert.AreEqual(0f, alpha, 1e-5f);
        }

        [Test]
        public void WanderTarget_StaysInsideTheFence()
        {
            var area = new Rect(2f, 4f, 3f, 3f);
            Assert.AreEqual(new Vector2(2.5f, 4.5f), Feel.WanderTarget(area, 0f, 0f));
            Assert.AreEqual(new Vector2(4.5f, 6.5f), Feel.WanderTarget(area, 1f, 1f));
            Assert.AreEqual(new Vector2(4.5f, 6.5f), Feel.WanderTarget(area, 2f, 3f), "Se recorta");
        }
    }
}
