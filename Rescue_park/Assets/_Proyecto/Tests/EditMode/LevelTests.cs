using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Saving;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Niveles del parque: metas, premios, desbloqueos y terreno por nivel.
    public class LevelTests
    {
        private LevelTable _table;
        private Wallet _wallet;

        [SetUp]
        public void SetUp()
        {
            _table = LevelTable.CreateDefault();
            _wallet = new Wallet(0);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_table);

        private static Dictionary<string, string> Economy(string system, string rule) =>
            Core.CsvParser.ParseWithHeader(TestData.Read("economia.csv")).Single(r => r["sistema"] == system && r["regla"] == rule);

        // "500 · 800 · 1.500 · 3.000" → 500, 800, 1500, 3000 (el punto es separador de miles).
        private static int[] Numbers(string text) =>
            Regex.Matches(text, @"\d[\d.]*").Cast<Match>().Select(m => int.Parse(m.Value.Replace(".", ""), CultureInfo.InvariantCulture)).ToArray();

        private static Zone ZoneOf(string speciesId) =>
            new[] { "Tucan", "Capibara", "Coati", "Perezoso", "Guacamayo", "MonoCapuchino", "Tapir", "Okapi" }.Contains(speciesId) ? Zone.Jungle : Zone.Forest;

        private static List<AnimalState> Animals(params string[] species) =>
            species.Select((s, i) => new AnimalState { id = i + 1, speciesId = s, enclosureId = 1 }).ToList();

        private static List<AnimalState> Many(int count, string species) => Animals(Enumerable.Repeat(species, count).ToArray());

        [Test]
        public void Defaults_NumbersPerLevel_MatchEconomiaCsv()
        {
            CollectionAssert.AreEqual(Numbers(Economy("Premios", "Al subir de nivel")["valor"]), Enumerable.Range(2, 4).Select(l => _table.Get(l).Prize));
            // decisiones.md, 25: más grande que en economia.csv.
            CollectionAssert.AreEqual(new[] { 504, 720, 1040, 1500, 1700 }, Enumerable.Range(1, 5).Select(l => _table.Get(l).TerrainCells));
            CollectionAssert.AreEqual(Numbers(Economy("Visitantes", "Aforo por nivel (visitantes al día)")["valor"]), Enumerable.Range(1, 5).Select(l => _table.Get(l).DailyCapacity));
            CollectionAssert.AreEqual(Numbers(Economy("Ingresos", "Entrada por visitante")["valor"]), Enumerable.Range(1, 5).Select(l => _table.Get(l).TicketPrice));
        }

        [Test]
        public void Defaults_Goals_MatchEconomiaCsv()
        {
            CollectionAssert.AreEqual(Numbers(Economy("Metas", "Nivel 2")["valor"]), new[] { _table.Get(2).RequiredAnimals, _table.Get(2).RequiredSatisfiedVisitors });
            CollectionAssert.AreEqual(Numbers(Economy("Metas", "Nivel 3")["valor"]), new[] { _table.Get(3).RequiredAnimals, _table.Get(3).RequiredSatisfiedVisitors, _table.Get(3).RequiredDaysWithoutSick });
            var level4 = Numbers(Economy("Metas", "Nivel 4")["valor"]); // 10 animales, 1 de cada especie del bosque, 600 satisfechos
            CollectionAssert.AreEqual(new[] { level4[0], level4[2] }, new[] { _table.Get(4).RequiredAnimals, _table.Get(4).RequiredSatisfiedVisitors });
            CollectionAssert.AreEqual(Numbers(Economy("Metas", "Nivel 5")["valor"]), new[] { _table.Get(5).RequiredAnimals, _table.Get(5).RequiredJungleAnimals, _table.Get(5).RequiredSatisfiedVisitors });

            // "Conejo, erizo, ardilla, tortuga, mapache y zorro rojo"
            var forest = Regex.Split(Economy("Metas", "Nivel 4")["nota"], ", | y ").Select(IdUtil.ToId);
            CollectionAssert.AreEquivalent(forest, _table.Get(4).RequiredSpecies);
        }

        [Test]
        public void Defaults_Terrain_EachLevelContainsThePrevious()
        {
            for (var level = 2; level <= _table.MaxLevel; level++)
            {
                Assert.GreaterOrEqual(_table.Get(level).Terrain.x, _table.Get(level - 1).Terrain.x, $"Nivel {level}");
                Assert.GreaterOrEqual(_table.Get(level).Terrain.y, _table.Get(level - 1).Terrain.y, $"Nivel {level}");
            }
        }

        private LevelProgress ReadyForLevel3()
        {
            var progress = new LevelProgress(_table);
            progress.AddSatisfiedVisitors(5000);
            for (var day = 0; day < 3; day++) progress.EndDay(false);
            return progress;
        }

        [Test]
        public void Sleep_GoalsForTwoLevels_LevelsUpOnlyOneAndPaysItsPrize()
        {
            var progress = ReadyForLevel3();
            var changed = 0;
            progress.LevelChanged += _ => changed++;
            Assert.IsTrue(progress.Sleep(Many(6, "Conejo"), ZoneOf, _wallet));
            Assert.AreEqual(2, progress.Level, "Un nivel por noche aunque alcance para más");
            Assert.AreEqual(500, _wallet.Coins);
            Assert.AreEqual(1, changed);
        }

        [Test]
        public void Sleep_SecondNight_ReachesTheNextLevel()
        {
            var progress = ReadyForLevel3();
            progress.Sleep(Many(6, "Conejo"), ZoneOf, _wallet);
            Assert.IsTrue(progress.Sleep(Many(6, "Conejo"), ZoneOf, _wallet));
            Assert.AreEqual(3, progress.Level);
            Assert.AreEqual(1300, _wallet.Coins);
        }

        [Test]
        public void LevelChanged_ApplyTerrain_OpensTheNewStrip()
        {
            var progress = new LevelProgress(_table);
            var grid = new ParkGrid(50, 34);
            LevelTerrain.Apply(grid, progress.Current);
            progress.LevelChanged += _ => LevelTerrain.Apply(grid, progress.Current);
            progress.AddSatisfiedVisitors(40);
            progress.Sleep(Many(3, "Conejo"), ZoneOf, _wallet);
            Assert.AreEqual((36, 20), (grid.OpenWidth, grid.OpenHeight));
        }

        [Test]
        public void Sleep_GoalsMissing_StaysAndSaysWhat()
        {
            var progress = new LevelProgress(_table);
            progress.AddSatisfiedVisitors(39);
            Assert.AreEqual(LevelGoal.Animals | LevelGoal.SatisfiedVisitors, progress.MissingGoals(Many(2, "Conejo"), ZoneOf));
            Assert.IsFalse(progress.Sleep(Many(2, "Conejo"), ZoneOf, _wallet));
            Assert.AreEqual(1, progress.Level);
            Assert.AreEqual(0, _wallet.Coins);
        }

        [Test]
        public void EndDay_SickAtTheEnd_ResetsTheStreakForLevel3()
        {
            var progress = new LevelProgress(_table, 2, 200);
            progress.EndDay(false);
            progress.EndDay(false);
            progress.EndDay(true);
            progress.EndDay(false);
            Assert.AreEqual(LevelGoal.DaysWithoutSick, progress.MissingGoals(Many(6, "Conejo"), ZoneOf));
            progress.EndDay(false);
            progress.EndDay(false);
            Assert.AreEqual(LevelGoal.None, progress.MissingGoals(Many(6, "Conejo"), ZoneOf));
        }

        [Test]
        public void MissingGoals_Level4_NeedsEachForestSpecies()
        {
            var progress = new LevelProgress(_table, 3, 600);
            var animals = Animals("Conejo", "Erizo", "Ardilla", "Tortuga", "Mapache", "Conejo", "Conejo", "Conejo", "Conejo", "Conejo");
            Assert.AreEqual(LevelGoal.RequiredSpecies, progress.MissingGoals(animals, ZoneOf));
            animals[9].speciesId = "ZorroRojo";
            Assert.AreEqual(LevelGoal.None, progress.MissingGoals(animals, ZoneOf));
        }

        [Test]
        public void MissingGoals_AnimalsInTheTransportBox_DoNotCount()
        {
            // decisiones.md, 9: solo cuentan los animales alojados en un recinto.
            var progress = new LevelProgress(_table, 4, 1800);
            var animals = Many(18, "Conejo").Concat(Many(12, "Capibara")).ToList();
            Assert.AreEqual(LevelGoal.None, progress.MissingGoals(animals, ZoneOf));
            animals[0].enclosureId = 0;
            animals[29].enclosureId = 0;
            Assert.AreEqual(LevelGoal.Animals | LevelGoal.JungleAnimals, progress.MissingGoals(animals, ZoneOf));
        }

        [Test]
        public void MissingGoals_Level5_NeedsTwelveJungleAnimals()
        {
            var progress = new LevelProgress(_table, 4, 1800);
            var animals = Many(19, "Conejo").Concat(Many(11, "Capibara")).ToList();
            Assert.AreEqual(LevelGoal.JungleAnimals, progress.MissingGoals(animals, ZoneOf));
            animals[0].speciesId = "Tucan";
            Assert.AreEqual(LevelGoal.None, progress.MissingGoals(animals, ZoneOf));
            Assert.IsTrue(progress.Sleep(animals, ZoneOf, _wallet));
            Assert.AreEqual(3000, _wallet.Coins);
            Assert.IsFalse(progress.Sleep(animals, ZoneOf, _wallet), "La Reserva es el último nivel");
        }

        [Test]
        public void IsSpeciesUnlocked_ByLevel_FollowsTheTable()
        {
            Assert.IsTrue(new LevelProgress(_table).IsSpeciesUnlocked("Conejo"));
            Assert.IsFalse(new LevelProgress(_table).IsSpeciesUnlocked("Ardilla"));
            Assert.IsTrue(new LevelProgress(_table, 2).IsSpeciesUnlocked("Ardilla"));
        }

        [Test]
        public void IsSpeciesUnlocked_ByMission_OpensJungleSpecies()
        {
            var progress = new LevelProgress(_table, 4);
            Assert.IsFalse(progress.IsSpeciesUnlocked("Tucan"));
            progress.UnlockSpecies("Tucan");
            Assert.IsTrue(progress.IsSpeciesUnlocked("Tucan"));
        }

        [Test]
        public void IsItemUnlocked_ItemOfLevel2_OnlyFromLevel2()
        {
            var bench = new ItemDefinition("Banca", 120, 4, 2, 1, ItemKind.Object, level: 2);
            Assert.IsFalse(new LevelProgress(_table).IsItemUnlocked(bench));
            Assert.IsTrue(new LevelProgress(_table, 2).IsItemUnlocked(bench));
        }

        [Test]
        public void SetOpenArea_LeavingAnItemOutside_Throws()
        {
            var grid = new ParkGrid(50, 34);
            grid.Place(ParkGridTests.Tree, 30, 30, 50);
            Assert.Throws<System.InvalidOperationException>(() => grid.SetOpenArea(16, 12));
        }

        [Test]
        public void Validate_OutsideOpenTerrain_HasItsOwnReason()
        {
            var grid = new ParkGrid(50, 34);
            grid.SetOpenArea(_table.Get(1).Terrain.x, _table.Get(1).Terrain.y);
            Assert.AreEqual(EditError.None, grid.Validate(ParkGridTests.Tree, 27, 17, int.MaxValue));
            Assert.AreEqual(EditError.OutsideTerrain, grid.Validate(ParkGridTests.Tree, 28, 0, int.MaxValue));
            Assert.AreEqual(EditError.OutsideTerrain, grid.Validate(ParkGridTests.Bench, 27, 0, int.MaxValue), "A medias afuera tampoco");
            Assert.AreEqual(EditError.OutOfBounds, grid.Validate(ParkGridTests.Tree, 50, 0, int.MaxValue));
            grid.SetOpenArea(_table.Get(2).Terrain.x, _table.Get(2).Terrain.y);
            Assert.AreEqual(EditError.None, grid.Validate(ParkGridTests.Tree, 28, 0, int.MaxValue));
        }

        [Test]
        public void SaveRestore_LevelAndTerrain_RoundTrip()
        {
            var grid = new ParkGrid(50, 34);
            var progress = new LevelProgress(_table, 2, 77, 2);
            LevelTerrain.Apply(grid, progress.Current);
            progress.UnlockSpecies("Tortuga");
            var settings = new AnimalSettings();
            var data = SaveGame.Capture(_wallet, new GameClock(), grid, new CleaningSystem(settings), new List<AnimalState>(), progress, new RescueRanch.Inventory.Backpack(), new RescueRanch.Inventory.ForageZone(RescueRanch.Animals.Zone.Forest), new RescueRanch.Inventory.ForageZone(RescueRanch.Animals.Zone.Jungle), TestData.Missions, TestData.Neighbors, TestData.Employees, TestData.Gifts);
            var loaded = SaveGame.Restore(SaveGame.FromJson(SaveGame.ToJson(data)), _ => null, settings, _table);
            Assert.AreEqual(36, loaded.Grid.OpenWidth);
            Assert.AreEqual(20, loaded.Grid.OpenHeight);
            Assert.AreEqual(2, loaded.Progress.Level);
            Assert.AreEqual(77, loaded.Progress.SatisfiedVisitors);
            Assert.AreEqual(2, loaded.Progress.DaysWithoutSick);
            Assert.IsTrue(loaded.Progress.IsSpeciesUnlocked("Tortuga"));
        }

        [Test]
        public void Restore_ItemOutsideSavedTerrain_IsRemovedAndRefunded()
        {
            var data = new SaveData { version = SaveData.CurrentVersion, day = 1, coins = 10, gridWidth = 50, gridHeight = 34, level = 1 };
            data.placements.Add(new PlacedItemSave { id = 1, itemId = "Arbol", x = 30, y = 0, paidCost = 50 });
            var loaded = SaveGame.Restore(data, id => id == "Arbol" ? ParkGridTests.Tree : null, new AnimalSettings(), _table);
            Assert.AreEqual(1, loaded.Repairs.Count);
            Assert.AreEqual(60, loaded.Wallet.Coins);
        }

        [Test]
        public void Restore_Version1_LoadsAtLevel1WithItsTerrain()
        {
            var loaded = SaveGame.Restore(SaveGame.FromJson("{\"version\":1,\"gridWidth\":50,\"gridHeight\":34}"), _ => null, new AnimalSettings(), _table);
            Assert.AreEqual(28, loaded.Grid.OpenWidth);
            Assert.AreEqual(18, loaded.Grid.OpenHeight);
            Assert.AreEqual(1, loaded.Progress.Level);
        }
    }
}
