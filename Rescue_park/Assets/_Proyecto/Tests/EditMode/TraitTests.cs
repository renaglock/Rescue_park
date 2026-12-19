using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Core;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Rasgos de especie que no dependen de los visitantes.
    public class TraitTests
    {
        private AnimalSettings _settings;
        private SpeciesData _species;

        [SetUp]
        public void SetUp() => _settings = new AnimalSettings();

        [TearDown]
        public void TearDown()
        {
            if (_species != null) Object.DestroyImmediate(_species);
        }

        private SpeciesData Species(string id)
        {
            var row = CsvParser.ParseWithHeader(TestData.Read("especies.csv")).Single(r => IdUtil.ToId(r["especie"]) == id);
            if (_species != null) Object.DestroyImmediate(_species);
            _species = ScriptableObject.CreateInstance<SpeciesData>();
            _species.ApplyCsvRow(row);
            return _species;
        }

        [Test]
        public void Rates_HibernatingSpeciesInWinter_EatAQuarter()
        {
            var erizo = Species("Erizo");
            Assert.AreEqual(erizo.FoodPerDay * 0.25f, TraitRules.Rates(erizo, Season.Winter, true, _settings).Food, 1e-4f);
            Assert.AreEqual(erizo.FoodPerDay, TraitRules.Rates(erizo, Season.Autumn, true, _settings).Food, 1e-4f);
            Assert.AreEqual(erizo.WaterPerDay, TraitRules.Rates(erizo, Season.Winter, true, _settings).Water, 1e-4f);
        }

        // Pasa el invierno entero (días 22 a 28) con el reloj, rellenando el agua cada mañana pero nunca la comida.
        private AnimalState SpendWinterWithoutFood(SpeciesData species)
        {
            var animal = new AnimalState { speciesId = species.Id, personality = Personality.Tidy, enclosureId = 1 };
            var clock = new GameClock(22);
            Assert.AreEqual(Season.Winter, clock.Season);
            clock.Advanced += days => AnimalSimulation.Advance(animal, species, clock.Season, true, days, default, _settings);
            clock.DayChanged += _ => NeedsRules.GiveWater(animal, NeedsRules.Max);
            for (var day = 0; day < GameClock.DaysPerSeason; day++)
            {
                Assert.AreEqual(Season.Winter, clock.Season);
                clock.Tick(GameClock.SecondsPerDay);
            }

            Assert.AreEqual(Season.Spring, clock.Season);
            return animal;
        }

        [Test]
        public void Advance_FullWinter_HedgehogHibernatesOnAQuarterOfFood()
        {
            var erizo = Species("Erizo");
            var animal = SpendWinterWithoutFood(erizo);
            var eaten = GameClock.DaysPerSeason * erizo.FoodPerDay * _settings.hibernationFoodMultiplier;
            Assert.Less(eaten, NeedsRules.Max, "Con estos ritmos el erizo no alcanza a vaciar la barra en un invierno");
            Assert.AreEqual(NeedsRules.Max - eaten, animal.food, 0.01f);
            Assert.IsFalse(animal.isSick);
        }

        [Test]
        public void Advance_FullWinter_RabbitWithoutFoodGetsSick()
        {
            var animal = SpendWinterWithoutFood(Species("Conejo"));
            Assert.AreEqual(0f, animal.food);
            Assert.IsTrue(animal.isSick);
        }

        [Test]
        public void Rates_NonHibernatingSpeciesInWinter_Unchanged()
        {
            var conejo = Species("Conejo");
            Assert.AreEqual(conejo.FoodPerDay, TraitRules.Rates(conejo, Season.Winter, true, _settings).Food, 1e-4f);
        }

        [Test]
        public void Rates_MissingRequiredItem_FunDropsFaster()
        {
            var conejo = Species("Conejo");
            Assert.AreEqual(conejo.FunPerDay * _settings.missingRequirementFunMultiplier, TraitRules.Rates(conejo, Season.Spring, false, _settings).Fun, 1e-4f);
            Assert.Greater(_settings.missingRequirementFunMultiplier, 1f);
        }

        [Test]
        public void Happiness_CapybaraAlone_IsSad()
        {
            var capibara = Species("Capibara");
            var alone = TraitRules.Happiness(capibara, 95f, false, _settings);
            Assert.AreEqual(Mood.Sad, NeedsRules.MoodFor(alone, false, _settings));
            Assert.AreEqual(95f, TraitRules.Happiness(capibara, 95f, true, _settings));
        }

        [Test]
        public void Happiness_OtherSpeciesAlone_Unchanged()
        {
            Assert.AreEqual(95f, TraitRules.Happiness(Species("Conejo"), 95f, false, _settings));
        }

        [TestCase(12, false)]
        [TestCase(19, false)]
        [TestCase(20, true)]
        [TestCase(23, true)]
        [TestCase(0, true)]
        [TestCase(5, true)]
        [TestCase(6, false)]
        public void CanCareNow_Hedgehog_OnlyAtNight(int hour, bool canCare)
        {
            Assert.AreEqual(canCare, TraitRules.CanCareNow(Species("Erizo"), hour, _settings));
        }

        [Test]
        public void Sanitize_SameNightHours_LeavesANightOfOneHour()
        {
            _settings.nightStartHour = 20;
            _settings.nightEndHour = 20;
            _settings.Sanitize();
            Assert.IsTrue(TraitRules.CanCareNow(Species("Erizo"), 20, _settings));
        }

        [Test]
        public void CanCareNow_DaySpecies_AnyHour()
        {
            var conejo = Species("Conejo");
            Assert.IsTrue(Enumerable.Range(0, 24).All(h => TraitRules.CanCareNow(conejo, h, _settings)));
        }
    }
}
