using System;
using System.Collections.Generic;
using System.Linq;

namespace RescueRanch.Animals
{
    // Reglas de comida, agua y diversión (de 0 a 100) y de la felicidad que sale de ellas.
    public static class NeedsRules
    {
        public const float Max = 100f;

        // El ritmo de la especie ajustado por la personalidad y lo que pasa en el recinto.
        public static NeedRates EffectiveRates(AnimalState animal, NeedRates rates, NeedsContext context, AnimalSettings s)
        {
            float food = rates.Food, water = rates.Water, fun = rates.Fun;
            switch (animal.personality)
            {
                case Personality.Glutton:
                    food *= s.gluttonFoodMultiplier;
                    break;
                case Personality.Playful:
                    fun *= s.playfulFunMultiplier;
                    break;
                case Personality.Sleepy:
                    food *= s.sleepyMultiplier;
                    water *= s.sleepyMultiplier;
                    fun *= s.sleepyMultiplier;
                    break;
                case Personality.Shy:
                    if (context.VisitorsAtFence && !context.HasCalmingDecoration) fun *= s.shyStressedFunMultiplier;
                    break;
                case Personality.Sociable:
                    fun *= context.HasSameSpeciesCompanion ? s.sociableTogetherFunMultiplier : s.sociableAloneFunMultiplier;
                    break;
            }

            return new NeedRates(food, water, fun);
        }

        public static void Decay(AnimalState animal, NeedRates rates, float days, NeedsContext context, AnimalSettings s)
        {
            ApplyDecay(animal, EffectiveRates(animal, rates, context, s), days);
        }

        // Baja las barras con un ritmo ya ajustado por EffectiveRates.
        public static void ApplyDecay(AnimalState animal, NeedRates r, float days)
        {
            animal.food = Math.Max(0f, animal.food - r.Food * days);
            animal.water = Math.Max(0f, animal.water - r.Water * days);
            animal.fun = Math.Max(0f, animal.fun - r.Fun * days);
        }

        public static void Feed(AnimalState animal, float amount) => animal.food = Math.Min(Max, animal.food + amount);

        public static void GiveWater(AnimalState animal, float amount) => animal.water = Math.Min(Max, animal.water + amount);

        public static void Play(AnimalState animal, float amount, AnimalSettings s)
        {
            if (animal.personality == Personality.Playful) amount *= s.playfulPlayMultiplier;
            animal.fun = Math.Min(Max, animal.fun + amount);
        }

        /// Lo más urgente que le falta: la salud, lo que enferma (comida y agua), la limpieza y al final el juego.
        public static AnimalNeed MostUrgent(AnimalState animal, bool enclosureDirty, AnimalSettings s)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (animal.isSick) return AnimalNeed.Sick;
            if (Math.Min(animal.food, animal.water) < s.needsHelpBelow) return animal.food <= animal.water ? AnimalNeed.Food : AnimalNeed.Water;
            if (enclosureDirty) return AnimalNeed.Clean;
            return animal.fun < s.needsHelpBelow ? AnimalNeed.Play : AnimalNeed.None;
        }

        // Promedio de las 3 barras, menos el castigo si el recinto está sucio y más el extra por su decoración favorita.
        public static float Happiness(AnimalState animal, bool enclosureDirty, bool hasFavoriteDecoration, AnimalSettings s)
        {
            var value = (animal.food + animal.water + animal.fun) / 3f;
            if (enclosureDirty) value -= s.dirtyPenalty;
            if (hasFavoriteDecoration) value += s.favoriteDecorationBonus;
            value = Math.Max(0f, Math.Min(Max, value));
            // Después de una noche con comida básica queda a lo más en normal: atractivo, satisfacción y crías (decisiones.md, 8).
            return animal.ateBasicFood ? Math.Min(value, TopOfNormal(s)) : value;
        }

        /// La felicidad más alta que todavía es normal: el tope de quien comió comida básica (decisiones.md, 8).
        public static float TopOfNormal(AnimalSettings s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            return s.happyFrom - TopOfNormalMargin;
        }

        // Un punto bajo "feliz": basta para que MoodFor dé normal y la satisfacción baje lo justo.
        private const float TopOfNormalMargin = 1f;

        public static Mood MoodFor(float happiness, bool sick, AnimalSettings s)
        {
            if (sick) return Mood.Sick;
            if (happiness >= s.happyFrom) return Mood.Happy;
            return happiness >= s.normalFrom ? Mood.Normal : Mood.Sad;
        }

        // GDD: feliz suma su atractivo; triste o enfermo no suma. Normal suma una parte (a balancear).
        // El doble de las raras ya viene en atractivo_feliz de especies.csv (panda rojo 20, okapi 24): no se duplica aquí.
        public static float Attractiveness(Mood mood, float happyAttractiveness, AnimalSettings s)
        {
            if (mood == Mood.Happy) return happyAttractiveness;
            return mood == Mood.Normal ? happyAttractiveness * s.normalAttractivenessFactor : 0f;
        }

        public static string ItemIdOf(FavoriteDecoration decoration)
        {
            switch (decoration)
            {
                case FavoriteDecoration.Flowers: return "Flores";
                case FavoriteDecoration.Bush: return "Arbusto";
                case FavoriteDecoration.Rock: return "RocaDecorativa";
                case FavoriteDecoration.FallenLog: return "TroncoCaido";
                case FavoriteDecoration.Mushrooms: return "Hongos";
                case FavoriteDecoration.Birdhouse: return "Pajarera";
                default: throw new ArgumentOutOfRangeException(nameof(decoration));
            }
        }

        // itemIdsInEnclosure: los id del catálogo de lo que hay dentro del recinto (ParkGrid.ItemsInEnclosure).
        public static bool HasFavoriteDecoration(AnimalState animal, IEnumerable<string> itemIdsInEnclosure)
        {
            return itemIdsInEnclosure.Contains(ItemIdOf(animal.favoriteDecoration));
        }
    }
}
