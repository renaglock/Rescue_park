using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Sanctuary;

namespace RescueRanch.Tests
{
    /// Satisfacción, servicios, tienda, snacks y raciones (economia.csv).
    public class DayRulesTests
    {
        private EconomySettings _s;
        private AnimalSettings _animal;
        private Dictionary<string, SpeciesData> _species;

        [SetUp]
        public void SetUp()
        {
            _s = new EconomySettings();
            _animal = new AnimalSettings();
        }

        [TearDown]
        public void TearDown()
        {
            TestData.DestroySpecies(_species);
            _species = null; // NUnit reusa la instancia: sin esto la prueba siguiente vería especies destruidas
        }

        private SpeciesData Species(string id) => (_species ??= TestData.AllSpecies())[id];

        private static ParkServices Services(int bins = 0, int seats = 0, int toilets = 0, int stalls = 0, int shops = 0, bool viewpoint = false) =>
            new ParkServices(bins, seats, toilets, stalls, shops, viewpoint);

        // Día 1: las necesidades todavía no cuentan.
        private float Satisfaction(float happiness, int sick = 0, int visitors = 10, ParkServices services = default, int level = 1, int day = 1,
            bool macaw = false) =>
            SatisfactionRules.Satisfaction(happiness, sick, visitors, services, level, day, macaw, _s, out _);

        private static float[] CsvNumbers(string system, string rule, string column = "valor") =>
            Regex.Matches(CsvParser.ParseWithHeader(TestData.Read("economia.csv")).Single(r => r["sistema"] == system && r["regla"] == rule)[column]
                .Replace(',', '.'), @"\d+(\.\d+)?").Cast<Match>().Select(m => float.Parse(m.Value, CultureInfo.InvariantCulture)).ToArray();

        [Test]
        public void Defaults_ServicesAndShop_MatchEconomiaCsv()
        {
            Assert.AreEqual(CsvNumbers("Servicios", "Basurero")[0], _s.visitorsPerBin);
            Assert.AreEqual(CsvNumbers("Servicios", "Asiento")[0], _s.visitorsPerSeat);
            CollectionAssert.AreEqual(CsvNumbers("Servicios", "Asiento", "nota"), new[] { _s.benchSeats, _s.picnicTableSeats, _s.gazeboSeats });
            Assert.AreEqual(CsvNumbers("Servicios", "Baño")[0], _s.visitorsPerToilet);
            Assert.AreEqual(CsvNumbers("Servicios", "Puesto de comida")[0], _s.salesPerFoodStall);
            Assert.AreEqual(CsvNumbers("Ingresos", "Capacidad de una tienda")[0], _s.buyersPerShop);
            CollectionAssert.AreEqual(CsvNumbers("Ingresos", "Gasto medio en la tienda"), new[] { _s.shopSpendBase, _s.shopSpendPerSpecies, _s.shopSpendPerRareSpecies });
            CollectionAssert.AreEqual(CsvNumbers("Ingresos", "Gasto medio en la tienda", "nota"), new[] { _s.shopSpendCap, _s.reserveShopSpendCap });
        }

        // 0,6 → 60 (el CSV escribe porcentajes), redondeado para no comparar floats exactos.
        private static float Percent(float fraction) => (float)System.Math.Round(fraction * 100, 3);

        [Test]
        public void Defaults_Satisfaction_MatchEconomiaCsv()
        {
            CollectionAssert.AreEqual(CsvNumbers("Satisfacción", "Base"), new[] { Percent(_s.satisfactionBase), Percent(_s.satisfactionFromHappiness) });
            CollectionAssert.AreEqual(CsvNumbers("Satisfacción", "Base", "nota"), new[] { Percent(_s.sickAnimalPenalty), _s.maxSickAnimalsCounted });
            Assert.AreEqual(CsvNumbers("Satisfacción", "Necesidad sin cubrir")[0], Percent(_s.unmetNeedMaxPenalty));
            CollectionAssert.AreEqual(CsvNumbers("Satisfacción", "Bonos y tope"),
                new[] { Percent(_s.viewpointBonus), Percent(_s.happyMacawBonus), Percent(_s.satisfactionCap) });
        }

