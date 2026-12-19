using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Sanctuary;

namespace RescueRanch.Missions
{
    /// Rescates diarios (GDD, "Rescates, crías y terreno"): cuántos hay, en qué zona, qué especie aparece
    /// y dónde espera el animal si no hay lugar.
    public static class RescueRules
    {
        /// Días 2 y 3: uno seguro. Desde el día 4: uno y 25 % de probabilidad de un segundo. El día 1 es la misión de Copito.
        public static int RescuesToday(int day, Random random, EconomySettings s)
        {
            if (day < 1) throw new ArgumentOutOfRangeException(nameof(day));
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (day < s.firstRescueDay) return 0;
            if (day <= s.guaranteedRescueUntilDay) return 1;
            return random.NextDouble() < s.secondRescueChance ? 2 : 1;
        }

        /// La especie del rescate, o null si no hay ninguna desbloqueada. Con 2 rescates en el día, quien llama aloja y agrega
        /// al primero (y su especie a speciesInPark) antes de sortear el segundo, para que no salgan dos de la misma especie que falta. Mientras falten animales de la selva para la Reserva,
        /// 2 de cada 3 rescates salen allá; después, mitad y mitad. La selva cuenta solo si tiene especies desbloqueadas.
        /// En invierno no aparecen las que hibernan (decisiones.md, 14).
        public static SpeciesData PickSpecies(IEnumerable<SpeciesData> unlocked, ICollection<string> speciesInPark, int jungleAnimals,
            int jungleAnimalsForReserve, Season season, Random random, EconomySettings s)
        {
            if (unlocked == null) throw new ArgumentNullException(nameof(unlocked));
            if (speciesInPark == null) throw new ArgumentNullException(nameof(speciesInPark));
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (s == null) throw new ArgumentNullException(nameof(s));
            var all = unlocked.Where(x => season != Season.Winter || !x.Hibernates).ToList();
            var zone = Zone.Forest;
            if (all.Any(x => x.Zone == Zone.Jungle))
            {
                var jungleShare = jungleAnimals < jungleAnimalsForReserve ? s.jungleRescueShareWhileMissing : s.jungleRescueShareAfter;
                zone = random.NextDouble() < jungleShare ? Zone.Jungle : Zone.Forest;
            }

            var inZone = all.Where(x => x.Zone == zone).ToList();
            return PickInZone(inZone.Count > 0 ? inZone : all, speciesInPark, random, s);
        }

        // La rara, en 1 de cada 10 rescates de su zona; si no, primero las que el parque aún no tiene.
        private static SpeciesData PickInZone(List<SpeciesData> species, ICollection<string> speciesInPark, Random random, EconomySettings s)
        {
            var rare = species.Where(x => x.IsRare).ToList();
            var common = species.Where(x => !x.IsRare).ToList();
            if (rare.Count > 0 && (common.Count == 0 || random.NextDouble() < s.rareRescueChance)) return rare[random.Next(rare.Count)];
            if (common.Count == 0) return null;
            var missing = common.Where(x => !speciesInPark.Contains(x.Id)).ToList();
            var pool = missing.Count > 0 ? missing : common;
            return pool[random.Next(pool.Count)];
        }

        /// Un animal rescatado: adulto, con sexo, peso, personalidad y decoración favorita al azar (GDD).
        public static AnimalState NewAnimal(int id, SpeciesData species, Random random)
        {
            if (species == null) throw new ArgumentNullException(nameof(species));
            if (random == null) throw new ArgumentNullException(nameof(random));
            var weight = species.AdultWeightMinKg + (float)random.NextDouble() * (species.AdultWeightMaxKg - species.AdultWeightMinKg);
            return NewAnimals.Create(id, species, random, species.AdultAtDays, weight);
        }

        /// Lleva al animal a un recinto compatible con lugar (primero uno con su especie, para formar parejas);
        /// si no hay, espera en la caja de transporte, y si la caja está ocupada, el rescate se deja pasar.
        /// others: los animales del santuario, sin el que llega. Si no queda en Skipped, el que llama lo agrega a la lista.
        /// El animal llega sin recinto (recién rescatado o desde la caja).
        public static RescueOutcome Arrive(AnimalState animal, SpeciesData species, ParkGrid grid, IReadOnlyCollection<AnimalState> others)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (species == null || species.Id != animal.speciesId) throw new ArgumentException("La especie no es la del animal", nameof(species));
            if (animal.enclosureId != 0) throw new ArgumentException("El animal ya tiene recinto: para moverlo se usa EnclosureRules.House", nameof(animal));
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (others == null) throw new ArgumentNullException(nameof(others));
            var enclosures = grid.Placements.Where(p => p.Item.Kind == ItemKind.Enclosure)
                .OrderByDescending(p => others.Any(a => a.enclosureId == p.Id && a.speciesId == animal.speciesId));
            foreach (var enclosure in enclosures)
            {
                var inside = others.Where(a => a.enclosureId == enclosure.Id).ToList();
                if (EnclosureRules.House(animal, species, enclosure, inside, grid.ItemsInEnclosure(enclosure.Id).ToList()) == HousingError.None)
                    return RescueOutcome.Housed;
            }

            // shortcut: la caja es "sin recinto"; tras reparar una partida puede haber varios ahí. Si molesta, la caja pasa a ser un estado propio.
            return others.Any(a => a.enclosureId == 0) ? RescueOutcome.Skipped : RescueOutcome.InBox;
        }
    }
}
