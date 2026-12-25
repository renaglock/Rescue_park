using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RescueRanch.Core;
using RescueRanch.Sanctuary;
using UnityEditor;

namespace RescueRanch.Tests
{
    /// Atractivo del parque, visitantes del día y entradas.
    public class VisitorTests
    {
        private EconomySettings _settings;

        [SetUp]
        public void SetUp() => _settings = new EconomySettings();

        [Test]
        public void DefaultsAndAsset_BinReach_MatchesTheCatalog()
        {
            // catalogo.csv: "si hay uno a 4 casillas o menos" (decisiones.md, 10).
            var rule = CsvParser.ParseWithHeader(TestData.Read("catalogo.csv")).Single(r => r["objeto"] == "Basurero")["uso_o_regla"];
            foreach (var s in DefaultsAndAsset()) Assert.AreEqual((int)CsvNumbers(rule)[0], s.binReach);
        }

        [Test]
        public void DefaultsAndAsset_LitterAndDirtyEnclosures_KeepTheDecidedNumbers()
        {
            // decisiones.md, 7: se quedan estos números, a balancear jugando.
            foreach (var s in DefaultsAndAsset())
                Assert.AreEqual((2f, 5f, 0.2f), (s.litterAttractivenessPenalty, s.dirtyEnclosureAttractivenessPenalty, s.litterPerUnservedVisitor));
        }

        private static ParkLevel Level(int level) => TestData.Levels.Get(level);

        private static Dictionary<string, string> Economy(string system, string rule) =>
            CsvParser.ParseWithHeader(TestData.Read("economia.csv")).Single(r => r["sistema"] == system && r["regla"] == rule);

        private int Visitors(float attractiveness, Season season = Season.Spring, int level = 5, int seed = 1, int day = 10) =>
            VisitorRules.DailyVisitors(day, attractiveness, season, Level(level), new Random(seed), _settings);

        // Los números de un texto del CSV, con la coma decimal: "8 + 2,9 × atractivo^0,65" → 8, 2.9, 0.65.
        private static float[] CsvNumbers(string text) =>
            Regex.Matches(text.Replace(',', '.'), @"\d+(\.\d+)?").Cast<Match>().Select(m => float.Parse(m.Value, CultureInfo.InvariantCulture)).ToArray();

        private static IEnumerable<EconomySettings> DefaultsAndAsset()
        {
            yield return new EconomySettings();
            var asset = AssetDatabase.LoadAssetAtPath<EconomySettingsAsset>("Assets/_Proyecto/Datos/AjustesEconomia.asset");
            Assert.IsNotNull(asset, "Falta Datos/AjustesEconomia.asset: corre Rescue Ranch > Crear ajustes de economía");
            yield return asset.Settings;
        }

        private static ParkGrid GridWith(params (ItemDefinition item, int x)[] items)
        {
            var grid = new ParkGrid(10, 10);
            foreach (var (item, x) in items) grid.Place(item, x, 0, item.Cost);
            return grid;
        }

        private static readonly ItemDefinition Flowers = new ItemDefinition("Flores", 25, 1f, 1, 1, ItemKind.Object);
        private static readonly ItemDefinition StonePath = new ItemDefinition("CaminoDePiedra", 8, 0.25f, 1, 1, ItemKind.Path);
        private static readonly ItemDefinition Log = new ItemDefinition("TroncoCaido", 90, 3f, 2, 1, ItemKind.Object);

        [Test]
        public void DefaultsAndAsset_VisitorNumbers_MatchEconomiaCsv()
        {
            var formula = CsvNumbers(Economy("Visitantes", "Visitantes al día")["valor"]);
            var random = CsvNumbers(Economy("Visitantes", "Visitantes al día")["nota"])[0] / 100f;
            var seasons = CsvNumbers(Economy("Visitantes", "Estaciones")["valor"]); // verano +15 · invierno −15
            var firstDay = CsvNumbers(Economy("Visitantes", "Día 1 (tutorial)")["valor"])[0];
            foreach (var s in DefaultsAndAsset())
            {
                Assert.AreEqual(formula[0], s.visitorBase, 1e-5f);
                Assert.AreEqual(VisitorFactor, s.visitorFactor, 1e-5f);
                Assert.AreEqual(formula[2], s.visitorExponent, 1e-5f);
                Assert.AreEqual(random, s.visitorRandomRange, 1e-5f);
                Assert.AreEqual(1 + seasons[0] / 100f, s.summerVisitorMultiplier, 1e-5f);
                Assert.AreEqual(1 - seasons[1] / 100f, s.winterVisitorMultiplier, 1e-5f);
                Assert.AreEqual(firstDay, s.firstDayVisitors);
            }
        }

