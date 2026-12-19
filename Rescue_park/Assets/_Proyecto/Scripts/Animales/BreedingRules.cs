using System;
using System.Collections.Generic;
using RescueRanch.Core;

namespace RescueRanch.Animals
{
    /// Crías según el GDD: macho y hembra adultos del mismo recinto, felices los 5 días anteriores, en su celo y con
    /// lugar libre; 30 % al día; gestación, camada ajustada al lugar, descanso de la madre y crecimiento por especie.
    public static class BreedingRules
    {
        /// Si ya es adulto.
        public static bool IsAdult(AnimalState animal, SpeciesData species) => animal.ageDays >= species.AdultAtDays;

        /// Al cerrar el día: cuenta los días seguidos felices (se corta con uno que no lo fue).
        public static void EndDayMood(AnimalState animal, bool wasHappy) => animal.happyDays = wasHappy ? animal.happyDays + 1 : 0;

        /// Por qué la hembra no puede quedar preñada hoy, o None. enclosureMates: los demás animales del recinto.
        public static BreedingBlock Check(AnimalState female, IEnumerable<AnimalState> enclosureMates, SpeciesData species, Season season,
            int freeSpaces, AnimalSettings s)
        {
            if (female == null) throw new ArgumentNullException(nameof(female));
            if (species == null || species.Id != female.speciesId) throw new ArgumentException("La especie no es la del animal", nameof(species));
            if (enclosureMates == null) throw new ArgumentNullException(nameof(enclosureMates));
            if (female.sex != Sex.Female || !IsAdult(female, species)) return BreedingBlock.NotAFemaleAdult;
            if (female.pregnancyDaysLeft > 0) return BreedingBlock.Pregnant;
            if (female.restDaysLeft > 0) return BreedingBlock.Resting;
            if (!species.BreedsIn(season)) return BreedingBlock.NotSeason;
            if (female.happyDays < s.happyDaysToBreed) return BreedingBlock.NotHappy;
            if (FindPartner(female, enclosureMates, species, s) == null) return BreedingBlock.NoPartner;
            // Cada hembra preñada del recinto reserva un lugar, para que su camada no quede sin espacio.
            var reserved = 0;
            foreach (var m in enclosureMates)
                if (m.id != female.id && m.pregnancyDaysLeft > 0) reserved++;
            return freeSpaces - reserved > 0 ? BreedingBlock.None : BreedingBlock.NoSpace;
        }

        /// Sortea el 30 % del día si se cumple todo. Devuelve true si quedó preñada.
        public static bool TryConceive(AnimalState female, IEnumerable<AnimalState> enclosureMates, SpeciesData species, Season season,
            int freeSpaces, Random random, AnimalSettings s)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var mates = new List<AnimalState>(enclosureMates);
            if (Check(female, mates, species, season, freeSpaces, s) != BreedingBlock.None) return false;
            if (random.NextDouble() >= s.conceiveChancePerDay) return false;
            female.pregnancyDaysLeft = Math.Max(1, species.GestationDays);
            female.pregnancyFatherId = FindPartner(female, mates, species, s).id;
            return true;
        }

        /// Avanza un día la gestación o el descanso. Si nace la camada, la devuelve (ajustada al lugar libre); si no, vacía.
        /// nextId: entrega ids nuevos para las crías.
        public static List<AnimalState> AdvanceDay(AnimalState female, SpeciesData species, int freeSpaces, Random random, Func<int> nextId,
            AnimalSettings s)
        {
            Validate(female, species, s);
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (nextId == null) throw new ArgumentNullException(nameof(nextId));
            var babies = new List<AnimalState>();
            if (female.pregnancyDaysLeft <= 0)
            {
                female.restDaysLeft = Math.Max(0, female.restDaysLeft - 1);
                return babies;
            }

            female.pregnancyDaysLeft = Math.Max(0f, female.pregnancyDaysLeft - 1);
            if (female.pregnancyDaysLeft > 0) return babies;
            if (freeSpaces <= 0)
            {
                female.pregnancyDaysLeft = 1; // sin ningún lugar libre, el parto espera un día
                return babies;
            }

            female.restDaysLeft = species.MotherRestDays;
            var litter = Math.Min(random.Next(species.LitterMin, species.LitterMax + 1), freeSpaces);
            for (var i = 0; i < litter; i++)
                babies.Add(Newborn(female, species, random, nextId(), s));
            female.pregnancyFatherId = 0;
            return babies;
        }

        /// Suma días de edad; la cría sube de peso en línea recta hasta el peso adulto medio de su especie.
        public static void Grow(AnimalState animal, SpeciesData species, float days, AnimalSettings s)
        {
            Validate(animal, species, s);
            if (days <= 0) return;
            var wasAdult = IsAdult(animal, species);
            animal.ageDays += days;
            if (wasAdult) return;
            var adult = AdultWeight(species);
            var t = Math.Min(1f, animal.ageDays / Math.Max(1, species.AdultAtDays));
            animal.weightKg = adult * (s.newbornWeightFactor + (1f - s.newbornWeightFactor) * t);
        }

        private static void Validate(AnimalState animal, SpeciesData species, AnimalSettings s)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (species == null || species.Id != animal.speciesId) throw new ArgumentException("La especie no es la del animal", nameof(species));
            if (s == null) throw new ArgumentNullException(nameof(s));
        }

        private static readonly int PersonalityCount = Enum.GetValues(typeof(Personality)).Length;
        private static readonly int DecorationCount = Enum.GetValues(typeof(FavoriteDecoration)).Length;

        private static float AdultWeight(SpeciesData species) => (species.AdultWeightMinKg + species.AdultWeightMaxKg) / 2f;

        private static AnimalState Newborn(AnimalState mother, SpeciesData species, Random random, int id, AnimalSettings s)
        {
            return new AnimalState
            {
                id = id,
                speciesId = species.Id,
                sex = random.Next(2) == 0 ? Sex.Female : Sex.Male,
                ageDays = 0,
                weightKg = AdultWeight(species) * s.newbornWeightFactor,
                personality = (Personality)random.Next(PersonalityCount), // GDD: personalidad y gusto al azar al llegar
                favoriteDecoration = (FavoriteDecoration)random.Next(DecorationCount),
                motherId = mother.id,
                fatherId = mother.pregnancyFatherId,
                enclosureId = mother.enclosureId
            };
        }

        private static AnimalState FindPartner(AnimalState female, IEnumerable<AnimalState> mates, SpeciesData species, AnimalSettings s)
        {
            foreach (var m in mates)
                if (m.id != female.id && m.speciesId == species.Id && m.sex == Sex.Male && IsAdult(m, species) && m.happyDays >= s.happyDaysToBreed)
                    return m;
            return null;
        }
    }
}
