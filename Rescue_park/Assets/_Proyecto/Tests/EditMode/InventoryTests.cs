using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Inventory;
using RescueRanch.Saving;
using RescueRanch.Sanctuary;

namespace RescueRanch.Tests
{
    /// La mochila, lo que se repone cada mañana, las bayas como comida gratis, las hierbas y el guardado.
    public class InventoryTests
    {
        private readonly EconomySettings _settings = new EconomySettings();

        [Test]
        public void Settings_MatchTheGddAndTheCsv()
        {
            // GDD, vecinos: "cada mañana el bosque repone unas 8 ramas, 6 piedras, 4 hierbas y 8 bayas".
            Assert.AreEqual(8, _settings.forestBranches);
            Assert.AreEqual(6, _settings.forestStones);
            Assert.AreEqual(4, _settings.forestHerbs);
            Assert.AreEqual(8, _settings.forestBerries);
            // decisiones.md, 11: la selva repone cada mañana 8 frutas, 8 ramas y 4 hierbas, también en el asset que usa el juego.
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<EconomySettingsAsset>("Assets/_Proyecto/Datos/AjustesEconomia.asset").Settings;
            foreach (var s in new[] { _settings, asset })
                Assert.AreEqual((8, 8, 4), (s.jungleFruits, s.jungleBranches, s.jungleHerbs));
            var row = TestData.Read("economia.csv").Split('\n').Single(l => l.Contains("Bayas y frutas recolectadas"));
            StringAssert.Contains($"Hasta {_settings.freeRationsPerZone} raciones gratis por zona", row);
        }

        [Test]
        public void Backpack_AddAndTake()
        {
            var backpack = new Backpack();
            var changes = new List<(Forage, int)>();
            backpack.Changed += (f, n) => changes.Add((f, n));
            backpack.Add(Forage.Branch, 3);
            Assert.IsTrue(backpack.TryTake(Forage.Branch, 2));
            Assert.IsFalse(backpack.TryTake(Forage.Branch, 2), "Solo queda 1");
            Assert.AreEqual(1, backpack.Count(Forage.Branch));
            Assert.AreEqual(0, backpack.Count(Forage.Stone));
            CollectionAssert.AreEqual(new[] { (Forage.Branch, 3), (Forage.Branch, 1) }, changes);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => backpack.Add(Forage.Herb, -1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => backpack.TryTake(Forage.Herb, -1));
        }

        [Test]
        public void ForestZone_GatherUntilEmpty_RefillsInTheMorning()
        {
            var forest = new ForageZone(Zone.Forest);
            var backpack = new Backpack();
            forest.Replenish(_settings);
            for (var i = 0; i < 6; i++) Assert.IsTrue(forest.Gather(Forage.Stone, backpack));
            Assert.IsFalse(forest.Gather(Forage.Stone, backpack), "Ya no quedan piedras hoy");
            Assert.IsFalse(forest.Gather(Forage.Fruit, backpack), "En el bosque no hay frutas");
            Assert.AreEqual(6, backpack.Count(Forage.Stone));
            forest.Gather(Forage.Berry, backpack);
            forest.Replenish(_settings);
            Assert.AreEqual(6, forest.Available(Forage.Stone));
            Assert.AreEqual(8, forest.Available(Forage.Berry), "Lo que no se recoge no se acumula");
        }

        [Test]
        public void JungleZone_HasFruitsBranchesAndHerbs()
        {
            var jungle = new ForageZone(Zone.Jungle);
            jungle.Replenish(_settings);
            Assert.Greater(jungle.Available(Forage.Fruit), 0);
            Assert.Greater(jungle.Available(Forage.Branch), 0);
            Assert.Greater(jungle.Available(Forage.Herb), 0);
            Assert.AreEqual(0, jungle.Available(Forage.Berry));
            Assert.AreEqual(0, jungle.Available(Forage.Stone));
        }

        [Test]
        public void Herbs_SpeedUpTheClinic_OnlyIfThereAreAny()
        {
            var animalSettings = new AnimalSettings();
            var animal = new AnimalState { isSick = true };
            var backpack = new Backpack();
            Assert.IsTrue(HealthRules.SendToClinic(animal, animalSettings));
            Assert.IsFalse(HerbRules.GiveHerbs(animal, backpack, animalSettings), "Sin hierbas no pasa nada");
            Assert.AreEqual(animalSettings.clinicCureDays, animal.recoveryDaysLeft, 1e-4f);
            backpack.Add(Forage.Herb, 2);
            Assert.IsTrue(HerbRules.GiveHerbs(animal, backpack, animalSettings));
            Assert.AreEqual(animalSettings.herbsCureDays, animal.recoveryDaysLeft, 1e-4f);
            Assert.IsFalse(HerbRules.GiveHerbs(animal, backpack, animalSettings), "Una vez por internación");
            Assert.AreEqual(1, backpack.Count(Forage.Herb));
        }

