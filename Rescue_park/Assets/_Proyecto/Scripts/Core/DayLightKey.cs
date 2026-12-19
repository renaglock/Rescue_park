using System;
using UnityEngine;

namespace RescueRanch.Core
{
    /// Un momento del día: a esa hora la luz global tiene ese color.
    [Serializable]
    public struct DayLightKey
    {
        public float hour;
        public Color color;

        public DayLightKey(float hour, Color color)
        {
            this.hour = hour;
            this.color = color;
        }
    }
}
