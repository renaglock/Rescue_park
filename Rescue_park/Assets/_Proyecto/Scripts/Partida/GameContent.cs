using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Missions;
using RescueRanch.Neighbors;
using RescueRanch.Sanctuary;

namespace RescueRanch.Game
{
    /// Lo que una partida lee de los assets: el catálogo, las especies, los ajustes, los niveles, las misiones y los vecinos.
    public sealed class GameContent
    {
        private readonly Dictionary<string, ItemDefinition> _items;
        private readonly Dictionary<string, SpeciesData> _species;

        /// Arma el contenido; falla con un mensaje claro si falta algo.
        public GameContent(IEnumerable<ItemDefinition> catalog, IEnumerable<SpeciesData> species, AnimalSettings animals, EconomySettings economy,
            LevelTable levels, IEnumerable<MissionData> missions, IEnumerable<NeighborData> neighbors)
        {
            _items = (catalog ?? throw new ArgumentNullException(nameof(catalog))).ToDictionary(i => i.Id);
            _species = (species ?? throw new ArgumentNullException(nameof(species))).Where(s => s != null).ToDictionary(s => s.Id);
            Animals = animals ?? throw new ArgumentNullException(nameof(animals));
            Economy = economy ?? throw new ArgumentNullException(nameof(economy));
            Levels = levels != null ? levels : throw new ArgumentNullException(nameof(levels));
            Missions = (missions ?? throw new ArgumentNullException(nameof(missions))).ToList();
            Neighbors = (neighbors ?? throw new ArgumentNullException(nameof(neighbors))).ToList();
            if (_items.Count == 0 || _species.Count == 0 || Missions.Count == 0 || Neighbors.Count == 0)
                throw new ArgumentException("Faltan objetos, especies, misiones o vecinos: vuelve a importar los datos (menú Rescue Ranch)");
        }

        public AnimalSettings Animals { get; }
        public EconomySettings Economy { get; }
        public LevelTable Levels { get; }
        public IReadOnlyList<MissionData> Missions { get; }
        public IReadOnlyList<NeighborData> Neighbors { get; }
        /// El catálogo completo, regalos incluidos.
        public IEnumerable<ItemDefinition> Items => _items.Values;

        /// El objeto con ese id, o null (la carga quita lo que ya no existe).
        public ItemDefinition FindItem(string id) => id != null && _items.TryGetValue(id, out var item) ? item : null;

        /// El objeto con ese id; falla si no existe.
        public ItemDefinition Item(string id) => FindItem(id) ?? throw new KeyNotFoundException($"No existe el objeto {id} en el catálogo");

        /// Todas las especies.
        public IEnumerable<SpeciesData> AllSpecies => _species.Values;

        /// Una especie que ya no existe (datos cambiados o partida editada a mano) no se puede simular: el animal se descarta.
        internal void DropLostSpecies(List<AnimalState> animals, List<string> repairs)
        {
            foreach (var lost in animals.Where(a => !HasSpecies(a.speciesId)).ToList())
            {
                animals.Remove(lost);
                repairs.Add($"{lost.name} (#{lost.id}): la especie {lost.speciesId} no existe, se descarta");
            }
        }

        /// Si hay una especie con ese id.
        public bool HasSpecies(string id) => id != null && _species.ContainsKey(id);

        /// La especie con ese id; falla si no existe.
        public SpeciesData Species(string id) =>
            id != null && _species.TryGetValue(id, out var species) ? species : throw new KeyNotFoundException($"No existe la especie {id}");
    }
}
