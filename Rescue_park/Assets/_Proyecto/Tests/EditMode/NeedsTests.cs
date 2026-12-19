using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.EditorTools;
using UnityEditor;

namespace RescueRanch.Tests
{
    public class NeedsTests
    {
        private static readonly NeedRates Rates = new NeedRates(50f, 60f, 40f);
        private AnimalSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = new AnimalSettings();
        }

        private static AnimalState Animal(Personality personality, float food = 100, float water = 100, float fun = 100)
        {
            return new AnimalState { personality = personality, food = food, water = water, fun = fun };
        }

        private void Decay(AnimalState a, float days, NeedsContext context = default)
        {
            NeedsRules.Decay(a, Rates, days, context, _settings);
        }

        // Contexto neutro: con compañía, para que el sociable no cambie de ritmo.
        private static readonly NeedsContext Calm = new NeedsContext { HasSameSpeciesCompanion = true };

        [Test]
        public void Happiness_AteBasicFood_AtMostNormal()
        {
            // decisiones.md, 8: el día después de una noche con comida básica.
            var a = Animal(Personality.Tidy);
            Assert.AreEqual(Mood.Happy, NeedsRules.MoodFor(NeedsRules.Happiness(a, false, false, _settings), false, _settings));
            a.ateBasicFood = true;
            Assert.AreEqual(Mood.Normal, NeedsRules.MoodFor(NeedsRules.Happiness(a, false, false, _settings), false, _settings));
        }

        [Test]
        public void BarsDropAtTheSpeciesRate()
        {
            var a = Animal(Personality.Tidy);
            Decay(a, 0.5f);
            Assert.AreEqual(75f, a.food, 0.001f);
            Assert.AreEqual(70f, a.water, 0.001f);
            Assert.AreEqual(80f, a.fun, 0.001f);
        }

        [Test]
        public void BarsNeverGoBelowZero()
        {
            var a = Animal(Personality.Tidy, 10, 10, 10);
            Decay(a, 3f);
            Assert.AreEqual(0f, a.food);
            Assert.AreEqual(0f, a.water);
            Assert.AreEqual(0f, a.fun);
        }

        [Test]
        public void GluttonFoodDrops25PercentFaster()
        {
            var a = Animal(Personality.Glutton);
            Decay(a, 1f);
            Assert.AreEqual(100f - 62.5f, a.food, 0.001f);
            Assert.AreEqual(40f, a.water, 0.001f);
        }

        [Test]
        public void PlayfulFunDropsFasterButPlayingFillsDouble()
        {
            var a = Animal(Personality.Playful);
            Decay(a, 1f);
            Assert.AreEqual(100f - 50f, a.fun, 0.001f);
            NeedsRules.Play(a, 20f, _settings);
            Assert.AreEqual(90f, a.fun, 0.001f);

            var b = Animal(Personality.Tidy, fun: 50);
            NeedsRules.Play(b, 20f, _settings);
            Assert.AreEqual(70f, b.fun, 0.001f);
        }

        [Test]
        public void SleepyBarsDrop15PercentSlower()
        {
            var a = Animal(Personality.Sleepy);
            Decay(a, 1f);
            Assert.AreEqual(100f - 42.5f, a.food, 0.001f);
            Assert.AreEqual(100f - 51f, a.water, 0.001f);
            Assert.AreEqual(100f - 34f, a.fun, 0.001f);
        }

        [Test]
        public void ShyGetsBoredFasterWithVisitorsUnlessABushOrRockCalmsIt()
        {
            var stressed = Animal(Personality.Shy);
            Decay(stressed, 1f, new NeedsContext { VisitorsAtFence = true });
            Assert.AreEqual(100f - 40f * _settings.shyStressedFunMultiplier, stressed.fun, 0.001f);

            var calmed = Animal(Personality.Shy);
            Decay(calmed, 1f, new NeedsContext { VisitorsAtFence = true, HasCalmingDecoration = true });
            Assert.AreEqual(60f, calmed.fun, 0.001f);
        }

        [Test]
        public void SociableDependsOnCompany()
        {
            var together = Animal(Personality.Sociable);
            Decay(together, 1f, Calm);
            Assert.AreEqual(100f - 40f * _settings.sociableTogetherFunMultiplier, together.fun, 0.001f);

            var alone = Animal(Personality.Sociable);
            Decay(alone, 1f);
            Assert.AreEqual(100f - 40f * _settings.sociableAloneFunMultiplier, alone.fun, 0.001f);
        }

        [Test]
        public void FeedingAndWaterFillUpTo100()
        {
            var a = Animal(Personality.Tidy, 90, 10);
            NeedsRules.Feed(a, 30f);
            NeedsRules.GiveWater(a, 30f);
            Assert.AreEqual(100f, a.food);
            Assert.AreEqual(40f, a.water);
        }

        [Test]
        public void HappinessIsTheAverageWithDirtAndFavoriteDecoration()
        {
            var a = Animal(Personality.Tidy, 90, 60, 30);
            Assert.AreEqual(60f, NeedsRules.Happiness(a, false, false, _settings), 0.001f);
            Assert.AreEqual(40f, NeedsRules.Happiness(a, true, false, _settings), 0.001f);
            Assert.AreEqual(70f, NeedsRules.Happiness(a, false, true, _settings), 0.001f);
            Assert.AreEqual(50f, NeedsRules.Happiness(a, true, true, _settings), 0.001f);
        }

        [Test]
        public void HappinessStaysBetween0And100()
        {
            Assert.AreEqual(100f, NeedsRules.Happiness(Animal(Personality.Tidy), false, true, _settings));
            Assert.AreEqual(0f, NeedsRules.Happiness(Animal(Personality.Tidy, 5, 5, 5), true, false, _settings));
        }

        [TestCase(100f, Mood.Happy)]
        [TestCase(70f, Mood.Happy)]
        [TestCase(69.9f, Mood.Normal)]
        [TestCase(40f, Mood.Normal)]
        [TestCase(39.9f, Mood.Sad)]
        [TestCase(0f, Mood.Sad)]
        public void MoodThresholds(float happiness, Mood expected)
        {
            Assert.AreEqual(expected, NeedsRules.MoodFor(happiness, false, _settings));
        }

        [Test]
        public void FavoriteDecorationsMatchCatalogItems()
        {
            Assert.AreEqual("RocaDecorativa", NeedsRules.ItemIdOf(FavoriteDecoration.Rock));
            Assert.AreEqual("TroncoCaido", NeedsRules.ItemIdOf(FavoriteDecoration.FallenLog));
            var a = Animal(Personality.Tidy);
            a.favoriteDecoration = FavoriteDecoration.Mushrooms;
            Assert.IsTrue(NeedsRules.HasFavoriteDecoration(a, new[] { "Comedero", "Hongos" }));
            Assert.IsFalse(NeedsRules.HasFavoriteDecoration(a, new[] { "Flores" }));
        }

        [Test]
        public void SettingsAssetExists()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<AnimalSettingsAsset>(AnimalSettingsAssetCreator.AssetPath));
        }
    }
}
