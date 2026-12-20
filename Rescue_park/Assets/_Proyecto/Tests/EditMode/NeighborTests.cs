using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Inventory;
using RescueRanch.Neighbors;
using RescueRanch.Saving;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Rosa, Ana y Tito: puntos, corazones, encargos de a uno, recompensas de a una y beneficios.
    public class NeighborTests
    {
        private List<NeighborData> _data;
        private EconomySettings _settings;
        private NeighborSystem _system;
        private readonly List<string> _events = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _data = NeighborData.CreateDefaults();
            _settings = new EconomySettings();
            _system = new NeighborSystem(_data, _settings);
            _events.Clear();
            _system.HeartsChanged += (n, h) => _events.Add($"{n} {h} corazones");
            _system.ErrandArrived += (n, e) => _events.Add($"{n} encargo {e.textKey}");
            _system.RewardArrived += (n, h) => _events.Add($"{n} recompensa {h}");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var d in _data) Object.DestroyImmediate(d);
        }

        // Puntos directos sin pasar días: conversaciones en días distintos.
        private void TalkDays(Neighbor n, int days)
        {
            for (var day = 1; day <= days; day++) _system.Talk(n, 1000 + day);
        }

        [Test]
        public void Defaults_MatchTheGddErrands()
        {
            Assert.AreEqual(3, _data.Count);
            Assert.IsTrue(_data.All(d => d.Errands.Count == 6));
            var rosa = _system.CurrentErrand(Neighbor.Rosa);
            Assert.AreEqual((ErrandKind.Deliver, Forage.Branch, 5), (rosa.kind, rosa.forage, rosa.amount), "5 ramas para el letrero");
            var ana = _system.CurrentErrand(Neighbor.Ana);
            Assert.AreEqual((ErrandKind.Deliver, Forage.Herb, 3), (ana.kind, ana.forage, ana.amount), "3 hierbas para el botiquín");
            var tito = _system.CurrentErrand(Neighbor.Tito);
            Assert.AreEqual((ErrandKind.Deliver, Forage.Berry, 4), (tito.kind, tito.forage, tito.amount), "4 bayas para la mermelada");
            Assert.AreEqual(Forage.Stone, _data[2].Errands[1].forage, "Tito: 4 piedras lisas");
            Assert.AreEqual(Forage.Stone, _data[0].Errands[4].forage, "Rosa: 4 piedras para el sendero");
        }

        [Test]
        public void Settings_MatchTheGddAndTheCsv()
        {
            Assert.AreEqual(1, _settings.talkPoints);
            Assert.AreEqual(3, _settings.errandPoints);
            CollectionAssert.AreEqual(new[] { 5, 12, 21, 32, 45 }, _settings.heartThresholds);
            var row = TestData.Read("economia.csv").Split('\n').Single(l => l.Contains("Descuento de Tito"));
            StringAssert.Contains($"{Mathf.RoundToInt(_settings.titoRationDiscount * 100)} %", row);
        }

        [Test]
        public void HeartsFor_Thresholds()
        {
            CollectionAssert.AreEqual(new[] { 0, 1, 1, 2, 3, 4, 5, 5 }, new[] { 4, 5, 11, 12, 21, 32, 45, 99 }.Select(_system.HeartsFor));
        }

        [Test]
        public void Talk_OncePerDay()
        {
            Assert.IsTrue(_system.Talk(Neighbor.Rosa, 1));
            Assert.IsFalse(_system.Talk(Neighbor.Rosa, 1));
            Assert.IsTrue(_system.Talk(Neighbor.Ana, 1), "Cada vecino por separado");
            Assert.IsTrue(_system.Talk(Neighbor.Rosa, 2));
            Assert.AreEqual(2, _system.Points(Neighbor.Rosa));
        }

        [Test]
        public void Deliver_TakesFromTheBackpack_NextErrandTomorrow()
        {
            var backpack = new Backpack();
            backpack.Add(Forage.Branch, 4);
            Assert.IsFalse(_system.TryDeliver(Neighbor.Rosa, backpack), "Faltan ramas");
            Assert.AreEqual(4, backpack.Count(Forage.Branch), "No saca nada si no alcanza");
            backpack.Add(Forage.Branch, 2);
            Assert.IsTrue(_system.TryDeliver(Neighbor.Rosa, backpack));
            Assert.AreEqual(1, backpack.Count(Forage.Branch));
            Assert.AreEqual(3, _system.Points(Neighbor.Rosa));
            Assert.IsFalse(_system.HasErrand(Neighbor.Rosa), "Un encargo a la vez");
            Assert.IsFalse(_system.CompleteTask(Neighbor.Rosa));
            _system.NewDay(5);
            Assert.IsTrue(_system.HasErrand(Neighbor.Rosa));
            Assert.AreEqual(ErrandKind.Task, _system.CurrentErrand(Neighbor.Rosa).kind, "El 2: sacar 3 basuras del arroyo");
            Assert.IsFalse(_system.TryDeliver(Neighbor.Rosa, backpack), "Un encargo de hacer algo no se entrega");
            Assert.IsTrue(_system.CompleteTask(Neighbor.Rosa));
            Assert.Contains("Rosa encargo vecino.rosa.encargo.2", _events);
        }

        [Test]
        public void Skip_NoPointsNoPunishment()
        {
            Assert.IsTrue(_system.Skip(Neighbor.Ana));
            Assert.AreEqual(0, _system.Points(Neighbor.Ana));
            Assert.IsFalse(_system.Skip(Neighbor.Ana));
            _system.NewDay(5);
            Assert.AreEqual("vecino.ana.encargo.2", _system.CurrentErrand(Neighbor.Ana).textKey);
        }

        [Test]
        public void AfterTheSixth_ErrandsRepeatAskingMore()
        {
            for (var i = 0; i < 6; i++)
            {
                _system.Skip(Neighbor.Tito);
                _system.NewDay(5);
            }

            var errand = _system.CurrentErrand(Neighbor.Tito);
            Assert.AreEqual("vecino.tito.encargo.1", errand.textKey);
            Assert.AreEqual(4 + _settings.errandRepeatExtra, errand.amount);
            for (var i = 0; i < 3; i++)
            {
                _system.Skip(Neighbor.Tito);
                _system.NewDay(5);
            }

            Assert.AreEqual(1, _system.CurrentErrand(Neighbor.Tito).amount, "Llevar el heno sigue siendo una vez");
        }

        [Test]
        public void Rewards_OnePerMorning_EvenIfHeartsCameTogether()
        {
            TalkDays(Neighbor.Rosa, 12);
            Assert.AreEqual(2, _system.Hearts(Neighbor.Rosa));
            _events.Clear();
            _system.NewDay(5);
            Assert.AreEqual(1, _system.RewardsDelivered(Neighbor.Rosa));
            _system.NewDay(5);
            _system.NewDay(5);
            Assert.AreEqual(2, _system.RewardsDelivered(Neighbor.Rosa), "Nunca más que los corazones");
            CollectionAssert.AreEqual(new[] { "Rosa recompensa 1", "Rosa recompensa 2" }, _events.Where(e => e.Contains("recompensa")));
        }

        [Test]
        public void NewDay_FourthReward_BringsTheExclusiveGiftOnce()
        {
            var gifts = new List<string>();
            _system.GiftArrived += (n, item) => gifts.Add($"{n} {item} {_system.RewardsDelivered(n)}");
            TalkDays(Neighbor.Ana, 45);
            for (var i = 0; i < 6; i++) _system.NewDay(5);
            CollectionAssert.AreEqual(new[] { "Ana FuenteParaAves 4" }, gifts);
        }

        [Test]
        public void Constructor_NeighborWithoutExclusiveItem_Throws()
        {
            var data = NeighborData.CreateDefaults();
            var serialized = new UnityEditor.SerializedObject(data[0]);
            serialized.FindProperty("_exclusiveItem").stringValue = "";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.Throws<System.ArgumentException>(() => new NeighborSystem(data, new EconomySettings()));
            foreach (var d in data) Object.DestroyImmediate(d);
        }

        [Test]
        public void FifthHeartReward_WaitsForItsParkLevel()
        {
            TalkDays(Neighbor.Tito, 45);
            TalkDays(Neighbor.Rosa, 45);
            TalkDays(Neighbor.Ana, 45);
            for (var i = 0; i < 6; i++) _system.NewDay(2);
            Assert.AreEqual(4, _system.RewardsDelivered(Neighbor.Tito), "Tito espera el nivel 3");
            Assert.AreEqual(4, _system.RewardsDelivered(Neighbor.Rosa), "Rosa espera la Reserva");
            Assert.AreEqual(5, _system.RewardsDelivered(Neighbor.Ana));
            _system.NewDay(3);
            Assert.AreEqual(5, _system.RewardsDelivered(Neighbor.Tito));
            Assert.AreEqual(4, _system.RewardsDelivered(Neighbor.Rosa));
            _system.NewDay(5);
            Assert.AreEqual(5, _system.RewardsDelivered(Neighbor.Rosa));
        }

        [Test]
        public void ClinicMultiplier_ShortensTheCure()
        {
            var settings = new AnimalSettings();
            var animal = new AnimalState { isSick = true };
            Assert.IsTrue(HealthRules.SendToClinic(animal, settings, 0.75f));
            Assert.AreEqual(settings.clinicCureDays * 0.75f, animal.recoveryDaysLeft, 1e-5f);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => HealthRules.SendToClinic(new AnimalState { isSick = true }, settings, 0f));
        }

        [Test]
        public void Save_ThroughTheSaveFile_AndOldSavesStartFromZero()
        {
            TalkDays(Neighbor.Ana, 6);
            _system.Skip(Neighbor.Tito);
            var data = SaveGame.Capture(new Wallet(0), new GameClock(), new ParkGrid(4, 4), new CleaningSystem(new AnimalSettings()), new List<AnimalState>(),
                TestData.Reserve(), new Backpack(), new ForageZone(Zone.Forest), new ForageZone(Zone.Jungle), TestData.Missions, _system, TestData.Employees, TestData.Gifts);
            var loaded = SaveGame.Restore(SaveGame.FromJson(SaveGame.ToJson(data)), _ => null, new AnimalSettings(), TestData.Levels);
            var other = new NeighborSystem(_data, _settings);
            Assert.AreEqual(0, other.Load(loaded.Neighbors));
            CollectionAssert.AreEqual(_system.ToArray(), other.ToArray());

            // Una partida de la versión 5 no trae vecinos.
            data.version = 5;
            data.neighbors = null;
            var json = SaveGame.ToJson(data);
            var old = SaveGame.Restore(SaveGame.FromJson(json), _ => null, new AnimalSettings(), TestData.Levels);
            Assert.AreEqual(0, other.Load(old.Neighbors));
            Assert.AreEqual(0, other.Points(Neighbor.Ana), "Sin vecinos guardados, la amistad empieza de cero");
        }

        [Test]
        public void Benefits_WithThreeHearts()
        {
            Assert.AreEqual(0f, _system.RationDiscount);
            Assert.AreEqual(1f, _system.ClinicDaysMultiplier);
            Assert.IsFalse(_system.ShowsRescueMarks);
            TalkDays(Neighbor.Tito, 21);
            TalkDays(Neighbor.Ana, 21);
            TalkDays(Neighbor.Rosa, 21);
            _system.NewDay(5);
            _system.NewDay(5);
            Assert.AreEqual(0f, _system.RationDiscount, "La recompensa del tercer corazón todavía no llega");
            _system.NewDay(5);
            Assert.AreEqual(0.2f, _system.RationDiscount, 1e-6f);
            Assert.AreEqual(0.75f, _system.ClinicDaysMultiplier, 1e-6f);
            Assert.IsTrue(_system.ShowsRescueMarks);
        }

        [Test]
        public void Rations_TitoDiscount()
        {
            var species = TestData.AllSpecies();
            try
            {
                var animals = Enumerable.Range(0, 10).Select(_ => new AnimalState { speciesId = "Ciervo" }).ToList();
                var full = DayIncome.Rations(animals, id => species[id], Season.Spring, new AnimalSettings(), _settings);
                Assert.AreEqual(Mathf.RoundToInt(full * 0.8f), DayIncome.Rations(animals, id => species[id], Season.Spring, new AnimalSettings(), _settings, 0, 0.2f));
                Assert.Throws<System.ArgumentOutOfRangeException>(() => DayIncome.Rations(animals, id => species[id], Season.Spring, new AnimalSettings(), _settings, 0, 2f));
            }
            finally
            {
                TestData.DestroySpecies(species);
            }
        }

        [Test]
        public void Save_RoundTripAndRepairs()
        {
            TalkDays(Neighbor.Tito, 15);
            _system.Skip(Neighbor.Ana);
            _system.NewDay(5);
            var saved = _system.ToArray();
            var other = new NeighborSystem(_data, _settings);
            Assert.AreEqual(0, other.Load(saved));
            CollectionAssert.AreEqual(saved, other.ToArray());
            Assert.AreEqual(0, other.Load(null), "Partida vieja: empieza de cero");
            Assert.AreEqual(0, other.Points(Neighbor.Tito));
            var broken = (int[])saved.Clone();
            broken[0] = -4;
            broken[14] = 99;
            Assert.AreEqual(2, other.Load(broken));
            Assert.AreEqual(0, other.Points(Neighbor.Rosa));
            Assert.AreEqual(other.Hearts(Neighbor.Tito), other.RewardsDelivered(Neighbor.Tito), "Recompensas, a lo más una por corazón");
        }

        [Test]
        public void TypicalPlayer_HeartsAtTheGddPace()
        {
            // GDD: con un encargo cada 2 días, 3 corazones cerca del día 9, 4 cerca del 13 y 5 cerca del 18.
            var species = TestData.AllSpecies();
            var catalog = CsvParser.ParseWithHeader(TestData.Read("catalogo.csv"))
                .Select(r => (CatalogCsv.ParseRow(r), CatalogCsv.ParseCategory(r["categoria"]))).ToList();
            try
            {
                var player = new TypicalPlayer(7, species, catalog);
                var dayFor = new Dictionary<int, int>();
                for (var day = 1; day <= 25; day++)
                {
                    player.PlayDay();
                    if (!dayFor.ContainsKey(player.TitoHearts)) dayFor[player.TitoHearts] = day;
                }

                Assert.AreEqual(9, dayFor[3], 1);
                Assert.AreEqual(13, dayFor[4], 1);
                Assert.AreEqual(18, dayFor[5], 1);
            }
            finally
            {
                TestData.DestroySpecies(species);
            }
        }
    }
}
