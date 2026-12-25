using System;
using RescueRanch.Core;
using UnityEngine;

namespace RescueRanch.Audio
{
    /// Qué se oye alrededor según la hora, la estación y lo cerca que está el agua (musica.md, "Mundo").
    public static class AmbienceRules
    {
        /// Desde cuántas casillas se oye el agua.
        public const int WaterReach = 6;
        private const int Dawn = 6;
        private const int Dusk = 20;
        private const float WinterBirds = 0.25f;
        private const float Breeze = 0.15f;

        /// Los volúmenes, de 0 a 1. En invierno el agua está congelada, los grillos callan y manda el viento.
        public static AmbienceMix Mix(int hour, Season season, float waterDistance)
        {
            var winter = season == Season.Winter;
            var day = hour >= Dawn && hour < Dusk;
            return new AmbienceMix(day ? winter ? WinterBirds : 1f : 0f, day || winter ? 0f : 1f, winter ? 1f : Breeze,
                winter ? 0f : Mathf.Clamp01(1f - waterDistance / WaterReach));
        }

        /// A cuántas casillas está el agua más cercana; infinito si está más lejos que WaterReach.
        public static float WaterDistance(Vector2 listener, Func<int, int, bool> isWater)
        {
            if (isWater == null) throw new ArgumentNullException(nameof(isWater));
            var center = Cells.At(listener);
            var nearest = float.PositiveInfinity;
            for (var x = center.x - WaterReach; x <= center.x + WaterReach; x++)
                for (var y = center.y - WaterReach; y <= center.y + WaterReach; y++)
                    if (isWater(x, y)) nearest = Mathf.Min(nearest, Vector2.Distance(listener, Cells.Center(x, y)));
            return nearest;
        }
    }
}
