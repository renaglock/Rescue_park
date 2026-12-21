using NUnit.Framework;
using RescueRanch.Core;
using UnityEngine;

namespace RescueRanch.Tests
{
    public class DayLightTests
    {
        private static readonly Color Night = new Color(0.3f, 0.35f, 0.6f);
        private static readonly Color Morning = new Color(1f, 0.85f, 0.6f);
        private static readonly Color Day = Color.white;

        private static readonly DayLightKey[] Keys = { new DayLightKey(6f, Morning), new DayLightKey(12f, Day), new DayLightKey(20f, Night) };

        private static void AreClose(Color expected, Color actual) =>
            Assert.That(Vector4.Distance(expected, actual), Is.LessThan(0.001f), $"{expected} vs {actual}");

        [Test]
        public void Evaluate_AtAKey_ItsColor()
        {
            AreClose(Morning, DayLight.Evaluate(Keys, 6f));
            AreClose(Day, DayLight.Evaluate(Keys, 12f));
            AreClose(Night, DayLight.Evaluate(Keys, 20f));
        }

        [Test]
        public void Evaluate_BetweenKeys_Mixes()
        {
            AreClose(Color.Lerp(Morning, Day, 0.5f), DayLight.Evaluate(Keys, 9f));
            AreClose(Color.Lerp(Day, Night, 0.25f), DayLight.Evaluate(Keys, 14f));
        }

        [Test]
        public void Evaluate_AcrossMidnight_GoesFromNightToMorning()
        {
            // De las 20 a las 6 (del día siguiente) hay 10 horas: la medianoche queda a 4/10 del camino.
            AreClose(Color.Lerp(Night, Morning, 0.4f), DayLight.Evaluate(Keys, 0f));
            AreClose(Color.Lerp(Night, Morning, 0.2f), DayLight.Evaluate(Keys, 22f));
            AreClose(Color.Lerp(Night, Morning, 0.8f), DayLight.Evaluate(Keys, 4f));
            AreClose(DayLight.Evaluate(Keys, 0f), DayLight.Evaluate(Keys, 24f));
        }

        [Test]
        public void Evaluate_OneKey_AlwaysThatColor()
        {
            AreClose(Day, DayLight.Evaluate(new[] { new DayLightKey(12f, Day) }, 3f));
        }

        [Test]
        public void Evaluate_KeysAtMidnight_Work()
        {
            var keys = new[] { new DayLightKey(0f, Night), new DayLightKey(12f, Day), new DayLightKey(24f, Night) };
            AreClose(Night, DayLight.Evaluate(keys, 0f));
            AreClose(Color.Lerp(Night, Day, 0.5f), DayLight.Evaluate(keys, 6f));
            AreClose(Color.Lerp(Day, Night, 0.5f), DayLight.Evaluate(keys, 18f));
        }

        [Test]
        public void Evaluate_UnsortedKeys_Throws()
        {
            var keys = new[] { new DayLightKey(12f, Day), new DayLightKey(6f, Morning) };
            Assert.Throws<System.ArgumentException>(() => DayLight.Evaluate(keys, 8f));
        }

        [Test]
        public void Evaluate_NoKeys_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(() => DayLight.Evaluate(null, 1f));
            Assert.Throws<System.ArgumentException>(() => DayLight.Evaluate(System.Array.Empty<DayLightKey>(), 1f));
        }
    }
}
