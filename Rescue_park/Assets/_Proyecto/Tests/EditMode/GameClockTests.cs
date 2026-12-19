using System.Collections.Generic;
using NUnit.Framework;
using RescueRanch.Core;

namespace RescueRanch.Tests
{
    public class GameClockTests
    {
        [Test]
        public void StartsOnDayOneInSpring()
        {
            var clock = new GameClock();
            Assert.AreEqual(1, clock.Day);
            Assert.AreEqual(0, clock.Hour);
            Assert.AreEqual(Season.Spring, clock.Season);
            Assert.AreEqual(1, clock.Year);
        }

        [Test]
        public void ADayLastsFifteenRealMinutes()
        {
            var clock = new GameClock();
            clock.Tick(15 * 60 - 0.01f);
            Assert.AreEqual(1, clock.Day);
            clock.Tick(0.02f);
            Assert.AreEqual(2, clock.Day);
        }

        [Test]
        public void AnHourLasts37AndAHalfSeconds()
        {
            var clock = new GameClock();
            clock.Tick(37.4f);
            Assert.AreEqual(0, clock.Hour);
            clock.Tick(0.2f);
            Assert.AreEqual(1, clock.Hour);
        }

        [Test]
        public void PausedClockDoesNotAdvance()
        {
            var clock = new GameClock();
            var advanced = 0f;
            clock.Advanced += d => advanced += d;
            clock.IsPaused = true;
            clock.Tick(600f);
            Assert.AreEqual(0, clock.Hour);
            Assert.AreEqual(0f, advanced);
            clock.IsPaused = false;
            clock.Tick(75f);
            Assert.AreEqual(2, clock.Hour);
        }

        [Test]
        public void HourEventFiresForEveryHourEvenWithABigTick()
        {
            var clock = new GameClock();
            var hours = new List<int>();
            clock.HourChanged += h => hours.Add(h);
            clock.Tick(GameClock.SecondsPerDay + 1f);
            Assert.AreEqual(24, hours.Count);
            Assert.AreEqual(1, hours[0]);
            Assert.AreEqual(0, hours[23]);
        }

        [Test]
        public void DayAndSeasonEventsFire()
        {
            var clock = new GameClock();
            var days = new List<int>();
            var seasons = new List<Season>();
            clock.DayChanged += d => days.Add(d);
            clock.SeasonChanged += s => seasons.Add(s);
            for (var i = 0; i < 28; i++) clock.Tick(GameClock.SecondsPerDay);
            Assert.AreEqual(28, days.Count);
            Assert.AreEqual(29, clock.Day);
            CollectionAssert.AreEqual(new[] { Season.Summer, Season.Autumn, Season.Winter, Season.Spring }, seasons);
            Assert.AreEqual(2, clock.Year);
        }

        [Test]
        public void SeasonsLastSevenDays()
        {
            Assert.AreEqual(Season.Spring, new GameClock(7).Season);
            Assert.AreEqual(Season.Summer, new GameClock(8).Season);
            Assert.AreEqual(Season.Autumn, new GameClock(15).Season);
            Assert.AreEqual(Season.Winter, new GameClock(28).Season);
            Assert.AreEqual(Season.Spring, new GameClock(29).Season);
            Assert.AreEqual(7, new GameClock(28).DayOfSeason);
            Assert.AreEqual(3, new GameClock(24).DayOfSeason);
        }

        [Test]
        public void AdvancedReportsGameDaysElapsed()
        {
            var clock = new GameClock();
            var total = 0f;
            clock.Advanced += d => total += d;
            clock.Tick(GameClock.SecondsPerDay * 1.5f);
            Assert.AreEqual(1.5f, total, 0.0001f);
        }

        [Test]
        public void RestoresFromSavedTime()
        {
            var clock = new GameClock(5, GameClock.SecondsPerHour * 10.5);
            Assert.AreEqual(5, clock.Day);
            Assert.AreEqual(10, clock.Hour);
            Assert.AreEqual(GameClock.SecondsPerHour * 10.5, clock.SecondsIntoDay, 0.0001);
        }
    }
}
