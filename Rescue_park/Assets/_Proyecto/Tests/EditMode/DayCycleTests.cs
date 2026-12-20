using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Inventory;
using RescueRanch.Sanctuary;

namespace RescueRanch.Tests
{
    /// El cierre del día: caja, satisfechos, metas, protecciones del saldo y crías conectadas.
    public class DayCycleTests
    {
        private static readonly ItemDefinition SmallEnclosure = new ItemDefinition("RecintoPequeno", 150, 0f, 3, 3, ItemKind.Enclosure, capacity: 3);

        private Dictionary<string, SpeciesData> _species;
        private AnimalSettings _animalSettings;
        private EconomySettings _economy;
        private ParkGrid _grid;
        private Wallet _wallet;
        private Backpack _backpack;
        private LevelProgress _level;
        private List<AnimalState> _animals;
        private int _enclosureId;

        [SetUp]
        public void SetUp()
        {
            _species = TestData.AllSpecies();
            _animalSettings = new AnimalSettings();
            _economy = new EconomySettings();
            _grid = new ParkGrid(20, 20);
            _enclosureId = _grid.Place(SmallEnclosure, 0, 0, 0).Id;
            _wallet = new Wallet(600);
            _level = new LevelProgress(TestData.Levels);
            _animals = new List<AnimalState>();
            _backpack = new Backpack();
        }

        [TearDown]
        public void TearDown() => TestData.DestroySpecies(_species);

        private DayCycle Cycle(int seed = 1) =>
            new DayCycle(_grid, _wallet, _backpack, TestData.Neighbors, _level, new CleaningSystem(_animalSettings), _animals, id => _species[id], _animalSettings, _economy, seed);

        private AnimalState Add(string species = "Conejo", Sex sex = Sex.Male, bool housed = true, int happyDays = 0)
        {
            var animal = new AnimalState
            {
                id = _animals.Count + 1,
                speciesId = species,
                sex = sex,
                ageDays = 30,
                happyDays = happyDays,
                enclosureId = housed ? _enclosureId : 0,
                personality = Personality.Tidy
            };
            _animals.Add(animal);
            return animal;
        }

        [Test]
        public void CloseDay_Day1_ThreeVisitorsPayTicketsThenRations()
        {
            Add();
            var summary = Cycle().CloseDay(1, Season.Spring, 0);
            Assert.AreEqual(3, summary.Visitors);
            Assert.AreEqual(3 * 8, summary.TicketIncome);
            Assert.AreEqual(3, summary.RationCost);
            Assert.IsTrue(summary.RationsPaid);
            Assert.AreEqual(600 + 24 - 3, _wallet.Coins);
            Assert.AreEqual(summary.CoinsAtEnd, _wallet.Coins);
        }

        [TestCase(28, 4, 80)]
        [TestCase(27, 4, 0)]
        [TestCase(21, 4, 0)]
        [TestCase(56, 5, 80)]
        [TestCase(28, 3, 0)]
        public void CloseDay_LastDayOfWinter_SellsTheAdultMaleDeerAntlers(int day, int level, int expected)
        {
            // CSV: 80 por ciervo adulto al final de cada invierno, desde el nivel 4. Solo el macho (decisiones.md, 13); las crías y
            // los de la caja no cuentan.
            _level = new LevelProgress(TestData.Levels, level);
            _wallet = new Wallet(5000);
            Add("Ciervo");
            Add("Ciervo", Sex.Female);
            Add("Ciervo").ageDays = 3;
            Add("Ciervo", housed: false);
            Add();
            var summary = Cycle().CloseDay(day, GameClock.SeasonOf(day), 0);
            Assert.AreEqual(expected, summary.AntlerIncome);
            Assert.AreEqual(summary.TicketIncome + summary.ShopIncome + summary.SnackIncome + expected, summary.Income);
        }

        [Test]
        public void CloseDay_SeasonThatDoesNotMatchTheDay_PaysNoAntlers()
        {
            _level = new LevelProgress(TestData.Levels, 4);
            Add("Ciervo");
            Assert.AreEqual(0, Cycle().CloseDay(14, Season.Winter, 0).AntlerIncome);
        }

        [Test]
        public void Species_TheJungleBreedsAllYear()
        {
            var jungle = _species.Values.Where(s => s.Zone == Zone.Jungle).ToList();
            Assert.AreEqual(8, jungle.Count);
            Assert.IsTrue(jungle.All(s => s.BreedsIn(Season.Winter) && s.BreedsIn(Season.Summer)));
        }

