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
using RescueRanch.UI;
using UnityEngine;

namespace RescueRanch.Tests
{
    public class UiModelTests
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

        [TestCase(0, "0")]
        [TestCase(999, "999")]
        [TestCase(1250, "1.250")]
        [TestCase(1000000, "1.000.000")]
        [TestCase(-34, "\u221234")]
        public void Thousands_UsesDotsAndTheTypographicMinus(long value, string expected) => Assert.AreEqual(expected, TextFormat.Thousands(value));

        [Test]
        public void Signed_ShowsThePlus()
        {
            Assert.AreEqual("+430", TextFormat.Signed(430));
            Assert.AreEqual("\u22121.740", TextFormat.Signed(-1740));
        }

        [Test]
        public void Clock_IsHoursAndMinutes() => Assert.AreEqual("08:40", TextFormat.Clock(8 * GameClock.SecondsPerHour + 40 * GameClock.SecondsPerHour / 60));

        [Test]
        public void CountUp_GoesFromZeroToTheTargetWithoutGoingBack()
        {
            Assert.AreEqual(0, SummaryModel.CountUp(430, 0f, 1f));
            Assert.AreEqual(430, SummaryModel.CountUp(430, 1f, 1f));
            var last = 0;
            for (var t = 0f; t <= 1f; t += 0.05f)
            {
                var value = SummaryModel.CountUp(430, t, 1f);
                Assert.GreaterOrEqual(value, last);
                last = value;
            }
        }

        [Test]
        public void Menu_ShowsContinueOnlyWithASaveAndQuitOutsideTheWeb()
        {
            var none = MenuModel.From(null, false);
            Assert.IsFalse(none.ShowContinue);
            Assert.IsTrue(none.FirstTime);
            Assert.IsTrue(none.ShowQuit);
            var saved = new SaveData { day = 14, level = 4 };
            saved.animals.Add(new AnimalState());
            var web = MenuModel.From(saved, true);
            Assert.IsTrue(web.ShowContinue);
            Assert.AreEqual(14, web.SavedDay);
            Assert.AreEqual(1, web.SavedAnimals);
            Assert.IsFalse(web.ShowQuit);
        }

        [TestCase(1280, 720, false, false)]
        [TestCase(844, 390, false, true)]
        [TestCase(2400, 1080, false, true)]
        [TestCase(1024, 768, true, true)]
        public void Layout_UsesTheMobileMockupOnLongScreensAndPhones(int w, int h, bool phone, bool mobile) =>
            Assert.AreEqual(mobile, ScreenLayout.IsMobile(w, h, phone));

        [Test]
        public void Hud_ShowsTheDayAndTheMoonFromSleepTime()
        {
            var session = SanctuarySession.NewGame(_content, new NewGameOptions());
            var hud = HudModel.From(session);
            Assert.AreEqual(1, hud.Day);
            Assert.AreEqual("08:00", hud.Clock);
            Assert.AreEqual("600", hud.Coins);
            Assert.AreEqual("estacion_Spring", hud.SeasonKey);
            Assert.AreEqual("nivel_1", hud.LevelKey);
            Assert.IsFalse(hud.Night);
            Assert.AreEqual(LevelGoal.Animals, hud.Goals[0].Goal);
            Assert.AreEqual("1/3", hud.Goals[0].Value, "Copito cuenta para el nivel 2");
            session.Tick(session.Clock.SecondsUntil(20f));
            hud = HudModel.From(session);
            Assert.IsTrue(hud.Night);
            Assert.IsTrue(hud.CanSleep);
        }

        [Test]
        public void TooEarly_ChangesThePhraseEachTry()
        {
            Assert.AreNotEqual(HudModel.TooEarlyKey(0), HudModel.TooEarlyKey(1));
            Assert.AreEqual(HudModel.TooEarlyKey(0), HudModel.TooEarlyKey(3));
        }

        [Test]
        public void Summary_HasTheRealNumbersOfTheDay()
        {
            var session = SanctuarySession.NewGame(_content, new NewGameOptions());
            session.Tick(session.Clock.SecondsUntil(20f));
            session.TrySleep();
            var summary = SummaryModel.From(session.LastDay, session);
            Assert.AreEqual(1, summary.Day);
            Assert.AreEqual(session.LastDay.Visitors, summary.Visitors);
            Assert.AreEqual(session.LastDay.Income - session.LastDay.RationCost, summary.Total);
            Assert.AreEqual(session.Wallet.Coins, summary.Balance);
            Assert.AreEqual(summary.Income.Sum(r => r.Amount) + summary.Expenses.Sum(r => r.Amount), summary.Total);
            Assert.AreEqual(session.Animals.Count, summary.Moods.Sum());
            Assert.AreEqual(SummaryModel.BandidaStart, summary.FunFact);
            Assert.IsNotEmpty(summary.Goals);
            Assert.IsNotEmpty(summary.Tomorrow);
            Assert.IsNotEmpty(summary.Events);
            Assert.AreEqual(summary.Visitors == 0 ? "gusto_nadie" : summary.FavoriteSpeciesId == null ? "gusto_ninguno" : "especie_Conejo", summary.FavoriteKey);
        }
    }
}
