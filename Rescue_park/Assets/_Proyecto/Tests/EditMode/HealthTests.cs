using NUnit.Framework;
using RescueRanch.Animals;

namespace RescueRanch.Tests
{
    public class HealthTests
    {
        private static readonly NeedRates Rates = new NeedRates(50f, 60f, 40f);
        private AnimalSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = new AnimalSettings();
        }

        private HealthChange Advance(AnimalState a, float days)
        {
            return AnimalSimulation.Advance(a, Rates, days, default, _settings);
        }

        private static AnimalState Animal(float food = 100, float water = 100)
        {
            return new AnimalState { personality = Personality.Tidy, food = food, water = water, enclosureId = 1 };
        }

        private AnimalState SickAnimal()
        {
            var a = Animal(0, 0);
            Assert.AreEqual(HealthChange.GotSick, Advance(a, 0.5f));
            return a;
        }

        [Test]
        public void GetsSickAfterHalfADayWithoutFood()
        {
            var a = Animal(food: 0);
            Assert.AreEqual(HealthChange.None, Advance(a, 0.49f));
            Assert.IsFalse(a.isSick);
            Assert.AreEqual(HealthChange.GotSick, Advance(a, 0.02f));
            Assert.IsTrue(a.isSick);
        }

        [Test]
        public void WaterAtZeroAlsoCounts()
        {
            var a = Animal(water: 0);
            Assert.AreEqual(HealthChange.GotSick, Advance(a, 0.5f));
        }

        [Test]
        public void TheTimeAtZeroStartsWhenTheBarEmptiesMidStep()
        {
            // Con 25 de comida y 50 por día, se vacía a la mitad del paso.
            var a = Animal(food: 25);
            Assert.AreEqual(HealthChange.None, Advance(a, 0.99f));
            var b = Animal(food: 25);
            Assert.AreEqual(HealthChange.GotSick, Advance(b, 1.01f));
        }

        [Test]
        public void FeedingResetsTheCount()
        {
            var a = Animal(food: 0);
            Advance(a, 0.4f);
            NeedsRules.Feed(a, 10f);
            Advance(a, 0.2f);
            Assert.IsFalse(a.isSick);
            Assert.AreEqual(0f, a.daysAtZero, 0.001f);
            Assert.AreEqual(HealthChange.None, Advance(a, 0.49f));
            Assert.AreEqual(HealthChange.GotSick, Advance(a, 0.02f));
        }

        [Test]
        public void ItNeverGetsWorseNorDies()
        {
            var a = SickAnimal();
            for (var i = 0; i < 100; i++) Assert.AreEqual(HealthChange.None, Advance(a, 1f));
            Assert.IsTrue(a.isSick);
        }

        [Test]
        public void TheClinicCuresInOneDay()
        {
            var a = SickAnimal();
            Assert.IsTrue(HealthRules.SendToClinic(a, _settings));
            Assert.AreEqual(HealthChange.None, Advance(a, 0.99f));
            Assert.IsTrue(a.isSick);
            Assert.AreEqual(HealthChange.Cured, Advance(a, 0.02f));
            Assert.IsFalse(a.isSick);
            Assert.IsFalse(a.inClinic);
            Assert.AreEqual(_settings.clinicRefill, a.food);
            Assert.AreEqual(_settings.clinicRefill, a.water);
        }

        [Test]
        public void HerbsCureInHalfADay()
        {
            var a = SickAnimal();
            HealthRules.SendToClinic(a, _settings);
            Assert.IsTrue(HealthRules.GiveHerbs(a, _settings));
            Assert.AreEqual(HealthChange.None, Advance(a, 0.49f));
            Assert.AreEqual(HealthChange.Cured, Advance(a, 0.02f));
        }

        [Test]
        public void HerbsGivenLateStillMeanHalfADayInTotal()
        {
            var a = SickAnimal();
            HealthRules.SendToClinic(a, _settings);
            Advance(a, 0.3f);
            HealthRules.GiveHerbs(a, _settings);
            Assert.AreEqual(0.2f, a.recoveryDaysLeft, 0.001f);
            Assert.IsFalse(HealthRules.GiveHerbs(a, _settings), "Las hierbas se dan una vez");
            Assert.AreEqual(HealthChange.Cured, Advance(a, 0.21f));
        }

        [Test]
        public void HerbsAfterHalfADayCureRightAway()
        {
            var a = SickAnimal();
            HealthRules.SendToClinic(a, _settings);
            Advance(a, 0.7f);
            HealthRules.GiveHerbs(a, _settings);
            Assert.AreEqual(HealthChange.Cured, Advance(a, 0.001f));
        }

        [Test]
        public void OnlySickAnimalsGoToTheClinicAndHerbsOnlyWorkThere()
        {
            var healthy = Animal();
            Assert.IsFalse(HealthRules.SendToClinic(healthy, _settings));
            var sick = SickAnimal();
            Assert.IsFalse(HealthRules.GiveHerbs(sick, _settings));
            Assert.IsTrue(HealthRules.SendToClinic(sick, _settings));
            Assert.IsFalse(HealthRules.SendToClinic(sick, _settings));
        }

        [Test]
        public void BarsDoNotDropInTheClinic()
        {
            var a = SickAnimal();
            NeedsRules.Feed(a, 30f);
            HealthRules.SendToClinic(a, _settings);
            Advance(a, 0.5f);
            Assert.AreEqual(30f, a.food);
        }

        [Test]
        public void SickAnimalsAreSadAndAddNoAttractiveness()
        {
            var a = SickAnimal();
            NeedsRules.Feed(a, 100f);
            NeedsRules.GiveWater(a, 100f);
            a.fun = 100f;
            var mood = NeedsRules.MoodFor(NeedsRules.Happiness(a, false, false, _settings), a.isSick, _settings);
            Assert.AreEqual(Mood.Sick, mood);
            Assert.AreEqual(0f, NeedsRules.Attractiveness(mood, 8f, _settings));
        }

        [Test]
        public void AttractivenessByMood()
        {
            Assert.AreEqual(8f, NeedsRules.Attractiveness(Mood.Happy, 8f, _settings));
            Assert.AreEqual(8f * _settings.normalAttractivenessFactor, NeedsRules.Attractiveness(Mood.Normal, 8f, _settings));
            Assert.AreEqual(0f, NeedsRules.Attractiveness(Mood.Sad, 8f, _settings));
        }

        [Test]
        public void AnimalsInTheClinicDoNotPoop()
        {
            var a = SickAnimal();
            HealthRules.SendToClinic(a, _settings);
            var cleaning = new CleaningSystem(_settings);
            cleaning.Advance(new[] { a }, 0.5f);
            Assert.AreEqual(0, cleaning.PoopsIn(a.enclosureId));
        }
    }
}
