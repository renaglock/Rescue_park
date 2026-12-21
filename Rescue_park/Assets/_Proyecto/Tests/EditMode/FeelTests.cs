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
        public void Facing_StraightMoves_LookWhereTheyGo()
        {
            Assert.AreEqual((1, false), Feel.Facing(new Vector2(1f, 0f), 0, false));
            Assert.AreEqual((1, true), Feel.Facing(new Vector2(-1f, 0.1f), 0, false));
            Assert.AreEqual((2, false), Feel.Facing(new Vector2(0.1f, 1f), 1, true));
            Assert.AreEqual((0, false), Feel.Facing(new Vector2(0f, -1f), 2, false));
        }

        [Test]
        public void Facing_DiagonalWithRounding_DoesNotFlicker()
        {
            // Arriba + derecha con teclado: dx y dy son casi iguales y el redondeo cambia cuál gana en cada cuadro.
            var facing = Feel.Facing(new Vector2(0.70711f, 0.70710f), 0, false);
            for (var i = 0; i < 20; i++)
            {
                var jitter = i % 2 == 0 ? 1e-5f : -1e-5f;
                facing = Feel.Facing(new Vector2(0.70710f + jitter, 0.70710f - jitter), facing.direction, facing.flip);
                Assert.AreEqual((1, false), facing);
            }
        }

        [Test]
        public void Facing_DiagonalWhileLookingUp_KeepsLookingUp()
        {
            Assert.AreEqual((2, false), Feel.Facing(new Vector2(0.7f, 0.7f), 2, false));
        }

        [Test]
        public void Facing_DiagonalDownWhileLookingDown_KeepsLookingDown()
        {
            Assert.AreEqual((0, false), Feel.Facing(new Vector2(0.7f, -0.7f), 0, false));
        }

        [Test]
        public void Facing_DiagonalAgainstTheSideItLooks_TurnsAround()
        {
            Assert.AreEqual((1, false), Feel.Facing(new Vector2(0.7f, 0.7f), 1, true));
        }

        [Test]
        public void Facing_EnteringTheDiagonalFromAnotherDirection_LooksWhereItMovesMost()
        {
            // Mirando abajo y yendo arriba a la derecha, casi hacia arriba: mira arriba, no de lado.
            Assert.AreEqual((2, false), Feel.Facing(new Vector2(0.6f, 0.8f), 0, false));
        }

        [Test]
        public void Facing_EdgeOfTheDiagonal_ChangesOnlyPastTheBand()
        {
            Assert.AreEqual((2, false), Feel.Facing(new Vector2(1.5f, 1f), 2, false), "En el borde sigue mirando arriba");
            Assert.AreEqual((1, false), Feel.Facing(new Vector2(1.51f, 1f), 2, false), "Pasado el borde, de lado");
        }

        [Test]
        public void Facing_UnknownDirection_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Feel.Facing(Vector2.right, 3, false));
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
