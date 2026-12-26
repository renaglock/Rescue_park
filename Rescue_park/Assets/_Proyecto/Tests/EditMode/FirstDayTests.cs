using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Game;
using RescueRanch.Missions;
using RescueRanch.Neighbors;
using RescueRanch.Sanctuary;
using RescueRanch.View;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// El primer día guiado por Rosa: los pasos en orden, lo que dice en cada uno, y el parque que abre con el primer animal.
    public class FirstDayTests
    {
        private Dictionary<string, SpeciesData> _species;
        private List<MissionData> _missions;
        private List<NeighborData> _neighbors;
        private GameContent _content;
        private SanctuarySession _session;

        [SetUp]
        public void SetUp()
        {
            _species = TestData.AllSpecies();
            _missions = MissionData.CreateDefaults();
            _neighbors = NeighborData.CreateDefaults();
            _content = new GameContent(CatalogCsv.Parse(TestData.Read("catalogo.csv")), _species.Values, new AnimalSettings(), new EconomySettings(), TestData.Levels, _missions, _neighbors);
            _session = SanctuarySession.NewGame(_content, new NewGameOptions { RescueFirstAnimal = true });
        }

        [TearDown]
        public void TearDown()
        {
            TestData.DestroySpecies(_species);
            foreach (var mission in _missions) Object.DestroyImmediate(mission);
            foreach (var neighbor in _neighbors) Object.DestroyImmediate(neighbor);
        }

        private void Rescue()
        {
            var site = _session.Rescues.In(Zone.Forest).Single(s => s.mission == FirstDay.Mission);
            Assert.AreEqual(RescueWork.Freed, _session.Rescues.Work(site));
        }

        private void CareForAll()
        {
            for (var i = 0; i < 20 && _session.FirstDay.Needs() != null; i++) _session.Care.Give(_session.FirstDay.Needs(), 40f);
        }

        private void RemovePen()
        {
            var pen = _session.Grid.Placements.Single(p => p.Item.Kind == ItemKind.Enclosure);
            foreach (var item in _session.Grid.ItemsInEnclosure(pen.Id).ToList()) Assert.AreEqual(EditError.None, _session.Editor.Remove(item.Id));
            Assert.AreEqual(EditError.None, _session.Editor.Remove(pen.Id));
        }

        private string Next()
        {
            _session.FirstDay.Refresh();
            return _session.FirstDay.TakeStory();
        }

        [Test]
        public void TheDay_GoesStepByStepAndRosaTellsEachOneOnce()
        {
            var day = _session.FirstDay;
            Assert.AreEqual(FirstDayStep.Rescue, day.Refresh());
            Assert.IsNull(day.TakeStory(), "La llegada la cuenta la carta de la misión");
            Assert.AreEqual("letter", day.LastStory);

            Rescue();
            Assert.AreEqual(FirstDayStep.Return, day.Refresh());
            Assert.IsTrue(_session.Rescues.House());
            Assert.AreEqual(FirstDayStep.Care, day.Refresh(), "Copito llega con hambre y sed");
            Assert.AreEqual("home", day.LastStory);

            CareForAll();
            Assert.AreEqual(FirstDayStep.Visitors, day.Refresh());
            Assert.AreEqual("cared", day.TakeStory());
            Assert.IsNull(day.TakeStory());

            for (var i = 0; i < 200 && day.Refresh() == FirstDayStep.Visitors; i++) _session.Tick(10);
            Assert.AreEqual(FirstDayStep.Build, day.Step);
            Assert.AreEqual("visitors", day.TakeStory());
            Assert.AreEqual("visitors", day.LastStory);

            _session.Animals[0].food = 10f;
            Assert.AreEqual(FirstDayStep.Build, day.Refresh(), "Lo que ya aprendió no vuelve atrás");
            Assert.AreEqual(EditError.None, _session.Editor.Place(_content.Item("Arbol"), 10, 3));
            Assert.AreEqual(FirstDayStep.Free, day.Refresh());
            Assert.IsNull(day.TakeStory());

            _session.Tick(_session.Clock.SecondsUntil(_content.Economy.sleepFromHour));
            Assert.AreEqual(FirstDayStep.Sleep, day.Refresh());
            Assert.AreEqual("night", day.TakeStory());
            Assert.AreEqual(SleepResult.Slept, _session.TrySleep());
            Assert.AreEqual(FirstDayStep.None, day.Refresh(), "La guía es solo del primer día");
            Assert.IsNull(day.TakeStory());
        }

        [Test]
        public void RemovingThePenBeforeHousing_RosaAsksForAnother()
        {
            var day = _session.FirstDay;
            Rescue();
            Assert.AreEqual(FirstDayStep.Return, day.Refresh());
            RemovePen();
            Assert.AreEqual(FirstDayStep.NeedsPen, day.Refresh());
            Assert.AreEqual("no_pen", day.TakeStory());
            Assert.IsNull(day.TakeStory(), "Lo dice una vez");
            Assert.AreEqual("no_pen", day.LastStory, "Y lo repite si le hablan");
            Assert.IsFalse(_session.Rescues.House());

            Assert.AreEqual(EditError.None, _session.Editor.Place(_content.Item("RecintoPequeno"), 10, 5));
            Assert.AreEqual(FirstDayStep.Return, day.Refresh());
            Assert.IsNull(day.TakeStory());
            Assert.IsTrue(_session.Rescues.House());
            Assert.AreEqual(FirstDayStep.Care, day.Refresh());
            Assert.AreEqual("home", day.LastStory);
        }

        [Test]
        public void LoadingAfterRemovingThePen_DoesNotTellItAgainNorForgetWhatWasBuilt()
        {
            Rescue();
            RemovePen();
            Assert.AreEqual("no_pen", Next());
            var loaded = SanctuarySession.Load(_content, _session.Capture());
            Assert.AreEqual(FirstDayStep.NeedsPen, loaded.FirstDay.Refresh());
            Assert.IsNull(loaded.FirstDay.TakeStory());

            Assert.AreEqual(EditError.None, _session.Editor.Place(_content.Item("RecintoPequeno"), 10, 5));
            Assert.IsTrue(_session.Rescues.House());
            CareForAll();
            for (var i = 0; i < 200 && _session.FirstDay.Refresh() == FirstDayStep.Visitors; i++) _session.Tick(10);
            Assert.AreEqual(FirstDayStep.Free, _session.FirstDay.Step);
            Assert.AreEqual(FirstDayStep.Free, SanctuarySession.Load(_content, _session.Capture()).FirstDay.Refresh());
        }

        [Test]
        public void AnotherAnimalInTheBox_IsNotGuided()
        {
            Rescue();
            Assert.IsTrue(_session.Rescues.House());
            _session.Tick(_session.Clock.SecondsUntil(_content.Economy.sleepFromHour));
            Assert.AreEqual(SleepResult.Slept, _session.TrySleep());
            _session.CloseSummary();
            var site = _session.Rescues.In(Zone.Forest).First(s => s.mission == 0);
            while (_session.Rescues.Work(site) != RescueWork.Freed) { }
            Assert.AreEqual(_session.Animals[1], _session.Rescues.Boxed);
            Assert.AreEqual(FirstDayStep.Care, _session.FirstDay.Refresh(), "Copito sigue esperando que lo cuiden");
            Assert.AreEqual(_session.Animals[0], _session.FirstDay.Needs());
        }

        [Test]
        public void Stories_ComeInOrderEvenIfTheStepsWereSkipped()
        {
            Rescue();
            _session.Rescues.House();
            CareForAll();
            _session.FirstDay.Refresh();
            _session.Tick(_session.Clock.SecondsUntil(_content.Economy.sleepFromHour));
            CollectionAssert.AreEqual(new[] { "cared", "visitors", "night", null }, new[] { Next(), Next(), Next(), Next() });
        }

        [Test]
        public void AtNightWithoutCaring_RosaDoesNotPraiseIt()
        {
            Rescue();
            _session.Rescues.House();
            _session.Tick(_session.Clock.SecondsUntil(_content.Economy.sleepFromHour));
            Assert.AreEqual("night", Next());
            Assert.IsNull(Next());
        }

        [Test]
        public void Loading_DoesNotTellAgainWhatHappened()
        {
            Rescue();
            _session.Rescues.House();
            CareForAll();
            for (var i = 0; i < 200 && _session.FirstDay.Refresh() == FirstDayStep.Visitors; i++) _session.Tick(10);
            Assert.AreEqual(EditError.None, _session.Editor.Place(_content.Item("Arbol"), 10, 3));
            _session.Animals[0].water = 5f;
            var loaded = SanctuarySession.Load(_content, _session.Capture());
            Assert.AreEqual(FirstDayStep.Free, loaded.FirstDay.Refresh(), "Sigue donde iba");
            Assert.IsNull(loaded.FirstDay.TakeStory());
        }

        [Test]
        public void SleepingBeforeTheRescue_TheGuideWaitsForThePlayer()
        {
            _session.Tick(_session.Clock.SecondsUntil(_content.Economy.sleepFromHour));
            Assert.AreEqual(SleepResult.Slept, _session.TrySleep());
            _session.CloseSummary();
            Assert.AreEqual(2, _session.Clock.Day);
            Assert.AreEqual(FirstDayStep.Rescue, _session.FirstDay.Refresh());
            Rescue();
            Assert.IsTrue(_session.Rescues.House());
            Assert.AreEqual(FirstDayStep.Care, _session.FirstDay.Refresh());
            CareForAll();
            Assert.AreEqual("cared", Next());
            for (var i = 0; i < 200 && _session.FirstDay.Refresh() == FirstDayStep.Visitors; i++) _session.Tick(10);
            Assert.AreEqual("visitors", Next(), "Ahí explica cómo se gana plata");
            Assert.AreEqual(FirstDayStep.None, _session.FirstDay.Refresh());
        }

        [Test]
        public void OldGames_HaveNoGuide()
        {
            Rescue();
            _session.Rescues.House();
            _session.Tick(_session.Clock.SecondsUntil(0f) + 60);
            var loaded = SanctuarySession.Load(_content, _session.Capture());
            Assert.AreEqual(FirstDayStep.None, loaded.FirstDay.Step);
        }

        [Test]
        public void ArrivingInTheAfternoon_TheVisitorsComeAfterwards()
        {
            _session.Tick(_session.Clock.SecondsUntil(16f));
            Rescue();
            _session.Rescues.House();
            _session.Tick(1);
            Assert.AreEqual(0, _session.Crowd.EnteredToday, "Nadie vino antes de que hubiera algo que ver");
            CareForAll();
            var seen = 0;
            for (var i = 0; i < 300 && _session.Clock.Hour < 21; i++)
            {
                _session.Tick(1);
                seen = System.Math.Max(seen, _session.Crowd.Visitors.Count);
            }

            Assert.AreEqual(_session.Crowd.ExpectedToday, _session.Crowd.EnteredToday);
            Assert.Greater(seen, 0, "Y se ven en el parque");
        }

        [Test]
        public void WithoutAnyoneHoused_NobodyPays()
        {
            Rescue();
            _session.Tick(_session.Clock.SecondsUntil(0f));
            Assert.AreEqual(0, _session.LastDay.TicketIncome, "Copito pasó el día en la caja");
            _session.Tick(_session.Clock.SecondsUntil(22f));
            _session.Rescues.House();
            _session.Tick(_session.Clock.SecondsUntil(0f));
            Assert.AreEqual(0, _session.LastDay.TicketIncome, "Llegó con el parque ya cerrado");
        }

        [Test]
        public void ThePark_OpensWhenTheFirstAnimalArrives()
        {
            _session.Tick(75);
            Assert.AreEqual(0, _session.Today.Visitors, "Sin animales no viene nadie");
            Assert.AreEqual(0, _session.Crowd.ExpectedToday);
            Rescue();
            Assert.AreEqual(0, _session.Crowd.ExpectedToday, "Todavía está en la caja");
            _session.Rescues.House();
            Assert.Greater(_session.Crowd.ExpectedToday, 0);
            Assert.AreEqual(_session.Crowd.ExpectedToday, _session.Today.Visitors);
            var coins = _session.Wallet.Coins;
            _session.Tick(_session.Clock.SecondsUntil(0f));
            Assert.AreEqual(1, _session.LastDay.Day);
            Assert.Greater(_session.LastDay.TicketIncome, 0);
            Assert.AreNotEqual(coins, _session.Wallet.Coins);
        }

        [Test]
        public void WithoutAnimals_TheDayClosesWithoutVisitors()
        {
            _session.Tick(_session.Clock.SecondsUntil(0f));
            Assert.AreEqual(0, _session.LastDay.Visitors);
            Assert.AreEqual(0, _session.LastDay.TicketIncome);
        }

        [TestCase(5f, 5f, 5f, 6.5f, 0)]
        [TestCase(30f, 5f, 18.5f, 5f, 1)]
        [TestCase(-9f, 5f, 1.5f, 5f, 3)]
        [TestCase(5f, 40f, 5f, 7.5f, 2)]
        [TestCase(5f, -9f, 5f, 1.5f, 0)]
        public void Arrow_StaysOnScreenAndPointsTheWay(float x, float y, float atX, float atY, int turns)
        {
            var at = GuideArrow.Place(new Rect(0f, 0f, 20f, 10f), new Vector2(x, y), out var quarters);
            Assert.AreEqual(new Vector2(atX, atY), at);
            Assert.AreEqual(turns, quarters);
        }
    }
}
