using System;
using RescueRanch.Animals;

namespace RescueRanch.Inventory
{
    /// Las hierbas de la mochila aceleran la cura en la clínica (de 1 día a medio día, GDD).
    public static class HerbRules
    {
        /// Usa una hierba con el animal internado; si no hay hierbas o no corresponde, no gasta nada y devuelve false.
        public static bool GiveHerbs(AnimalState animal, Backpack backpack, AnimalSettings s)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (backpack == null) throw new ArgumentNullException(nameof(backpack));
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (!animal.inClinic || animal.herbsGiven || backpack.Count(Forage.Herb) == 0) return false;
            HealthRules.GiveHerbs(animal, s);
            return backpack.TryTake(Forage.Herb);
        }
    }
}
