namespace RescueRanch.Animals
{
    // Un paso de tiempo de un animal, en el orden correcto: clínica, enfermedad y después las barras.
    // Lo llama quien escucha GameClock.Advanced; la limpieza va aparte en CleaningSystem.
    public static class AnimalSimulation
    {
        public static HealthChange Advance(AnimalState animal, NeedRates speciesRates, float days, NeedsContext context, AnimalSettings s)
        {
            if (animal.inClinic) return HealthRules.AdvanceClinic(animal, days, s);
            var rates = NeedsRules.EffectiveRates(animal, speciesRates, context, s);
            var change = HealthRules.TrackEmptyBars(animal, rates, days, s);
            NeedsRules.ApplyDecay(animal, rates, days);
            return change;
        }
    }
}
