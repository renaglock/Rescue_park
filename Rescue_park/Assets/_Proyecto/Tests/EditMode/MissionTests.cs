using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Core;
using RescueRanch.Missions;
using RescueRanch.Saving;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Las 6 misiones como datos y el sistema que las abre y avanza sus pasos.
    public class MissionTests
    {
        private List<MissionData> _data;
        private MissionSystem _system;
        private readonly List<string> _events = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _data = MissionData.CreateDefaults();
            _system = new MissionSystem(_data);
            _events.Clear();
            _system.MissionOpened += m => _events.Add($"abre {m.Number}");
            _system.StepAdvanced += (m, step) => _events.Add($"paso {m.Number}.{step}");
            _system.MissionCompleted += m => _events.Add($"termina {m.Number}");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var mission in _data) Object.DestroyImmediate(mission);
        }

        // Cumple todos los pasos de la misión.
        private void Finish(int number)
        {
            while (_system.IsOpen(number)) Assert.IsTrue(_system.Advance(number));
        }

        [Test]
        public void Defaults_MatchTheGddTable()
        {
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5, 6 }, _data.Select(m => m.Number));
            CollectionAssert.AreEqual(new[] { 0, 300, 800, 600, 900, 1500 }, _data.Select(m => m.RewardCoins));
            CollectionAssert.AreEqual(new[] { "Conejo", "Tortuga", "PandaRojo", "Coati", "MonoCapuchino", "Okapi" }, _data.Select(m => m.SpeciesId));
            Assert.IsTrue(_data[2].OpensJungle, "La misión 3 abre el camino a la selva");
            Assert.AreEqual(5, _data[1].Steps[1].amount, "La tortuga: recoger 5 basuras");
            Assert.IsTrue(_data.All(m => m.Steps.Select(s => s.kind).SequenceEqual(new[] { MissionStepKind.Find, MissionStepKind.Free, MissionStepKind.Bring })));
            Assert.AreEqual(5, _data.Count(m => m.RescueType != RescueType.None), "5 misiones estrenan un tipo de rescate");
            Assert.AreEqual(5, _data.Select(m => m.RescueType).Where(t => t != RescueType.None).Distinct().Count(), "Cada tipo, una vez");
            Assert.AreEqual(RescueType.None, _data[3].RescueType, "La 4 estrena el mapa de la selva");
        }

        [Test]
        public void Defaults_IdsExistInTheCsvs()
        {
            var species = TestData.AllSpecies();
            try
            {
                foreach (var id in _data.Select(m => m.SpeciesId).Concat(_data.SelectMany(m => m.UnlockSpecies)))
                    Assert.IsTrue(species.ContainsKey(id), $"Especie {id}");
            }
            finally
            {
                TestData.DestroySpecies(species);
            }

            var items = CatalogCsv.Parse(TestData.Read("catalogo.csv")).Select(i => i.Id).ToList();
            foreach (var id in _data.SelectMany(m => m.GiftItems.Concat(m.UnlockItems))) CollectionAssert.Contains(items, id, $"Objeto {id}");
        }

        [Test]
        public void Refresh_OpensByLevelMissionAndJungleAnimals()
        {
            _system.Refresh(1, 0);
            Assert.IsTrue(_system.IsOpen(1));
            Assert.IsFalse(_system.IsOpen(2));
            _system.Refresh(2, 0);
            Assert.IsTrue(_system.IsOpen(2));
            _system.Refresh(4, 0);
            Assert.IsTrue(_system.IsOpen(3));
            Assert.IsFalse(_system.IsOpen(4), "La 4 espera a la 3");
            Finish(3);
            Assert.IsTrue(_system.IsOpen(4), "Al terminar la 3 se abre la 4");
            _system.Refresh(4, 3);
            Assert.IsTrue(_system.IsOpen(5));
            Assert.IsFalse(_system.IsOpen(6));
            _system.Refresh(4, 6);
            Assert.IsTrue(_system.IsOpen(6));
            Assert.AreEqual(1, _events.Count(e => e == "abre 2"), "Cada misión se abre una sola vez");
        }

        [Test]
        public void Advance_StepsWithAmounts_EventsInOrder()
        {
            _system.Refresh(2, 0);
            _events.Clear();
            Assert.IsTrue(_system.Advance(2));
            for (var i = 0; i < 4; i++) Assert.IsTrue(_system.Advance(2));
            Assert.AreEqual(1, _system.Step(2), "Faltaba una basura");
            Assert.AreEqual(4, _system.StepProgress(2));
            Assert.IsTrue(_system.Advance(2));
            Assert.IsTrue(_system.Advance(2));
            Assert.IsTrue(_system.IsCompleted(2));
            Assert.IsFalse(_system.Advance(2), "Terminada no avanza");
            Assert.IsFalse(_system.Advance(3), "Cerrada no avanza");
            CollectionAssert.AreEqual(new[] { "paso 2.1", "paso 2.2", "termina 2" }, _events);
        }

        [Test]
        public void Rewards_CoinsAndSpecies()
        {
            var wallet = new Wallet(0);
            var progress = new LevelProgress(TestData.Levels, 4);
            _system.MissionCompleted += m => MissionRewards.Apply(m, wallet, progress);
            _system.Refresh(4, 0);
            Assert.IsFalse(_system.IsItemUnlocked("AviarioMediano"));
            Assert.IsFalse(progress.IsSpeciesUnlocked("Tucan"));
            Assert.IsTrue(_system.IsItemUnlocked("RecintoPequeno"), "Lo que ninguna misión desbloquea siempre está");
            Finish(3);
            Finish(4);
            Assert.AreEqual(800 + 600, wallet.Coins);
            Assert.IsTrue(progress.IsSpeciesUnlocked("PandaRojo"));
            Assert.IsTrue(progress.IsSpeciesUnlocked("Tucan"));
            Assert.IsTrue(_system.IsItemUnlocked("AviarioMediano"));
            Assert.IsTrue(_system.IsItemUnlocked("PlataformaAlta"));
            Assert.IsFalse(_system.IsItemUnlocked("CharcoDeBarro"));
        }

        [Test]
        public void Save_RoundTripAndRepairs()
        {
            _system.Refresh(4, 0);
            Finish(1);
            _system.Advance(2);
            _system.Advance(2);
            _system.Advance(2);
            var saved = _system.ToArray();

            var other = new MissionSystem(_data);
            Assert.AreEqual(0, other.Load(saved));
            CollectionAssert.AreEqual(saved, other.ToArray());
            Assert.AreEqual(0, other.Load(System.Array.Empty<int>()), "Partida vieja: todo cerrado y se abre con Refresh");
            Assert.IsFalse(other.IsOpen(1));
            // Misión 1 con paso 9 (pasa a terminada), misión 2 cerrada con progreso 4 (se descarta) y misión 3 en el paso 1
            // con progreso 99 (el paso pide 3 ramas: queda en 2).
            Assert.AreEqual(3, other.Load(new[] { 9, 0, -1, 4, 1, 99 }));
            Assert.IsTrue(other.IsCompleted(1));
            Assert.AreEqual(MissionSystem.Closed, other.Step(2));
            Assert.AreEqual(2, other.StepProgress(3));
            Assert.AreEqual(MissionSystem.Closed, other.Step(4), "Lo que no estaba en la partida queda cerrado");
            Assert.AreEqual(2, other.Load(new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1 }), "Una misión de más y un valor suelto");
        }

        [Test]
        public void Advance_OpeningListenerAdvancesRightAway_StateIsConsistent()
        {
            // Un oyente que avanza la misión apenas se abre (reentrada desde Refresh).
            _system.MissionOpened += m => { if (m.Number == 4) _system.Advance(4); };
            _system.Refresh(4, 0);
            Finish(3);
            Assert.AreEqual(1, _system.Step(4));
            Assert.IsTrue(_system.IsCompleted(3));
        }

        [Test]
        public void Save_GoesIntoTheSaveFile()
        {
            _system.Refresh(2, 0);
            Finish(1);
            var settings = new RescueRanch.Animals.AnimalSettings();
            var data = SaveGame.Capture(new Wallet(0), new GameClock(), new ParkGrid(4, 4), new RescueRanch.Animals.CleaningSystem(settings),
                new List<RescueRanch.Animals.AnimalState>(), TestData.Reserve(), new RescueRanch.Inventory.Backpack(),
                new RescueRanch.Inventory.ForageZone(RescueRanch.Animals.Zone.Forest), new RescueRanch.Inventory.ForageZone(RescueRanch.Animals.Zone.Jungle), _system, TestData.Neighbors, TestData.Employees, TestData.Gifts);
            var loaded = SaveGame.Restore(SaveGame.FromJson(SaveGame.ToJson(data)), _ => null, settings, TestData.Levels);
            CollectionAssert.AreEqual(_system.ToArray(), loaded.Missions);
        }

        [Test]
        public void Constructor_RejectsGapsAndEmptyLists()
        {
            Assert.Throws<System.ArgumentException>(() => new MissionSystem(new List<MissionData>()));
            Assert.Throws<System.ArgumentException>(() => new MissionSystem(_data.Where(m => m.Number != 3)));
            Assert.Throws<System.ArgumentNullException>(() => new MissionSystem(null));
        }
    }
}
