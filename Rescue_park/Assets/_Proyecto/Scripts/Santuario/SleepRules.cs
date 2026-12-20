using System;
using RescueRanch.Core;

namespace RescueRanch.Sanctuary
{
    /// Cuándo se puede dormir (decisiones.md, 17): desde sleepFromHour hasta que amanece (wakeHour). Antes, la cama responde con
    /// una frase y el día no pasa; a medianoche el día se cierra solo, sin castigo.
    public static class SleepRules
    {
        /// Si a esa hora del día (en segundos desde la medianoche) ya se puede dormir.
        public static bool CanSleep(double secondsIntoDay, EconomySettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            var hour = secondsIntoDay / GameClock.SecondsPerHour;
            return hour >= settings.sleepFromHour || hour < settings.wakeHour;
        }
    }
}
