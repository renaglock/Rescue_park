using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Missions;
using RescueRanch.Sanctuary;

namespace RescueRanch.Tests
{
    /// Rescates diarios: cuántos, qué especie, bosque o selva y la caja de transporte.
    public class RescueTests
    {
        private static readonly ItemDefinition SmallEnclosure = new ItemDefinition("RecintoPequeno", 150, 0f, 3, 3, ItemKind.Enclosure, capacity: 3);
        private static readonly ItemDefinition MediumEnclosure = new ItemDefinition("RecintoMediano", 300, 0f, 6, 4, ItemKind.Enclosure,
            enclosureSize: EnclosureSize.Medium, capacity: 4);

        private EconomySettings _s;
        private Dictionary<string, SpeciesData> _species;

        [SetUp]
        public void SetUp()
        {
            _s = new EconomySettings();
            _species = TestData.AllSpecies();
        }

        [TearDown]
        public void TearDown() => TestData.DestroySpecies(_species);

        private List<SpeciesData> Species(params string[] ids) => ids.Select(id => _species[id]).ToList();

        private List<string> Picks(List<SpeciesData> unlocked, ICollection<string> inPark, int jungleAnimals = 0, int count = 2000,
            Season season = Season.Spring)
        {
            var random = new Random(3);
            return Enumerable.Range(0, count).Select(_ => RescueRules.PickSpecies(unlocked, inPark, jungleAnimals, 12, season, random, _s).Id).ToList();
        }

        private static string Csv(string rule, string column = "valor") =>
            Core.CsvParser.ParseWithHeader(TestData.Read("economia.csv")).Single(r => r["sistema"] == "Rescates" && r["regla"] == rule)[column];

        [Test]
        public void Defaults_MatchEconomiaCsv()
        {
            Assert.AreEqual("1 rescate seguro cada día", Csv($"Días {_s.firstRescueDay} y {_s.guaranteedRescueUntilDay}"));
            StringAssert.Contains($"{_s.secondRescueChance * 100:0} %", Csv("Desde el día 4"));
            StringAssert.Contains($"1 de cada {1 / _s.rareRescueChance:0}", Csv("Qué especie aparece", "nota"));
            Assert.AreEqual(2f / 3f, _s.jungleRescueShareWhileMissing, 1e-5f);
            StringAssert.StartsWith("2 de cada 3 en la selva", Csv("Bosque o selva"));
            Assert.AreEqual(0.5f, _s.jungleRescueShareAfter);
            StringAssert.Contains("mitad y mitad", Csv("Bosque o selva", "nota"));
        }

        [TestCase(1, 0)]
        [TestCase(2, 1)]
        [TestCase(3, 1)]
        public void RescuesToday_FirstDays_FixedCount(int day, int expected) => Assert.AreEqual(expected, RescueRules.RescuesToday(day, new Random(1), _s));

        [Test]
        public void RescuesToday_FromDay4_OneAndA25PercentSecond()
        {
            var random = new Random(7);
            var counts = Enumerable.Range(0, 4000).Select(_ => RescueRules.RescuesToday(4, random, _s)).ToList();
            Assert.That(counts, Is.All.InRange(1, 2));
            Assert.AreEqual(0.25, counts.Count(c => c == 2) / 4000.0, 0.03);
        }

        [Test]
        public void PickSpecies_MissingSpecies_ComeFirst()
        {
            var picks = Picks(Species("Conejo", "Erizo", "Ardilla"), new HashSet<string> { "Conejo", "Erizo" }, count: 50);
            Assert.That(picks, Is.All.EqualTo("Ardilla"));
        }

        [Test]
        public void PickSpecies_AllPresent_AnyUnlocked()
        {
            var picks = Picks(Species("Conejo", "Erizo"), new HashSet<string> { "Conejo", "Erizo" }, count: 200);
            CollectionAssert.AreEquivalent(new[] { "Conejo", "Erizo" }, picks.Distinct());
        }

        [Test]
        public void PickSpecies_RareUnlocked_OneInTen()
        {
            var picks = Picks(Species("Conejo", "PandaRojo"), new HashSet<string> { "Conejo", "PandaRojo" });
            Assert.AreEqual(0.1, picks.Count(p => p == "PandaRojo") / 2000.0, 0.02);
        }

        [Test]
        public void PickSpecies_JungleMissingAnimals_TwoInThree()
        {
            var picks = Picks(Species("Conejo", "Coati"), new HashSet<string> { "Conejo", "Coati" }, jungleAnimals: 5);
            Assert.AreEqual(2 / 3.0, picks.Count(p => p == "Coati") / 2000.0, 0.03);
        }

        [Test]
        public void PickSpecies_JungleComplete_Half()
        {
            var picks = Picks(Species("Conejo", "Coati"), new HashSet<string> { "Conejo", "Coati" }, jungleAnimals: 12);
            Assert.AreEqual(0.5, picks.Count(p => p == "Coati") / 2000.0, 0.03);
        }

