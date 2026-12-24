using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Game;
using RescueRanch.Missions;
using RescueRanch.Neighbors;
using RescueRanch.Sanctuary;
using RescueRanch.Saving;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Los rescates de afuera: las misiones del bosque, los del día, la caja de transporte y su guardado.
    public class FieldRescuesTests
    {
        private Dictionary<string, SpeciesData> _species;
        private List<MissionData> _missions;
        private List<NeighborData> _neighbors;
        private GameContent _content;

        [SetUp]
        public void SetUp()
        {
            _species = TestData.AllSpecies();
            _missions = MissionData.CreateDefaults();
            _neighbors = NeighborData.CreateDefaults();
            _content = new GameContent(CatalogCsv.Parse(TestData.Read("catalogo.csv")), _species.Values, new AnimalSettings(), new EconomySettings(),
                TestData.Levels, _missions, _neighbors);
        }

        [TearDown]
        public void TearDown()
        {
            TestData.DestroySpecies(_species);
            foreach (var mission in _missions) Object.DestroyImmediate(mission);
            foreach (var neighbor in _neighbors) Object.DestroyImmediate(neighbor);
        }

        private SanctuarySession NewGame() => SanctuarySession.NewGame(_content, new NewGameOptions { RescueFirstAnimal = true });

        // Una partida en ese nivel y ese día, con la misión 1 hecha y Copito en su recinto.
        private SanctuarySession At(int level, int day)
        {
            var data = SanctuarySession.NewGame(_content, new NewGameOptions()).Capture();
            (data.level, data.day, data.rescueDay) = (level, day, 0);
            return SanctuarySession.Load(_content, data);
        }

        private static RescueWork Free(SanctuarySession session, RescueSite site)
        {
            var result = RescueWork.Progress;
            for (var i = site.Left; i > 0; i--) result = session.Rescues.Work(site);
            return result;
        }

        [Test]
        public void NewGame_CopitoIsRescuedInTheForestAndGetsHisEnclosure()
        {
            var session = NewGame();
            Assert.IsEmpty(session.Animals);
            Assert.AreEqual(1, session.Rescues.TakeLetter().Number);
            Assert.IsNull(session.Rescues.TakeLetter(), "La carta se lee una vez");
            var site = session.Rescues.In(Zone.Forest).Single();
            Assert.IsTrue(session.Rescues.Find(site));
            Assert.IsFalse(session.Rescues.Find(site));
            Assert.AreEqual(1, session.Missions.Step(1));
            Assert.AreEqual(RescueWork.Freed, session.Rescues.Work(site));
            Assert.AreEqual("Copito", session.Rescues.Boxed.name);
            Assert.IsEmpty(session.Rescues.In(Zone.Forest));

            Assert.IsTrue(session.Rescues.House());
            Assert.IsNull(session.Rescues.Boxed);
            Assert.AreEqual(1, session.Animals.Single().enclosureId);
            Assert.IsTrue(session.Missions.IsCompleted(1));
        }

        [Test]
        public void Mission2_FiveLitter_WaitsInTheBoxUntilThereIsAnEnclosure()
        {
            var session = At(2, 5);
            var coins = session.Wallet.Coins;
            var site = session.Rescues.In(Zone.Forest).Single(s => s.mission == 2);
            Assert.AreEqual(5, site.goal);
            Assert.AreEqual(RescueWork.Freed, Free(session, site));
            Assert.IsFalse(session.Rescues.House(), "El recinto de Copito es de conejos");
            Assert.AreEqual("Placa", session.Rescues.Boxed.name);

            var other = session.Rescues.In(Zone.Forest).First();
            Assert.AreEqual(RescueWork.BoxFull, session.Rescues.Work(other), "La caja lleva uno");
            Assert.AreEqual(0, other.progress);

            var loaded = SanctuarySession.Load(_content, SaveGame.FromJson(SaveGame.ToJson(session.Capture())));
            Assert.AreEqual("Placa", loaded.Rescues.Boxed.name, "Sigue en la caja al cargar");
            Assert.AreEqual(EditError.None, loaded.Editor.Place(_content.Item("RecintoPequeno"), 8, 6));
            var before = loaded.Wallet.Coins;
            Assert.IsTrue(loaded.Rescues.House());
            Assert.IsTrue(loaded.Missions.IsCompleted(2));
            Assert.AreEqual(before + 300, loaded.Wallet.Coins);
            Assert.AreEqual(coins, session.Wallet.Coins, "El premio llega al traerla, no antes");
        }

        [Test]
        public void Mission2_HalfDone_KeepsItsProgressAfterLoading()
        {
            var session = At(2, 5);
            var site = session.Rescues.In(Zone.Forest).Single(s => s.mission == 2);
            for (var i = 0; i < 3; i++) session.Rescues.Work(site);
            var loaded = SanctuarySession.Load(_content, session.Capture());
            Assert.AreEqual(2, loaded.Rescues.In(Zone.Forest).Single(s => s.mission == 2).Left);
        }

        [Test]
        public void Mission3_HalfDone_KeepsItsProgressAfterLoading()
        {
            var session = At(4, 9);
            var site = session.Rescues.In(Zone.Forest).Single(s => s.mission == 3);
            session.Rescues.Work(site);
            session.Rescues.Work(site);
            Assert.IsFalse(session.Rescues.PassageOpen(Zone.Forest));
            var loaded = SanctuarySession.Load(_content, session.Capture());
            site = loaded.Rescues.In(Zone.Forest).Single(s => s.mission == 3);
            Assert.AreEqual(1, site.Left);
            Assert.AreEqual(RescueWork.Freed, loaded.Rescues.Work(site));
            Assert.IsTrue(loaded.Rescues.PassageOpen(Zone.Forest));
        }

        [Test]
        public void Daily_BeforeTheFirstMission_ThereAreNone()
        {
            var session = NewGame();
            session.Tick(GameClock.SecondsPerDay);
            Assert.AreEqual(1, session.Rescues.In(Zone.Forest).Single().mission, "Solo Copito");
        }

        [Test]
        public void Load_OldSaveWithoutMissions_DoesNotRescueCopitoTwice()
        {
            var data = At(1, 5).Capture();
            data.missions = null;
            Assert.IsTrue(SanctuarySession.Load(_content, data).Missions.IsCompleted(1));
        }

        [Test]
        public void Daily_AreTheSameAfterLoading_AndNewTheNextDay()
        {
            var session = At(1, 5);
            var daily = session.Rescues.In(Zone.Forest).ToList();
            Assert.IsNotEmpty(daily);
            Assert.AreEqual("Erizo", daily[0].speciesId, "Primero la especie que falta");
            Free(session, daily[0]);
            var loaded = SanctuarySession.Load(_content, SaveGame.FromJson(SaveGame.ToJson(session.Capture())));
            Assert.AreEqual(daily.Count - 1, loaded.Rescues.In(Zone.Forest).Count(), "El rescatado no vuelve a aparecer");

            var changes = 0;
            loaded.Rescues.Changed += () => changes++;
            loaded.Tick(GameClock.SecondsPerDay);
            Assert.AreEqual(1, changes);
            Assert.IsNotEmpty(loaded.Rescues.In(Zone.Forest));
        }

        [Test]
        public void Daily_OnlyUseTheTypesTheMissionsAlreadyShowed()
        {
            for (var day = 2; day < 40; day++)
                foreach (var site in At(1, day).Rescues.In(Zone.Forest))
                    Assert.AreEqual(RescueType.NetOrFence, site.type, $"Día {day}: solo la misión 1 está hecha");
        }

        [Test]
        public void Load_BrokenRescues_AreDropped()
        {
            var data = At(1, 5).Capture();
            data.rescues = new List<RescueSite>
            {
                null, new RescueSite { speciesId = "Dragon", type = RescueType.Litter }, new RescueSite { speciesId = "Erizo", type = RescueType.Litter, goal = 900 },
                new RescueSite { speciesId = "Erizo", type = RescueType.Litter, goal = 3, progress = 3 }, new RescueSite { speciesId = "Erizo", type = (RescueType)77 }
            };
            Assert.IsEmpty(SanctuarySession.Load(_content, data).Rescues.In(Zone.Forest));
        }
    }
}
