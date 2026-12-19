using System.Collections.Generic;
using NUnit.Framework;
using RescueRanch.Animals;

namespace RescueRanch.Tests
{
    public class CleaningTests
    {
        private AnimalSettings _settings;
        private CleaningSystem _cleaning;

        [SetUp]
        public void SetUp()
        {
            _settings = new AnimalSettings();
            _cleaning = new CleaningSystem(_settings);
        }

        private static AnimalState Animal(Personality personality, int enclosureId)
        {
            return new AnimalState { personality = personality, enclosureId = enclosureId };
        }

        [Test]
        public void AnimalsPoopInTheirEnclosureEveryInterval()
        {
            var animals = new List<AnimalState> { Animal(Personality.Glutton, 7) };
            _cleaning.Advance(animals, _settings.poopIntervalDays * 0.9f);
            Assert.AreEqual(0, _cleaning.PoopsIn(7));
            _cleaning.Advance(animals, _settings.poopIntervalDays * 0.2f);
            Assert.AreEqual(1, _cleaning.PoopsIn(7));
        }

        [Test]
        public void ABigStepCountsEveryPoop()
        {
            var animals = new List<AnimalState> { Animal(Personality.Glutton, 7), Animal(Personality.Shy, 7) };
            _cleaning.Advance(animals, _settings.poopIntervalDays * 3f);
            Assert.AreEqual(6, _cleaning.PoopsIn(7));
        }

        [Test]
        public void TidyAnimalsPoopHalfAsOften()
        {
            var tidy = new List<AnimalState> { Animal(Personality.Tidy, 1) };
            var messy = new List<AnimalState> { Animal(Personality.Playful, 2) };
            _cleaning.Advance(tidy, _settings.poopIntervalDays * 4f);
            _cleaning.Advance(messy, _settings.poopIntervalDays * 4f);
            Assert.AreEqual(2, _cleaning.PoopsIn(1));
            Assert.AreEqual(4, _cleaning.PoopsIn(2));
        }

        [Test]
        public void AnimalsWithoutEnclosureDoNotPoop()
        {
            var animal = Animal(Personality.Glutton, 0);
            _cleaning.Advance(new[] { animal }, 5f);
            Assert.AreEqual(0, _cleaning.PoopsIn(0));
        }

        [Test]
        public void EnclosureIsDirtyFromTheThreshold()
        {
            _cleaning.SetPoops(3, _settings.dirtyFromPoops - 1);
            Assert.IsFalse(_cleaning.IsDirty(3));
            _cleaning.SetPoops(3, _settings.dirtyFromPoops);
            Assert.IsTrue(_cleaning.IsDirty(3));
        }

        [Test]
        public void TheShovelPicksUpOneAtATime()
        {
            _cleaning.SetPoops(3, 2);
            Assert.IsTrue(_cleaning.Shovel(3));
            Assert.AreEqual(1, _cleaning.PoopsIn(3));
            Assert.IsTrue(_cleaning.Shovel(3));
            Assert.IsFalse(_cleaning.Shovel(3));
            Assert.AreEqual(0, _cleaning.PoopsIn(3));
        }

        [Test]
        public void PoopsStopAtTheCap()
        {
            _cleaning.Advance(new[] { Animal(Personality.Glutton, 4) }, 100f);
            Assert.AreEqual(_settings.maxPoopsPerEnclosure, _cleaning.PoopsIn(4));
        }

        [Test]
        public void PoopsChangedIsPublished()
        {
            var changes = new List<(int, int)>();
            _cleaning.PoopsChanged += (enclosure, count) => changes.Add((enclosure, count));
            _cleaning.Advance(new[] { Animal(Personality.Glutton, 4) }, _settings.poopIntervalDays);
            _cleaning.Shovel(4);
            CollectionAssert.AreEqual(new[] { (4, 1), (4, 0) }, changes);
        }

        [Test]
        public void ADirtyEnclosureLowersHappiness()
        {
            var animal = Animal(Personality.Glutton, 5);
            var clean = NeedsRules.Happiness(animal, _cleaning.IsDirty(5), false, _settings);
            _cleaning.SetPoops(5, _settings.dirtyFromPoops);
            var dirty = NeedsRules.Happiness(animal, _cleaning.IsDirty(5), false, _settings);
            Assert.AreEqual(clean - 20f, dirty, 0.001f);
            Assert.AreEqual(Mood.Happy, NeedsRules.MoodFor(dirty, false, _settings));
            Assert.AreEqual(80f, dirty, 0.001f);
        }
    
        [Test]
        public void AZeroPoopIntervalDoesNotHang()
        {
            _settings.poopIntervalDays = 0f;
            _cleaning.Advance(new List<AnimalState> { Animal(Personality.Glutton, 7) }, 1f);
            Assert.AreEqual(0, _cleaning.PoopsIn(7));
        }

        [Test]
        public void SanitizeFixesSettingsThatWouldBreakTheRules()
        {
            _settings.poopIntervalDays = 0f;
            _settings.sickAfterEmptyDays = -1f;
            _settings.clinicCureDays = 1f;
            _settings.herbsCureDays = 3f;
            _settings.dirtyFromPoops = 0;
            _settings.Sanitize();
            Assert.Greater(_settings.poopIntervalDays, 0f);
            Assert.Greater(_settings.sickAfterEmptyDays, 0f);
            Assert.LessOrEqual(_settings.herbsCureDays, _settings.clinicCureDays);
            Assert.GreaterOrEqual(_settings.dirtyFromPoops, 1);

            var animal = new AnimalState { food = 100f, water = 100f };
            Assert.AreEqual(HealthChange.None, HealthRules.TrackEmptyBars(animal, new NeedRates(1f, 1f, 1f), 0.01f, _settings));
        }
    }
}
