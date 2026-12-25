using System;
using RescueRanch.Core;

namespace RescueRanch.Sanctuary
{
    /// Cuántos visitantes llegan al día y cuánto pagan de entrada (economia.csv).
    public static class VisitorRules
    {
        /// CSV: 8 + 2,9 × atractivo^0,65 (el factor es 2,6 por la decisión 28), ±10 % al azar, verano +15 % e invierno −15 %, con el aforo del nivel como tope.
        /// El día 1 (tutorial) llegan 3.
        public static int DailyVisitors(int day, float attractiveness, Season season, ParkLevel level, Random random, EconomySettings s)
        {
            if (day < 1) throw new ArgumentOutOfRangeException(nameof(day));
            if (level == null) throw new ArgumentNullException(nameof(level));
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (day == 1) return Math.Min(s.firstDayVisitors, level.DailyCapacity);

            var visitors = s.visitorBase + s.visitorFactor * Math.Pow(Math.Max(0f, attractiveness), s.visitorExponent);
            visitors *= 1 + (random.NextDouble() * 2 - 1) * s.visitorRandomRange;
            if (season == Season.Summer) visitors *= s.summerVisitorMultiplier;
            else if (season == Season.Winter) visitors *= s.winterVisitorMultiplier;
            return (int)Math.Min(level.DailyCapacity, Math.Max(0, Math.Round(visitors, MidpointRounding.AwayFromZero)));
        }

        /// Lo que pagan de entrada, según el nivel del parque.
        public static int TicketIncome(int visitors, ParkLevel level)
        {
            if (visitors < 0) throw new ArgumentOutOfRangeException(nameof(visitors));
            if (level == null) throw new ArgumentNullException(nameof(level));
            return visitors * level.TicketPrice;
        }
    }
}