        [Test]
        public void Species_OnlyTheDeerDropsAntlers()
        {
            CollectionAssert.AreEqual(new[] { "Ciervo" }, _species.Values.Where(s => s.DropsAntlers).Select(s => s.Id));
        }

        [Test]
        public void CloseDay_HappyAnimal_CountsHappyDayAndAttractiveness()
        {
            var rabbit = Add();
            var summary = Cycle().CloseDay(1, Season.Spring, 0);
            Assert.AreEqual(1, rabbit.happyDays);
            Assert.AreEqual(_species["Conejo"].HappyAttractiveness, summary.Attractiveness, 1e-4f);
            Assert.AreEqual("Conejo", summary.FavoriteSpeciesId);
        }

        [Test]
        public void CloseDay_NotEnoughCoinsForRations_ChargesNothingAndTheyEatBasicFood()
        {
            _wallet = new Wallet(0);
            var rabbit = Add(happyDays: 3);
            for (var i = 0; i < 9; i++) Add(housed: false); // 10 raciones de 3 = 30, más que las 24 monedas de entrada
            var summary = Cycle().CloseDay(1, Season.Spring, 0);
            Assert.IsFalse(summary.RationsPaid);
            Assert.AreEqual(24, _wallet.Coins);
            Assert.IsTrue(_animals.All(a => a.ateBasicFood));
            Assert.AreEqual(4, rabbit.happyDays, "Ese día comió bien: la comida básica se nota al día siguiente (decisiones.md, 8)");
        }

        [Test]
        public void CloseDay_DayAfterBasicFood_HappyStreakStarsOver()
        {
            var rabbit = Add(happyDays: 3);
            rabbit.ateBasicFood = true;
            Cycle().CloseDay(2, Season.Spring, 0);
            Assert.AreEqual(0, rabbit.happyDays, "A lo más normal, también para las crías");
        }

        [Test]
        public void Preview_AfterANightOfBasicFood_IsAtMostNormal()
        {
            var rabbit = Add();
            var cycle = Cycle();
            var happy = cycle.Preview(2, Season.Spring, 0);
            rabbit.ateBasicFood = true;
            var normal = cycle.Preview(2, Season.Spring, 0);
            Assert.AreEqual(happy.Attractiveness * _animalSettings.normalAttractivenessFactor, normal.Attractiveness, 1e-4f);
            Assert.Less(normal.Satisfaction, happy.Satisfaction);
        }

        [Test]
        public void CloseDay_UnpaidRations_TheBerryGoesToTheMostExpensiveRation()
        {
            // Una baya vale la ración de un animal (decisiones.md, 11), y va primero a la más cara, como en DayIncome.Rations.
            _wallet = new Wallet(0);
            _backpack.Add(Forage.Berry);
            var rabbit = Add();
            var deer = Add("Ciervo", housed: false);
            for (var i = 0; i < 8; i++) Add(housed: false); // 9 conejos de 3 y un ciervo de 9: 36 - 9 = 27, más que 24
            Assert.IsFalse(Cycle().CloseDay(1, Season.Spring, 0).RationsPaid);
            Assert.IsFalse(deer.ateBasicFood);
            Assert.IsTrue(rabbit.ateBasicFood);
        }

        [Test]
        public void CloseDay_RationsPaid_NobodyAteBasicFood()
        {
            var rabbit = Add();
            rabbit.ateBasicFood = true;
            Assert.IsTrue(Cycle().CloseDay(1, Season.Spring, 0).RationsPaid);
            Assert.IsFalse(rabbit.ateBasicFood);
        }

        [Test]
        public void CloseDay_SatisfiedVisitorsReachGoal_LevelUpPaysPrize()
        {
            _level = new LevelProgress(TestData.Levels, 1, 39);
            Add();
            Add();
            Add();
            var summary = Cycle().CloseDay(1, Season.Spring, 0);
            Assert.IsTrue(summary.LeveledUp);
            Assert.AreEqual(2, summary.Level);
            Assert.AreEqual(600 + 24 - 9 + 500, _wallet.Coins);
        }

        [Test]
        public void CloseDay_SickAnimal_BreaksDaysWithoutSick()
        {
            _level = new LevelProgress(TestData.Levels, 1, 0, 2);
            Add().isSick = true;
            var summary = Cycle().CloseDay(1, Season.Spring, 0);
            Assert.AreEqual(1, summary.SickAnimals);
            Assert.AreEqual(0, _level.DaysWithoutSick);
            Assert.AreEqual(0f, summary.Attractiveness);
        }