        [Test]
        public void Defaults_NeedsSnacksAndRations_MatchEconomiaCsv()
        {
            // "Basura desde el nivel 1; descanso y baño desde el 2; comida desde el 3"
            CollectionAssert.AreEqual(CsvNumbers("Satisfacción", "Necesidad sin cubrir", "nota"), new[] { _s.litterNeedFromLevel, _s.restNeedFromLevel, _s.foodNeedFromLevel });
            Assert.AreEqual(_s.restNeedFromLevel, _s.toiletNeedFromLevel);
            Assert.AreEqual(CsvNumbers("Visitantes", "Día 1 (tutorial)", "nota")[0], _s.needsFromDay);
            CollectionAssert.AreEqual(CsvNumbers("Ingresos", "Snacks"), new[] { Percent(_s.hungryVisitors), _s.snackPrice });
            Assert.AreEqual(CsvNumbers("Ingresos", "Snacks", "nota")[0], _s.snacksFromLevel);
            Assert.AreEqual(CsvNumbers("Ingresos", "Visitantes que compran en la tienda", "nota")[0], _s.shopFromLevel);
            Assert.AreEqual(CsvNumbers("Gastos", "Ración diaria por animal", "nota")[1], _s.winterRationMultiplier, 1e-5f);
        }

        [Test]
        public void ServiceIds_ExistInTheCatalog()
        {
            var ids = CatalogCsv.Parse(TestData.Read("catalogo.csv")).Select(i => i.Id).ToList();
            var services = new[] { ParkServices.BinItem, ParkServices.BenchItem, ParkServices.PicnicTableItem, ParkServices.GazeboItem,
                ParkServices.ToiletItem, ParkServices.FoodStallItem, ParkServices.ShopItem, ParkServices.ViewpointItem };
            CollectionAssert.IsSubsetOf(services, ids);
            Assert.IsTrue(CsvParser.ParseWithHeader(TestData.Read("especies.csv")).Any(r => IdUtil.ToId(r["especie"]) == DayCycle.MacawSpecies));
        }

        [Test]
        public void Count_SeatsFromBenchPicnicTableAndGazebo()
        {
            var grid = new ParkGrid(20, 20);
            var catalog = CatalogCsv.Parse(TestData.Read("catalogo.csv")).ToDictionary(i => i.Id);
            // Todos pegados a un camino desde la entrada: sin camino no atienden (decisiones.md, 10).
            for (var x = 0; x < 12; x++) grid.Place(catalog["CaminoDeTierra"], x, 0, 0);
            grid.Place(catalog[ParkServices.BenchItem], 0, 1, 0);
            grid.Place(catalog[ParkServices.PicnicTableItem], 3, 1, 0);
            grid.Place(catalog[ParkServices.GazeboItem], 6, 1, 0);
            grid.Place(catalog[ParkServices.ViewpointItem], 10, 1, 0);
            var services = ParkServices.Count(grid, _s);
            Assert.AreEqual(2 + 4 + 6, services.Seats);
            Assert.IsTrue(services.HasViewpoint);
            Assert.AreEqual(0, services.Bins);
        }

        [Test]
        public void Satisfaction_HalfHappiness_Is80Percent() => Assert.AreEqual(0.8f, Satisfaction(50f), 1e-5f);

        [Test]
        public void Satisfaction_AllHappy_CappedAt97Percent() => Assert.AreEqual(0.97f, Satisfaction(100f), 1e-5f);

        [Test]
        public void Satisfaction_SickAnimals_Minus3PercentEachUpToFive()
        {
            Assert.AreEqual(0.8f - 0.06f, Satisfaction(50f, sick: 2), 1e-5f);
            Assert.AreEqual(0.8f - 0.15f, Satisfaction(50f, sick: 9), 1e-5f);
        }

        [TestCase(VisitorNeed.Litter, 1, 1, false)]
        [TestCase(VisitorNeed.Litter, 1, 2, true)]
        [TestCase(VisitorNeed.Rest, 1, 5, false)]
        [TestCase(VisitorNeed.Rest, 2, 5, true)]
        [TestCase(VisitorNeed.Toilet, 2, 5, true)]
        [TestCase(VisitorNeed.Food, 2, 5, false)]
        [TestCase(VisitorNeed.Food, 3, 5, true)]
        public void IsActive_ByLevelFromDay2(VisitorNeed need, int level, int day, bool active) =>
            Assert.AreEqual(active, SatisfactionRules.IsActive(need, level, day, _s));

        [Test]
        public void Satisfaction_NoBins_Minus30PercentAndLitterIsMissing()
        {
            var value = SatisfactionRules.Satisfaction(50f, 0, 50, default, 1, 2, false, _s, out var missing);
            Assert.AreEqual(0.8f - 0.3f, value, 1e-5f);
            Assert.AreEqual(VisitorNeed.Litter, missing);
        }

