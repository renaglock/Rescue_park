using System;

namespace RescueRanch.Animals
{
    // Enfermedad y clínica. Un animal enfermo nunca empeora ni muere: queda enfermo hasta pasar por la clínica.
    public static class HealthRules
    {
        // Se llama antes de bajar las barras, con el ritmo efectivo, para saber cuánto del paso estuvieron en 0.
        public static HealthChange TrackEmptyBars(AnimalState animal, NeedRates effectiveRates, float days, AnimalSettings s)
        {
            if (animal.isSick) return HealthChange.None;
            var firstEmpty = Math.Min(TimeToEmpty(animal.food, effectiveRates.Food), TimeToEmpty(animal.water, effectiveRates.Water));
            var emptyTime = Math.Max(0f, days - firstEmpty);
            // Si las dos barras tenían algo al empezar, la cuenta parte de nuevo.
            animal.daysAtZero = (firstEmpty > 0f ? 0f : animal.daysAtZero) + emptyTime;
            if (animal.daysAtZero < s.sickAfterEmptyDays) return HealthChange.None;
            animal.isSick = true;
            animal.daysAtZero = 0f;
            return HealthChange.GotSick;
        }

        /// daysMultiplier: Ana con 3 corazones acorta la cura (NeighborSystem.ClinicDaysMultiplier).
        public static bool SendToClinic(AnimalState animal, AnimalSettings s, float daysMultiplier = 1f)
        {
            if (daysMultiplier <= 0f || daysMultiplier > 1f) throw new ArgumentOutOfRangeException(nameof(daysMultiplier));
            if (!animal.isSick || animal.inClinic) return false;
            animal.inClinic = true;
            animal.herbsGiven = false;
            animal.recoveryDaysLeft = s.clinicCureDays * daysMultiplier;
            return true;
        }

        // Las hierbas dejan la cura total en medio día, aunque se den tarde. Se dan una vez.
        public static bool GiveHerbs(AnimalState animal, AnimalSettings s)
        {
            if (!animal.inClinic || animal.herbsGiven) return false;
            animal.herbsGiven = true;
            animal.recoveryDaysLeft = Math.Max(0f, animal.recoveryDaysLeft - (s.clinicCureDays - s.herbsCureDays));
            return true;
        }

        // En la clínica las barras no bajan; al salir, la clínica lo deja comido y con agua.
        public static HealthChange AdvanceClinic(AnimalState animal, float days, AnimalSettings s)
        {
            animal.recoveryDaysLeft -= days;
            if (animal.recoveryDaysLeft > 0f) return HealthChange.None;
            animal.isSick = false;
            animal.inClinic = false;
            animal.herbsGiven = false;
            animal.recoveryDaysLeft = 0f;
            animal.daysAtZero = 0f;
            animal.food = Math.Max(animal.food, s.clinicRefill);
            animal.water = Math.Max(animal.water, s.clinicRefill);
            return HealthChange.Cured;
        }

        private static float TimeToEmpty(float value, float ratePerDay)
        {
            if (value <= 0f) return 0f;
            return ratePerDay <= 0f ? float.PositiveInfinity : value / ratePerDay;
        }
    }
}
