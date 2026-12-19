using System;

namespace RescueRanch.Sanctuary
{
    /// Satisfacción de los visitantes (economia.csv): base por la felicidad de los animales, castigo por enfermos
    /// y por cada necesidad activa que no alcanza para todos, bonos del mirador y el guacamayo, y tope.
    public static class SatisfactionRules
    {
        private static readonly VisitorNeed[] Needs = { VisitorNeed.Litter, VisitorNeed.Rest, VisitorNeed.Toilet, VisitorNeed.Food };

        /// Si la necesidad ya cuenta: desde el día 2 y desde su nivel (basura 1, descanso y baño 2, comida 3).
        public static bool IsActive(VisitorNeed need, int level, int day, EconomySettings s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (day < s.needsFromDay) return false;
            switch (need)
            {
                case VisitorNeed.Litter: return level >= s.litterNeedFromLevel;
                case VisitorNeed.Rest: return level >= s.restNeedFromLevel;
                case VisitorNeed.Toilet: return level >= s.toiletNeedFromLevel;
                case VisitorNeed.Food: return level >= s.foodNeedFromLevel;
                default: return false;
            }
        }

        /// Qué parte de los visitantes se queda sin el servicio (0 = alcanza para todos, 1 = no hay ninguno).
        /// La comida solo la piden los que tienen hambre (la mitad).
        public static float Shortage(VisitorNeed need, int visitors, ParkServices services, EconomySettings s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (visitors < 0) throw new ArgumentOutOfRangeException(nameof(visitors));
            float demand = need == VisitorNeed.Food ? visitors * s.hungryVisitors : visitors;
            if (demand <= 0f) return 0f;
            return 1f - Math.Min(1f, Capacity(need, services, s) / demand);
        }

        /// Lo que atienden al día los servicios de esa necesidad.
        public static float Capacity(VisitorNeed need, ParkServices services, EconomySettings s)
        {
            switch (need)
            {
                case VisitorNeed.Litter: return services.Bins * s.visitorsPerBin;
                case VisitorNeed.Rest: return services.Seats * s.visitorsPerSeat;
                case VisitorNeed.Toilet: return services.Toilets * s.visitorsPerToilet;
                case VisitorNeed.Food: return services.FoodStalls * s.salesPerFoodStall;
                default: throw new ArgumentOutOfRangeException(nameof(need));
            }
        }

        /// La satisfacción del día, de 0 a 1. meanHappiness: felicidad media de los animales (0 a 100).
        /// worstNeed: la necesidad que más faltó, para el recuento del día (None si no faltó nada).
        public static float Satisfaction(float meanHappiness, int sickAnimals, int visitors, ParkServices services, int level, int day,
            bool happyMacaw, EconomySettings s, out VisitorNeed worstNeed)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (sickAnimals < 0) throw new ArgumentOutOfRangeException(nameof(sickAnimals));
            var value = s.satisfactionBase + s.satisfactionFromHappiness * Math.Max(0f, Math.Min(100f, meanHappiness)) / 100f;
            value -= s.sickAnimalPenalty * Math.Min(sickAnimals, s.maxSickAnimalsCounted);

            worstNeed = VisitorNeed.None;
            var worstShortage = 0f;
            foreach (var need in Needs)
            {
                if (!IsActive(need, level, day, s)) continue;
                var shortage = Shortage(need, visitors, services, s);
                value -= s.unmetNeedMaxPenalty * shortage;
                if (shortage > worstShortage)
                {
                    worstShortage = shortage;
                    worstNeed = need;
                }
            }

            if (services.HasViewpoint) value += s.viewpointBonus;
            if (happyMacaw) value += s.happyMacawBonus;
            return Math.Max(0f, Math.Min(s.satisfactionCap, value));
        }

        /// Cuántos visitantes del día quedan satisfechos (los que cuentan para subir de nivel).
        public static int SatisfiedVisitors(int visitors, float satisfaction) =>
            (int)Math.Round(visitors * Math.Max(0f, Math.Min(1f, satisfaction)), MidpointRounding.AwayFromZero);
    }
}
