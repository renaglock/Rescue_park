using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Core;

namespace RescueRanch.Sanctuary
{
    /// Ingresos de la tienda y del puesto de comida, y el gasto en raciones del día (economia.csv).
    public static class DayIncome
    {
        /// Tienda de souvenirs, desde el nivel 2: compra el 25 % + 35 % × satisfacción, hasta 120 por tienda;
        /// gasto medio 4 + 0,5 por especie + 2 por especie rara, con tope 12 (15 en la Reserva).
        public static int Shop(int visitors, float satisfaction, int shops, int level, bool isReserve, int species, int rareSpecies, EconomySettings s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (visitors < 0) throw new ArgumentOutOfRangeException(nameof(visitors));
            if (shops < 0) throw new ArgumentOutOfRangeException(nameof(shops));
            if (species < 0) throw new ArgumentOutOfRangeException(nameof(species));
            if (rareSpecies < 0) throw new ArgumentOutOfRangeException(nameof(rareSpecies));
            if (level < s.shopFromLevel || shops == 0) return 0;
            var buyers = Math.Min(Round(visitors * (s.shopBuyersBase + s.shopBuyersFromSatisfaction * satisfaction)), shops * s.buyersPerShop);
            var spend = Math.Min(isReserve ? s.reserveShopSpendCap : s.shopSpendCap,
                s.shopSpendBase + s.shopSpendPerSpecies * species + s.shopSpendPerRareSpecies * rareSpecies);
            return Round(buyers * spend);
        }

        /// Snacks, desde el nivel 3: la mitad de los visitantes tiene hambre; cada puesto vende hasta 60 al día.
        public static int Snacks(int visitors, int foodStalls, int level, EconomySettings s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (visitors < 0) throw new ArgumentOutOfRangeException(nameof(visitors));
            if (foodStalls < 0) throw new ArgumentOutOfRangeException(nameof(foodStalls));
            if (level < s.snacksFromLevel) return 0;
            return Math.Min(Round(visitors * s.hungryVisitors), foodStalls * s.salesPerFoodStall) * s.snackPrice;
        }

        /// La ración de un animal: la de su especie (las raras ya traen ×1,5), en invierno ×1,25 y si hiberna, ¼.
        public static float Ration(SpeciesData species, Season season, AnimalSettings animalSettings, EconomySettings s)
        {
            if (species == null) throw new ArgumentNullException(nameof(species));
            if (animalSettings == null) throw new ArgumentNullException(nameof(animalSettings));
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (season != Season.Winter) return species.DailyRation;
            return species.DailyRation * (species.Hibernates ? animalSettings.hibernationFoodMultiplier : s.winterRationMultiplier);
        }

        /// Lo que cuestan las raciones del día de todos los animales. freeRations: cuántas cubren las bayas y frutas
        /// recolectadas; cubren las más caras. discount: la fracción que se descuenta del resto (Tito con 3 corazones).
        public static int Rations(IEnumerable<AnimalState> animals, Func<string, SpeciesData> speciesOf, Season season, AnimalSettings animalSettings,
            EconomySettings s, int freeRations = 0, float discount = 0f)
        {
            if (discount < 0f || discount > 1f) throw new ArgumentOutOfRangeException(nameof(discount));
            if (animals == null) throw new ArgumentNullException(nameof(animals));
            if (speciesOf == null) throw new ArgumentNullException(nameof(speciesOf));
            var all = animals.ToList();
            var fed = new HashSet<AnimalState>(FedByForage(all, speciesOf, season, animalSettings, s, freeRations));
            var total = 0f;
            foreach (var animal in all)
                if (!fed.Contains(animal)) total += Ration(speciesOf(animal.speciesId), season, animalSettings, s);
            return Round(total * (1f - discount));
        }

        /// A quiénes les tocan las bayas y frutas recolectadas, una ración cada uno: primero las raciones más caras.
        public static List<AnimalState> FedByForage(IEnumerable<AnimalState> animals, Func<string, SpeciesData> speciesOf, Season season,
            AnimalSettings animalSettings, EconomySettings s, int freeRations)
        {
            if (animals == null) throw new ArgumentNullException(nameof(animals));
            if (speciesOf == null) throw new ArgumentNullException(nameof(speciesOf));
            if (freeRations < 0) throw new ArgumentOutOfRangeException(nameof(freeRations));
            return animals.OrderByDescending(a => Ration(speciesOf(a.speciesId), season, animalSettings, s)).Take(freeRations).ToList();
        }

        private static int Round(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
    }
}
