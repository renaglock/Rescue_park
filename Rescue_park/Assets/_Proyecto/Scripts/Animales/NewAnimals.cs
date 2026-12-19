using System;

namespace RescueRanch.Animals
{
    /// Crea animales nuevos (rescatados o nacidos) con sexo, personalidad y decoración favorita al azar (GDD).
    public static class NewAnimals
    {
        private static readonly int PersonalityCount = Enum.GetValues(typeof(Personality)).Length;
        private static readonly int DecorationCount = Enum.GetValues(typeof(FavoriteDecoration)).Length;

        /// Animal con los datos dados y lo demás al azar.
        public static AnimalState Create(int id, SpeciesData species, Random random, float ageDays, float weightKg)
        {
            if (species == null) throw new ArgumentNullException(nameof(species));
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id));
            return new AnimalState
            {
                id = id,
                speciesId = species.Id,
                sex = random.Next(2) == 0 ? Sex.Female : Sex.Male,
                ageDays = ageDays,
                weightKg = weightKg,
                personality = (Personality)random.Next(PersonalityCount),
                favoriteDecoration = (FavoriteDecoration)random.Next(DecorationCount)
            };
        }
    }
}