        [Test]
        public void CloseDay_NoBinsOnDay2_DropsLitterAndReportsIt()
        {
            Add();
            var summary = Cycle().CloseDay(2, Season.Spring, 0);
            Assert.Greater(summary.LitterDropped, 0);
            Assert.AreEqual(VisitorNeed.Litter, summary.MissingNeed);
        }

        [Test]
        public void CloseDay_SameSeedAndDay_SameVisitors()
        {
            Add();
            var first = Cycle(5).CloseDay(9, Season.Spring, 0).Visitors;
            Assert.AreEqual(first, Cycle(5).CloseDay(9, Season.Spring, 0).Visitors);
        }

        [Test]
        public void CloseDay_HappyPairInSeason_BabiesAreBornAndGrow()
        {
            _wallet = new Wallet(100000);
            var female = Add(sex: Sex.Female, happyDays: 5);
            Add(sex: Sex.Male, happyDays: 5);
            var cycle = Cycle();
            var births = new List<AnimalState>();
            for (var day = 1; day <= 14 && births.Count == 0; day++)
            {
                foreach (var a in _animals) a.food = a.water = a.fun = NeedsRules.Max; // el jugador los cuida cada día
                births.AddRange(cycle.CloseDay(day, Season.Spring, 0).Births);
            }

            Assert.AreEqual(1, births.Count, "Recinto pequeño para 3: la camada se ajusta al único lugar libre");
            Assert.Contains(births[0], _animals);
            Assert.AreEqual(female.id, births[0].motherId);
            Assert.AreEqual(_enclosureId, births[0].enclosureId);
            Assert.AreEqual(3, _animals.Select(a => a.id).Distinct().Count());
            Assert.Greater(female.restDaysLeft, 0);

            var weight = births[0].weightKg;
            cycle.CloseDay(15, Season.Spring, 0);
            Assert.Greater(births[0].weightKg, weight);
        }

        [Test]
        public void CloseDay_PairOutOfSeason_NoConception()
        {
            _wallet = new Wallet(100000);
            Add(sex: Sex.Female, happyDays: 5);
            Add(sex: Sex.Male, happyDays: 5);
            var cycle = Cycle();
            var conceptions = Enumerable.Range(22, 7).Sum(day => cycle.CloseDay(day, Season.Winter, 0).Conceptions);
            Assert.AreEqual(0, conceptions);
            Assert.AreEqual(BreedingBlock.NotSeason, BreedingRules.Check(_animals[0], new[] { _animals[1] }, _species["Conejo"], Season.Winter, 1, _animalSettings));
        }

        [Test]
        public void CloseDay_TwoPregnantFemales_FirstLitterLeavesTheReservedPlace()
        {
            _grid = new ParkGrid(20, 20);
            _enclosureId = _grid.Place(new ItemDefinition("RecintoPequeno", 150, 0f, 3, 3, ItemKind.Enclosure, capacity: 5), 0, 0, 0).Id;
            _wallet = new Wallet(100000);
            var male = Add(sex: Sex.Male);
            var first = Add(sex: Sex.Female);
            var second = Add(sex: Sex.Female);
            first.pregnancyDaysLeft = second.pregnancyDaysLeft = 1;
            first.pregnancyFatherId = second.pregnancyFatherId = male.id;
            var summary = Cycle().CloseDay(5, Season.Spring, 0);
            Assert.AreEqual(2, summary.Births.Count, "Cada madre tiene una cría en los 2 lugares libres");
            Assert.AreEqual(0f, second.pregnancyDaysLeft);
        }

        [Test]
        public void CloseDay_PregnantFemaleInTheBox_BirthWaits()
        {
            var female = Add(sex: Sex.Female, housed: false);
            female.pregnancyDaysLeft = 1;
            var summary = Cycle().CloseDay(5, Season.Spring, 0);
            Assert.IsEmpty(summary.Births);
            Assert.AreEqual(1f, female.pregnancyDaysLeft);
        }

