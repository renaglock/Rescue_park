using System;
using RescueRanch.Core;

namespace RescueRanch.Animals
{
    /// Rasgos de especie que no dependen de los visitantes: hibernación, nocturno, triste si está sola
    /// y el aburrimiento cuando falta un objeto que exige (tierra blanda, roca al sol, etc.).
    public static class TraitRules
    {
        /// El ritmo de las barras de la especie ajustado por sus rasgos, antes de la personalidad (NeedsRules.EffectiveRates).
        public static NeedRates Rates(SpeciesData species, Season season, bool requirementsMet, AnimalSettings s)
        {
            if (species == null) throw new ArgumentNullException(nameof(species));
            if (s == null) throw new ArgumentNullException(nameof(s));
            float food = species.FoodPerDay, water = species.WaterPerDay, fun = species.FunPerDay;
            // GDD: el erizo y la tortuga hibernan en invierno y casi no comen (¼).
            if (species.Hibernates && season == Season.Winter) food *= s.hibernationFoodMultiplier;
            // GDD: sin su objeto (el conejo sin tierra blanda) se aburre rápido.
            if (!requirementsMet) fun *= s.missingRequirementFunMultiplier;
            return new NeedRates(food, water, fun);
        }

        /// GDD: la capibara se pone triste si está sola. Sola, la felicidad queda bajo el umbral de "normal".
        public static float Happiness(SpeciesData species, float happiness, bool hasSameSpeciesCompanion, AnimalSettings s)
        {
            if (species == null) throw new ArgumentNullException(nameof(species));
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (!species.SadAlone || hasSameSpeciesCompanion) return happiness;
            return Math.Min(happiness, s.normalFrom - s.sadAloneMargin);
        }

        /// GDD: el erizo duerme de día; se le da comida y se juega con él de noche. Las demás especies, a cualquier hora.
        public static bool CanCareNow(SpeciesData species, int hour, AnimalSettings s)
        {
            if (species == null) throw new ArgumentNullException(nameof(species));
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (!species.Nocturnal) return true;
            return s.nightStartHour <= s.nightEndHour
                ? hour >= s.nightStartHour && hour < s.nightEndHour
                : hour >= s.nightStartHour || hour < s.nightEndHour;
        }
    }
}