        [Test]
        public void Rations_FreeOnes_CoverTheMostExpensive()
        {
            var species = TestData.AllSpecies();
            try
            {
                var animals = new List<AnimalState>
                {
                    new AnimalState { speciesId = "Conejo" }, new AnimalState { speciesId = "Ciervo" }, new AnimalState { speciesId = "Conejo" }
                };
                var all = DayIncome.Rations(animals, id => species[id], Season.Spring, new AnimalSettings(), _settings);
                var oneFree = DayIncome.Rations(animals, id => species[id], Season.Spring, new AnimalSettings(), _settings, 1);
                Assert.AreEqual(all - species["Ciervo"].DailyRation, oneFree, 0.5f, "La ración libre es la del ciervo, la más cara");
                Assert.AreEqual(0, DayIncome.Rations(animals, id => species[id], Season.Spring, new AnimalSettings(), _settings, 10));
            }
            finally
            {
                TestData.DestroySpecies(species);
            }
        }

        [Test]
        public void Save_BackpackAndZones_RoundTrip_AndOldSavesStartEmpty()
        {
            var backpack = new Backpack();
            backpack.Add(Forage.Berry, 5);
            backpack.Add(Forage.Herb, 2);
            var forest = new ForageZone(Zone.Forest);
            forest.Replenish(_settings);
            forest.Gather(Forage.Branch, backpack, new UnityEngine.Vector2Int(12, 7));
            var jungle = new ForageZone(Zone.Jungle);
            var settings = new AnimalSettings();
            var data = SaveGame.Capture(new Wallet(100), new GameClock(), new ParkGrid(4, 4), new CleaningSystem(settings), new List<AnimalState>(),
                TestData.Reserve(), backpack, forest, jungle, TestData.Missions, TestData.Neighbors, TestData.Employees, TestData.Gifts);
            var loaded = SaveGame.Restore(SaveGame.FromJson(SaveGame.ToJson(data)), _ => null, settings, TestData.Levels);
            Assert.IsEmpty(loaded.Repairs);
            CollectionAssert.AreEqual(backpack.ToArray(), loaded.Backpack.ToArray());
            CollectionAssert.AreEqual(forest.ToArray(), loaded.Forest.ToArray());
            Assert.AreEqual(7, loaded.Forest.Available(Forage.Branch));
            CollectionAssert.AreEqual(new[] { new UnityEngine.Vector2Int(12, 7) }, loaded.Forest.Taken);
            Assert.IsEmpty(loaded.Jungle.Taken);

            // Una partida de la versión 3 no tiene mochila: carga vacía y sin reparaciones.
            data.version = 3;
            data.backpack = null;
            data.forest = null;
            data.jungle = null;
            data.forestTaken = null;
            var old = SaveGame.Restore(data, _ => null, settings, TestData.Levels);
            Assert.IsEmpty(old.Repairs);
            Assert.AreEqual(0, old.Backpack.Count(Forage.Berry));

            data.forest = forest.ToArray();
            data.forestTaken = new[] { 12, 7, 3 };
            Assert.Contains("Bosque con valores inválidos", SaveGame.Restore(data, _ => null, settings, TestData.Levels).Repairs);
            data.backpack = new[] { -3, 0, 0, 0, 0, 9 };
            Assert.Contains("Mochila con valores inválidos", SaveGame.Restore(data, _ => null, settings, TestData.Levels).Repairs);
        }

        [Test]
        public void ForageSystem_EachMorning_RefillsBothZones()
        {
            var clock = new GameClock(1, GameClock.SecondsPerHour * 20);
            var system = new ForageSystem(clock, _settings, new Backpack(), new ForageZone(Zone.Forest), new ForageZone(Zone.Jungle));
            Assert.AreEqual(0, system.Forest.Available(Forage.Berry), "Una partida cargada sin datos espera a la mañana");
            clock.Tick(GameClock.SecondsPerHour * 5);
            Assert.AreEqual(_settings.forestBerries, system.Forest.Available(Forage.Berry));
            Assert.AreEqual(_settings.jungleFruits, system.Jungle.Available(Forage.Fruit));
            system.Forest.Gather(Forage.Berry, system.Backpack);
            system.Detach();
            clock.Tick(GameClock.SecondsPerDay);
            Assert.AreEqual(_settings.forestBerries - 1, system.Forest.Available(Forage.Berry), "Sin escuchar al reloj no se repone");
            Assert.Throws<System.ArgumentException>(() => new ForageSystem(clock, _settings, new Backpack(), new ForageZone(Zone.Jungle), new ForageZone(Zone.Forest)));
        }

        [Test]
        public void Backpack_Load_RepairsNegativesExtrasAndHugeValues()
        {
            var backpack = new Backpack();
            Assert.AreEqual(3, backpack.Load(new[] { -1, int.MaxValue, 2, 0, 0, 7 }), "Un negativo, uno enorme y uno de más");
            Assert.AreEqual(0, backpack.Count(Forage.Berry));
            Assert.AreEqual(Backpack.MaxPerKind, backpack.Count(Forage.Herb));
            backpack.Add(Forage.Herb, int.MaxValue);
            Assert.AreEqual(Backpack.MaxPerKind, backpack.Count(Forage.Herb), "Sin desbordes");
            Assert.AreEqual(0, backpack.Load(null));
            Assert.AreEqual(0, backpack.Count(Forage.Branch));
        }
    }
}