        [Test]
        public void Items_EachObjectAndPaintedCell_Adds()
        {
            var grid = GridWith((Flowers, 0), (Log, 1), (StonePath, 3), (StonePath, 4));
            Assert.AreEqual(1f + 3f + 0.25f * 2, ParkAttractiveness.Items(grid), 1e-4f);
        }

        [Test]
        public void Total_LitterAndDirtyEnclosures_Subtract()
        {
            var grid = GridWith((Log, 0));
            var expected = 3f + 20f - 2 * _settings.litterAttractivenessPenalty - _settings.dirtyEnclosureAttractivenessPenalty;
            Assert.AreEqual(expected, ParkAttractiveness.Total(grid, 20f, 2, 1, _settings), 1e-4f);
        }

        [Test]
        public void Total_MoreDirtThanAttraction_IsZero()
        {
            Assert.AreEqual(0f, ParkAttractiveness.Total(GridWith((Flowers, 0)), 0f, 50, 5, _settings));
        }

        [Test]
        public void Total_NegativeCounts_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ParkAttractiveness.Total(GridWith(), 0f, -1, 0, _settings));
            Assert.Throws<ArgumentOutOfRangeException>(() => ParkAttractiveness.Total(GridWith(), 0f, 0, -1, _settings));
        }

        [Test]
        public void DailyVisitors_InvalidArguments_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Visitors(10f, day: 0));
            Assert.Throws<ArgumentNullException>(() => VisitorRules.DailyVisitors(2, 10f, Season.Spring, null, new Random(1), _settings));
            Assert.Throws<ArgumentNullException>(() => VisitorRules.DailyVisitors(2, 10f, Season.Spring, Level(1), null, _settings));
            Assert.Throws<ArgumentOutOfRangeException>(() => VisitorRules.TicketIncome(-1, Level(1)));
        }

        [Test]
        public void DailyVisitors_FirstDay_AreThree()
        {
            Assert.AreEqual(3, Visitors(500f, day: 1));
        }

        [Test]
        public void DailyVisitors_WithoutRandomness_FollowTheFormula()
        {
            _settings.visitorRandomRange = 0f;
            Assert.AreEqual((int)Math.Round(8 + VisitorFactor * Math.Pow(100, 0.65), MidpointRounding.AwayFromZero), Visitors(100f));
            Assert.AreEqual(8, Visitors(0f));
        }

        [Test]
        public void DailyVisitors_Seasons_SummerPlusAndWinterMinus15Percent()
        {
            _settings.visitorRandomRange = 0f;
            var spring = 8 + VisitorFactor * Math.Pow(200, 0.65);
            Assert.AreEqual((int)Math.Round(spring, MidpointRounding.AwayFromZero), Visitors(200f, Season.Autumn));
            Assert.AreEqual((int)Math.Round(spring * 1.15, MidpointRounding.AwayFromZero), Visitors(200f, Season.Summer));
            Assert.AreEqual((int)Math.Round(spring * 0.85, MidpointRounding.AwayFromZero), Visitors(200f, Season.Winter));
        }

        // El factor de la fórmula: decisiones.md, 28, manda sobre economia.csv.
        private const double VisitorFactor = 2.6;

        private static readonly double Expected300 = 8 + VisitorFactor * Math.Pow(300, 0.65);

        private List<int> VisitorsWithSeeds() => Enumerable.Range(0, 200).Select(seed => Visitors(300f, seed: seed)).ToList();

        [Test]
        public void DailyVisitors_Random_StaysWithinTenPercent()
        {
            Assert.That(VisitorsWithSeeds(), Is.All.InRange((int)Math.Floor(Expected300 * 0.9), (int)Math.Ceiling(Expected300 * 1.1)));
        }

        [Test]
        public void DailyVisitors_Random_SpreadsOverTheRange()
        {
            var values = VisitorsWithSeeds();
            Assert.Greater(values.Max() - values.Min(), (int)(Expected300 * 0.1));
        }

        [Test]
        public void DailyVisitors_SameSeed_SameVisitors()
        {
            Assert.AreEqual(Visitors(300f, seed: 7), Visitors(300f, seed: 7));
        }

        [Test]
        public void DailyVisitors_HugeAttractiveness_CappedByLevelCapacity()
        {
            for (var level = 1; level <= 5; level++)
                Assert.AreEqual(Level(level).DailyCapacity, Visitors(100000f, Season.Summer, level));
        }

        [Test]
        public void TicketIncome_DependsOnLevel()
        {
            Assert.AreEqual(10 * 8, VisitorRules.TicketIncome(10, Level(1)));
            Assert.AreEqual(10 * 12, VisitorRules.TicketIncome(10, Level(5)));
        }
    }
}