        [Test]
        public void CloseDay_Level3WithShopAndStall_SellsSouvenirsAndSnacks()
        {
            _level = new LevelProgress(TestData.Levels, 3);
            // La tienda y el puesto, pegados a un camino desde la entrada (decisiones.md, 10); el recinto, lejos de él.
            _grid = new ParkGrid(20, 20);
            _enclosureId = _grid.Place(SmallEnclosure, 0, 10, 0).Id;
            for (var x = 0; x < 12; x++) _grid.Place(new ItemDefinition("CaminoDeTierra", 2, 0f, 1, 1, ItemKind.Path), x, 0, 2);
            _grid.Place(new ItemDefinition(ParkServices.ShopItem, 600, 5f, 4, 4, ItemKind.Object), 5, 1, 600);
            _grid.Place(new ItemDefinition(ParkServices.FoodStallItem, 350, 2f, 2, 2, ItemKind.Object), 10, 1, 350);
            Add();
            var summary = Cycle().CloseDay(5, Season.Spring, 0);
            Assert.Greater(summary.ShopIncome, 0);
            Assert.AreEqual(DayIncome.Snacks(summary.Visitors, 1, 3, _economy), summary.SnackIncome);
        }

        [Test]
        public void OpenDay_ParkChangesDuringTheDay_ClosesWithTheSameVisitors()
        {
            var cycle = Cycle();
            var opened = cycle.OpenDay(5, Season.Spring, 0);
            for (var x = 0; x < 6; x++) _grid.Place(ParkGridTests.Tree, x, 9, 0);
            Assert.Greater(cycle.Preview(5, Season.Spring, 0).Attractiveness, opened.Attractiveness);
            Assert.AreEqual(opened.Visitors, cycle.Preview(5, Season.Spring, 0).Visitors, "La vista previa también usa los fijados");
            Assert.AreEqual(opened.Visitors, cycle.CloseDay(5, Season.Spring, 0).Visitors);
        }

        [Test]
        public void Preview_ChangesNothing_AndMatchesTheClose()
        {
            var cycle = Cycle();
            var coins = _wallet.Coins;
            var preview = cycle.Preview(5, Season.Spring, 0);
            Assert.AreEqual(coins, _wallet.Coins);
            var closed = cycle.CloseDay(5, Season.Spring, 0);
            Assert.AreEqual(preview.Visitors, closed.Visitors);
            Assert.AreEqual(preview.Satisfaction, closed.Satisfaction);
            Assert.AreEqual(preview.Attractiveness, closed.Attractiveness);
        }

        [Test]
        public void CloseDay_BerriesInTheBackpack_ReplaceRations()
        {
            var cycle = Cycle();
            Add();
            Add(sex: Sex.Female);
            _backpack.Add(Forage.Berry, 10);
            _backpack.Add(Forage.Fruit, 1);
            var day = cycle.CloseDay(2, Season.Spring, 0);
            Assert.AreEqual(2, day.FreeRations, "Una por animal");
            Assert.AreEqual(0, day.RationCost);
            Assert.AreEqual(8, _backpack.Count(Forage.Berry), "Se comen las bayas primero");
            Assert.AreEqual(1, _backpack.Count(Forage.Fruit));
        }

        [Test]
        public void CloseDay_ManyAnimals_AtMostFourPerZone_FruitsCoverWhatBerriesDoNot()
        {
            var cycle = Cycle();
            for (var i = 0; i < 9; i++) Add();
            _backpack.Add(Forage.Berry, 2);
            _backpack.Add(Forage.Fruit, 10);
            var day = cycle.CloseDay(2, Season.Spring, 0);
            Assert.AreEqual(2 + 4, day.FreeRations, "2 bayas y el tope de 4 frutas");
            Assert.AreEqual(0, _backpack.Count(Forage.Berry));
            Assert.AreEqual(6, _backpack.Count(Forage.Fruit));
        }

        [Test]
        public void CloseDay_NoAnimals_KeepsTheBerries()
        {
            _backpack.Add(Forage.Berry, 3);
            Assert.AreEqual(0, Cycle().CloseDay(2, Season.Spring, 0).FreeRations);
            Assert.AreEqual(3, _backpack.Count(Forage.Berry));
        }

        [Test]
        public void CloseDay_ForageIsEatenBeforePaying()
        {
            var cycle = Cycle();
            Add();
            Add();
            _backpack.Add(Forage.Berry, 1);
            var day = cycle.CloseDay(30, Season.Spring, 0);
            Assert.AreEqual(1, day.FreeRations);
            Assert.AreEqual(0, _backpack.Count(Forage.Berry), "Se comen antes de pagar, alcance o no para el resto");
        }
    }
}
