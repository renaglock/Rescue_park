using RescueRanch.Core;

namespace RescueRanch.Animals
{
    // Un paso de tiempo de un animal, en el orden correcto: clínica, enfermedad y después las barras.
    // Lo llama quien escucha GameClock.Advanced; la limpieza va aparte en CleaningSystem.
    public static class AnimalSimulation
    {
        /// El paso de tiempo con los rasgos de su especie (hibernación, objeto exigido): el que usa el juego.
        /// requirementsMet: si el recinto tiene lo que exige la especie (EnclosureRules.MissingItems vacío).
        public static HealthChange Advance(AnimalState animal, SpeciesData species, Season season, bool requirementsMet, float days,
            NeedsContext context, AnimalSettings s)
        {
            if (species == null || species.Id != animal.speciesId) throw new System.ArgumentException("La especie no es la del animal", nameof(species));
            return Advance(animal, TraitRules.Rates(species, season, requirementsMet, s), days, context, s);
        }

        /// El paso de tiempo con un ritmo de barras ya ajustado por los rasgos.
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