        [Test]
        public void PickSpecies_RareMissing_StillOneInTen()
        {
            // Decisión: la rara llega con su misión, así que la prioridad de "las que faltan" no la incluye.
            var picks = Picks(Species("Conejo", "PandaRojo"), new HashSet<string> { "Conejo" });
            Assert.AreEqual(0.1, picks.Count(p => p == "PandaRojo") / 2000.0, 0.02);
        }

        [Test]
        public void Arrive_AnimalOfAnotherSpecies_Throws()
        {
            var grid = new ParkGrid(20, 20);
            Assert.Throws<ArgumentException>(() => RescueRules.Arrive(Animal(1, "Conejo"), _species["Erizo"], grid, new List<AnimalState>()));
        }

        [Test]
        public void PickSpecies_NothingUnlocked_Null()
        {
            Assert.IsNull(RescueRules.PickSpecies(new List<SpeciesData>(), new HashSet<string>(), 0, 12, Season.Spring, new Random(1), _s));
        }

        [Test]
        public void PickSpecies_InWinter_HibernatingSpeciesDoNotAppear()
        {
            // decisiones.md, 14: el erizo y la tortuga están hibernando; las demás especies siguen igual.
            var unlocked = Species("Conejo", "Erizo", "Tortuga");
            CollectionAssert.AreEquivalent(new[] { "Conejo" }, Picks(unlocked, new HashSet<string>(), season: Season.Winter).Distinct());
            CollectionAssert.IsSubsetOf(new[] { "Erizo", "Tortuga" }, Picks(unlocked, new HashSet<string>(), season: Season.Autumn).Distinct().ToList());
        }

        [Test]
        public void PickSpecies_WinterWithOnlyHibernators_Null()
        {
            Assert.IsNull(RescueRules.PickSpecies(Species("Erizo"), new HashSet<string>(), 0, 12, Season.Winter, new Random(1), _s));
        }

        [Test]
        public void NewAnimal_AdultWithWeightInRange()
        {
            var erizo = _species["Erizo"];
            var random = new Random(2);
            for (var i = 1; i <= 50; i++)
            {
                var animal = RescueRules.NewAnimal(i, erizo, random);
                Assert.AreEqual("Erizo", animal.speciesId);
                Assert.IsTrue(BreedingRules.IsAdult(animal, erizo));
                Assert.That(animal.weightKg, Is.InRange(erizo.AdultWeightMinKg, erizo.AdultWeightMaxKg));
            }
        }

        private static AnimalState Animal(int id, string species, int enclosureId = 0) => new AnimalState { id = id, speciesId = species, enclosureId = enclosureId };

        [Test]
        public void Arrive_CompatibleEnclosureWithSpace_Housed()
        {
            var grid = new ParkGrid(20, 20);
            var enclosure = grid.Place(SmallEnclosure, 0, 0, 0);
            var animal = Animal(1, "Conejo");
            Assert.AreEqual(RescueOutcome.Housed, RescueRules.Arrive(animal, _species["Conejo"], grid, new List<AnimalState>()));
            Assert.AreEqual(enclosure.Id, animal.enclosureId);
        }

        [Test]
        public void Arrive_EnclosureWithItsSpecies_PreferredForPairs()
        {
            var grid = new ParkGrid(20, 20);
            grid.Place(SmallEnclosure, 0, 0, 0);
            var withRabbit = grid.Place(SmallEnclosure, 5, 0, 0);
            var others = new List<AnimalState> { Animal(1, "Conejo", withRabbit.Id) };
            var animal = Animal(2, "Conejo");
            Assert.AreEqual(RescueOutcome.Housed, RescueRules.Arrive(animal, _species["Conejo"], grid, others));
            Assert.AreEqual(withRabbit.Id, animal.enclosureId);
        }

        [Test]
        public void Arrive_NoCompatibleEnclosure_WaitsInTheBox()
        {
            var grid = new ParkGrid(20, 20);
            var small = grid.Place(SmallEnclosure, 0, 0, 0);
            var others = new List<AnimalState> { Animal(1, "Conejo", small.Id) };
            var fox = Animal(2, "ZorroRojo");
            Assert.AreEqual(RescueOutcome.InBox, RescueRules.Arrive(fox, _species["ZorroRojo"], grid, others));
            Assert.AreEqual(0, fox.enclosureId);
        }

        [Test]
        public void Arrive_BoxOccupied_Skipped()
        {
            var grid = new ParkGrid(20, 20);
            grid.Place(MediumEnclosure, 0, 0, 0);
            var others = new List<AnimalState> { Animal(1, "Conejo", 0) }; // un conejo ya espera en la caja
            var bigOne = Animal(2, "Ciervo");
            Assert.AreEqual(RescueOutcome.Skipped, RescueRules.Arrive(bigOne, _species["Ciervo"], grid, others));
            Assert.AreEqual(0, bigOne.enclosureId);
        }
    }
}
