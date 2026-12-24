using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Game;
using RescueRanch.Missions;
using RescueRanch.Neighbors;
using RescueRanch.Playtest;
using RescueRanch.Sanctuary;
using RescueRanch.Saving;
using RescueRanch.UI;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// La basura de los caminos, los sueldos de la Reserva y lo que muestran los visitantes, en una partida de verdad.
    public class ParkUpkeepTests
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

        private SanctuarySession Reserve(bool withBins = true)
        {
            var data = SampleParkData.Build(_content);
            if (!withBins) data.placements.RemoveAll(p => p.itemId == ParkServices.BinItem);
            return SanctuarySession.Load(_content, data);
        }

        private static void SleepUntilTomorrow(SanctuarySession session)
        {
            session.Tick(session.Clock.SecondsUntil(20f));
            Assert.AreEqual(SleepResult.Slept, session.TrySleep());
        }

        private static ParkGrid GridWithAPath(int length)
        {
            var grid = new ParkGrid(12, 8);
            for (var x = 0; x < length; x++) grid.Place(ParkGridTests.Path, x, 0, 0);
            return grid;
        }

        [Test]
        public void Drop_OnePerPathCell_NeverAtTheEntranceNorOffThePath()
        {
            var litter = new LitterSystem(GridWithAPath(5));
            var changes = 0;
            litter.Changed += () => changes++;
            litter.Drop(0, new System.Random(1));
            Assert.AreEqual(0, changes);
            litter.Drop(99, new System.Random(1));
            CollectionAssert.AreEquivalent(Enumerable.Range(1, 4).Select(x => new Vector2Int(x, 0)), litter.Pieces);
            litter.Drop(3, new System.Random(1));
            Assert.AreEqual((4, 1), (litter.Count, changes), "Sin casillas limpias no cae más");
        }

        [Test]
        public void PickUp_TheNearestOne()
        {
            var litter = new LitterSystem(GridWithAPath(5));
            Assert.IsNull(litter.Nearest(Vector2.zero, out var none));
            Assert.AreEqual(float.PositiveInfinity, none);
            litter.Drop(4, new System.Random(1));
            Assert.AreEqual(new Vector2Int(3, 0), litter.Nearest(new Vector2(3.6f, 0.5f), out var distance));
            Assert.AreEqual(0.1f, distance, 0.001f);
            Assert.IsTrue(litter.PickUp(new Vector2Int(3, 0)));
            Assert.IsFalse(litter.PickUp(new Vector2Int(3, 0)));
            Assert.AreEqual(3, litter.Count);
        }

        [Test]
        public void ParkChanged_RemovingThePathDoesNotClean_BuildingOnTopDoes()
        {
            var grid = GridWithAPath(5);
            var litter = new LitterSystem(grid);
            litter.Drop(4, new System.Random(1));
            grid.Remove(grid.GetPlacementAt(4, 0).Id);
            litter.ParkChanged();
            Assert.AreEqual(4, litter.Count);
            var enclosure = grid.Place(ParkGridTests.SmallEnclosure, 4, 0, 0);
            litter.ParkChanged();
            Assert.AreEqual(3, litter.Count);
            grid.Remove(enclosure.Id);
            litter.ParkChanged();
            Assert.AreEqual(4, litter.Count, "Quitar lo de encima la destapa");
        }

        [Test]
        public void Undo_GivesBackTheLitterToo()
        {
            var session = Reserve(false);
            SleepUntilTomorrow(session);
            session.CloseSummary();
            var bridge = session.Grid.Placements.First(p => p.Item.Id == "PuenteDeMadera");
            session.Litter.Drop(1000, new System.Random(1));
            var on = session.Litter.Pieces.First(c => session.Grid.GetPlacementAt(c.x, c.y)?.Id == bridge.Id || (c.x == bridge.X && c.y == bridge.Y));
            var path = session.Litter.Pieces.First(c => c.y == 26 && c.x > 10);
            var (pieces, attractiveness) = (session.Litter.Count, session.Today.Attractiveness);
            Assert.AreEqual(EditError.None, session.Editor.RemoveAt(on.x, on.y));
            Assert.AreEqual(EditError.None, session.Editor.RemoveAt(path.x, path.y));
            Assert.AreEqual(EditError.None, session.Editor.Place(_content.Item("Flores"), path.x, path.y));
            CollectionAssert.DoesNotContain(session.Litter.Pieces, on);
            CollectionAssert.DoesNotContain(session.Litter.Pieces, path);
            for (var i = 0; i < 3; i++) Assert.IsTrue(session.Editor.Undo());
            CollectionAssert.IsSubsetOf(new[] { on, path }, session.Litter.Pieces);
            Assert.AreEqual((pieces, attractiveness), (session.Litter.Count, session.Today.Attractiveness));
        }

        [Test]
        public void Summary_CountsAlsoTheLitterFromTheDayBefore()
        {
            var session = Reserve(false);
            SleepUntilTomorrow(session);
            session.CloseSummary();
            var first = session.Litter.Count;
            SleepUntilTomorrow(session);
            Assert.Greater(session.Litter.Count, first);
            CollectionAssert.Contains(SummaryModel.From(session.LastDay, session).Events, ("evento_basura", (object)session.Litter.Count));
        }

        [Test]
        public void Janitors_WithTimeToSpare_AlsoPickUpTheOldLitter()
        {
            var session = Reserve();
            session.Wallet.Add(50000);
            for (var i = 0; i < 3; i++) session.Employees.Hire(Staff.Janitor, session.Level);
            SleepUntilTomorrow(session);
            session.CloseSummary();
            session.Litter.Drop(30, new System.Random(1));
            SleepUntilTomorrow(session);
            Assert.AreEqual(0, session.Litter.Count);
        }

        [Test]
        public void Load_KeepsOnlyCellsWhereLitterCanLie()
        {
            var litter = new LitterSystem(GridWithAPath(5));
            Assert.AreEqual(0, litter.Load(null));
            Assert.AreEqual(0, litter.Load(new[] { 1, 0, 2, 0 }));
            CollectionAssert.AreEqual(new[] { 1, 0, 2, 0 }, litter.ToArray());
            Assert.AreEqual(5, litter.Load(new[] { 1, 0, 1, 0, -3, 40, 7 }), "Repetida, fuera de la grilla y una suelta");
            Assert.AreEqual(1, litter.Count);
        }

        [Test]
        public void Night_WithoutBins_LeavesLitterThatLowersTheParkUntilPickedUp()
        {
            var session = Reserve(false);
            SleepUntilTomorrow(session);
            Assert.Greater(session.Litter.Count, 0);
            Assert.AreEqual((session.LastDay.LitterDropped, session.LastDay.LitterDropped), (session.LastDay.LitterOnGround, session.Litter.Count));
            Assert.AreEqual(VisitorNeed.Litter, session.LastDay.MissingNeed);
            CollectionAssert.Contains(SummaryModel.From(session.LastDay, session).Events, ("evento_basura", (object)session.Litter.Count));

            var loaded = SanctuarySession.Load(_content, JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(session.Capture())));
            Assert.IsEmpty(loaded.Repairs, string.Join("\n", loaded.Repairs));
            CollectionAssert.AreEqual(session.Litter.Pieces, loaded.Litter.Pieces);

            var (before, count) = (session.Today.Attractiveness, session.Litter.Count);
            session.Litter.PickUp(session.Litter.Pieces[0]);
            Assert.AreEqual(before + _content.Economy.litterAttractivenessPenalty, session.Today.Attractiveness, 0.01f, "Se nota al tiro");
            Assert.AreEqual(count - 1, session.Litter.Count);
        }

        [Test]
        public void Staff_IsPaidEveryNightAndWorksTheNextDay()
        {
            var session = Reserve(false);
            session.Wallet.Add(5000);
            foreach (Staff kind in System.Enum.GetValues(typeof(Staff))) Assert.IsTrue(session.Employees.Hire(kind, session.Level));
            var copitos = session.Animals[0].enclosureId;
            session.Cleaning.SetPoops(copitos, 2);
            session.Animals[0].food = 5f;
            SleepUntilTomorrow(session);
            Assert.AreEqual(350, session.LastDay.WagesPaid);
            Assert.AreEqual(session.Wallet.Coins, session.LastDay.CoinsAtEnd);
            var summary = SummaryModel.From(session.LastDay, session);
            Assert.AreEqual(-350, summary.Expenses.Single(r => r.Key == "gasto_sueldos").Amount);
            Assert.AreEqual(summary.Income.Sum(r => r.Amount) + summary.Expenses.Sum(r => r.Amount), summary.Total);
            Assert.AreEqual(0, session.Cleaning.PoopsIn(copitos), "El limpiador pasó en la mañana");
            Assert.Greater(session.Animals[0].food, 70f, "Y el cuidador");

            // La noche siguiente el conserje ya trabajó: queda menos de lo que cayó.
            var first = session.Litter.Count;
            foreach (var piece in session.Litter.Pieces.ToList()) session.Litter.PickUp(piece);
            session.CloseSummary();
            SleepUntilTomorrow(session);
            Assert.Less(session.Litter.Count, first);
        }

        [Test]
        public void Staff_WithoutCoins_DoesNotComeAndTheSummarySaysSo()
        {
            var session = Reserve();
            for (var i = 0; i < _content.Economy.maxEmployeesPerKind; i++)
                foreach (Staff kind in System.Enum.GetValues(typeof(Staff))) session.Employees.Hire(kind, session.Level);
            session.Wallet.TrySpend(session.Wallet.Coins);
            _content.Economy.keeperWage = 1000000;
            SleepUntilTomorrow(session);
            Assert.AreEqual(0, session.LastDay.WagesPaid);
            Assert.IsFalse(session.Employees.PresentToday);
            Assert.IsTrue(SummaryModel.From(session.LastDay, session).Events.Any(e => e.key == "evento_sin_sueldos"));
        }

        [Test]
        public void Visitors_ShowAsManyComplaintsAsTheSummaryCounts()
        {
            var session = Reserve(false);
            SleepUntilTomorrow(session);
            session.CloseSummary();
            var seen = new Dictionary<Visitor, VisitorFeeling>();
            while (session.Clock.Hour < 20)
            {
                session.Tick(GameClock.SecondsPerHour / 10f);
                foreach (var visitor in session.Crowd.Visitors)
                    if (visitor.IsLooking) seen[visitor] = session.FeelingOf(visitor);
            }

            Assert.Greater(seen.Count, 50);
            var unhappy = seen.Values.Count(f => f == VisitorFeeling.MissesBins) / (float)seen.Count;
            Assert.AreEqual(1f - session.Today.Satisfaction, unhappy, 0.05f);
            CollectionAssert.Contains(seen.Values, VisitorFeeling.LikesAnimals);
        }

        [TestCase(VisitorNeed.Rest, false, VisitorFeeling.MissesSeats)]
        [TestCase(VisitorNeed.Toilet, false, VisitorFeeling.MissesToilet)]
        [TestCase(VisitorNeed.Food, true, VisitorFeeling.MissesFood)]
        [TestCase(VisitorNeed.Litter, true, VisitorFeeling.MissesBins)]
        [TestCase(VisitorNeed.None, true, VisitorFeeling.MissesHappyAnimals)]
        [TestCase(VisitorNeed.None, false, VisitorFeeling.LikesShop)]
        public void Feeling_TellsWhatWasMissing(VisitorNeed missing, bool sadAnimals, VisitorFeeling expected)
        {
            var today = new DaySummary { Satisfaction = 0.6f, MissingNeed = missing };
            var shop = _content.Item(ParkServices.ShopItem);
            Assert.AreEqual(expected, VisitorFeelings.Of(0.6f, today, sadAnimals, shop));
            Assert.AreEqual(VisitorFeeling.LikesShop, VisitorFeelings.Of(0.59f, today, sadAnimals, shop), "El contento no reclama");
        }
    }
}
