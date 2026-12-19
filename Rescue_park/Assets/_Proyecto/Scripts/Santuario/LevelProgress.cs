using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Core;

namespace RescueRanch.Sanctuary
{
    /// Nivel del parque y lo que cuenta para subir. Se sube al dormir, de a un nivel por noche.
    public class LevelProgress
    {
        private readonly LevelTable _table;
        private readonly HashSet<string> _missionSpecies = new HashSet<string>();

        /// El nuevo nivel, al subir.
        public event Action<int> LevelChanged;

        /// Progreso desde un nivel (1 al empezar) con lo ya acumulado (al cargar la partida).
        public LevelProgress(LevelTable table, int level = 1, int satisfiedVisitors = 0, int daysWithoutSick = 0)
        {
            _table = table ? table : throw new ArgumentNullException(nameof(table));
            if (level < 1 || level > table.MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
            if (satisfiedVisitors < 0) throw new ArgumentOutOfRangeException(nameof(satisfiedVisitors));
            if (daysWithoutSick < 0) throw new ArgumentOutOfRangeException(nameof(daysWithoutSick));
            Level = level;
            SatisfiedVisitors = satisfiedVisitors;
            DaysWithoutSick = daysWithoutSick;
        }

        /// Nivel actual, de 1 a 5.
        public int Level { get; private set; }
        /// Visitantes satisfechos en total desde el día 1.
        public int SatisfiedVisitors { get; private set; }
        /// Días seguidos que terminaron sin animales enfermos.
        public int DaysWithoutSick { get; private set; }
        /// Si ya es la Reserva.
        public bool IsMaxLevel => Level >= _table.MaxLevel;
        /// Los datos del nivel actual (terreno, aforo, entrada).
        public ParkLevel Current => _table.Get(Level);
        /// Especies desbloqueadas por misiones (la tortuga, el panda rojo y las de la selva).
        public IReadOnlyCollection<string> MissionSpecies => _missionSpecies;

        /// Suma los visitantes satisfechos del día.
        public void AddSatisfiedVisitors(int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            SatisfiedVisitors = checked(SatisfiedVisitors + count);
        }

        /// Cierra el día: la racha sigue si terminó sin enfermos (curar con hierbas el mismo día vale) y se corta si no.
        public void EndDay(bool anySickAtEnd) => DaysWithoutSick = anySickAtEnd ? 0 : DaysWithoutSick + 1;

        /// Desbloquea una especie al terminar su misión.
        public void UnlockSpecies(string speciesId)
        {
            if (string.IsNullOrEmpty(speciesId)) throw new ArgumentException("Falta el id de la especie", nameof(speciesId));
            _missionSpecies.Add(speciesId);
        }

        /// Si la especie ya puede aparecer en los rescates: por nivel o por misión.
        public bool IsSpeciesUnlocked(string speciesId)
        {
            if (_missionSpecies.Contains(speciesId)) return true;
            for (var level = 1; level <= Level; level++)
                foreach (var id in _table.Get(level).UnlockedSpecies)
                    if (id == speciesId) return true;
            return false;
        }

        /// Si el objeto del catálogo ya está desbloqueado.
        public bool IsItemUnlocked(ItemDefinition item) => item.Level <= Level;

        /// Lo que falta para el siguiente nivel; None si ya se cumple todo (o si es el último nivel).
        public LevelGoal MissingGoals(IReadOnlyCollection<AnimalState> animals, Func<string, Zone> zoneOf)
        {
            if (animals == null) throw new ArgumentNullException(nameof(animals));
            if (zoneOf == null) throw new ArgumentNullException(nameof(zoneOf));
            if (IsMaxLevel) return LevelGoal.None;
            // Solo cuentan los alojados en un recinto; los de la caja de transporte no (decisiones.md, 9).
            animals = animals.Where(a => a.enclosureId != 0).ToList();
            var next = _table.Get(Level + 1);
            var missing = LevelGoal.None;
            if (animals.Count < next.RequiredAnimals) missing |= LevelGoal.Animals;
            if (SatisfiedVisitors < next.RequiredSatisfiedVisitors) missing |= LevelGoal.SatisfiedVisitors;
            if (DaysWithoutSick < next.RequiredDaysWithoutSick) missing |= LevelGoal.DaysWithoutSick;

            var species = new HashSet<string>();
            var jungle = 0;
            foreach (var animal in animals)
            {
                species.Add(animal.speciesId);
                if (zoneOf(animal.speciesId) == Zone.Jungle) jungle++;
            }

            foreach (var id in next.RequiredSpecies)
                if (!species.Contains(id)) missing |= LevelGoal.RequiredSpecies;
            if (jungle < next.RequiredJungleAnimals) missing |= LevelGoal.JungleAnimals;
            return missing;
        }

        /// Al dormir: si se cumplen las metas, sube un nivel y paga su premio. Devuelve si subió.
        public bool Sleep(IReadOnlyCollection<AnimalState> animals, Func<string, Zone> zoneOf, Wallet wallet)
        {
            if (wallet == null) throw new ArgumentNullException(nameof(wallet));
            if (IsMaxLevel || MissingGoals(animals, zoneOf) != LevelGoal.None) return false;
            Level++;
            wallet.Add(Current.Prize);
            LevelChanged?.Invoke(Level);
            return true;
        }
    }
}