        [Test]
        public void Satisfaction_BinsForHalf_Minus15Percent() => Assert.AreEqual(0.8f - 0.15f, Satisfaction(50f, visitors: 50, services: Services(bins: 1), day: 2), 1e-5f);

        [Test]
        public void Satisfaction_EnoughServicesAtLevel3_NoPenalty()
        {
            var services = Services(bins: 4, seats: 13, toilets: 3, stalls: 1);
            var value = SatisfactionRules.Satisfaction(50f, 0, 100, services, 3, 5, false, _s, out var missing);
            Assert.AreEqual(0.8f, value, 1e-5f);
            Assert.AreEqual(VisitorNeed.None, missing);
        }

        [Test]
        public void Satisfaction_FoodOnlyForTheHungryHalf()
        {
            // 100 visitantes, 50 con hambre y un puesto para 60: alcanza.
            Assert.AreEqual(0f, SatisfactionRules.Shortage(VisitorNeed.Food, 100, Services(stalls: 1), _s));
            Assert.AreEqual(0.5f, SatisfactionRules.Shortage(VisitorNeed.Food, 240, Services(stalls: 1), _s), 1e-5f);
        }

        [Test]
        public void Satisfaction_ViewpointAndHappyMacaw_Add3PercentEach() =>
            Assert.AreEqual(0.86f, Satisfaction(50f, services: Services(viewpoint: true), macaw: true), 1e-5f);

        [Test]
        public void SatisfiedVisitors_RoundsVisitorsTimesSatisfaction() => Assert.AreEqual(41, SatisfactionRules.SatisfiedVisitors(50, 0.81f));

        [Test]
        public void Shop_BeforeLevel2OrWithoutShop_Zero()
        {
            Assert.AreEqual(0, DayIncome.Shop(100, 0.8f, 1, 1, false, 2, 0, _s));
            Assert.AreEqual(0, DayIncome.Shop(100, 0.8f, 0, 2, false, 2, 0, _s));
        }

        [Test]
        public void Shop_Level2_BuyersTimesAverageSpend()
        {
            // 100 × (25 % + 35 % × 0,8) = 53 compradores; gasto 4 + 0,5 × 4 + 2 × 1 = 8.
            Assert.AreEqual(53 * 8, DayIncome.Shop(100, 0.8f, 1, 2, false, 4, 1, _s));
        }

        [Test]
        public void Shop_ManySpecies_SpendCappedAt12And15InReserve()
        {
            Assert.AreEqual(53 * 12, DayIncome.Shop(100, 0.8f, 1, 4, false, 16, 2, _s));
            Assert.AreEqual(53 * 15, DayIncome.Shop(100, 0.8f, 1, 5, true, 16, 2, _s));
        }

        [Test]
        public void Shop_MoreBuyersThanOneShop_Capped120PerShop()
        {
            Assert.AreEqual(120 * 8, DayIncome.Shop(300, 0.8f, 1, 2, false, 4, 1, _s));
            Assert.AreEqual(159 * 8, DayIncome.Shop(300, 0.8f, 2, 2, false, 4, 1, _s));
        }

        [Test]
        public void Snacks_FromLevel3_HalfTheVisitorsCappedPerStall()
        {
            Assert.AreEqual(0, DayIncome.Snacks(100, 1, 2, _s));
            Assert.AreEqual(50 * 3, DayIncome.Snacks(100, 1, 3, _s));
            Assert.AreEqual(60 * 3, DayIncome.Snacks(200, 1, 3, _s));
        }

        [Test]
        public void Ration_SpeciesRationRareIncluded() => Assert.AreEqual(9f, DayIncome.Ration(Species("PandaRojo"), Season.Spring, _animal, _s));

        [Test]
        public void Ration_Winter_Plus25PercentAndHibernatorsEatAQuarter()
        {
            Assert.AreEqual(6f * 1.25f, DayIncome.Ration(Species("ZorroRojo"), Season.Winter, _animal, _s), 1e-5f);
            Assert.AreEqual(3f * 0.25f, DayIncome.Ration(Species("Erizo"), Season.Winter, _animal, _s), 1e-5f);
        }

        [Test]
        public void Rations_AllAnimals_SumRounded()
        {
            var animals = new[] { "Conejo", "Conejo", "Erizo", "Tucan" }.Select(id => new AnimalState { speciesId = id });
            // Invierno: conejos 3,75 + 3,75, erizo 0,75 y tucán 6,25 = 14,5, que se redondea a 15.
            Assert.AreEqual(15, DayIncome.Rations(animals, Species, Season.Winter, _animal, _s));
        }
    }
}
