using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Sanctuary;

namespace RescueRanch.Game
{
    /// Lo que hay dentro de cada recinto, si calma a los tímidos y si cumple lo que exige cada especie. Se recalcula solo cuando
    /// cambia el parque: la partida lo consulta en cada cuadro y con 100 animales no puede asignar memoria.
    internal sealed class EnclosureContents
    {
        // shortcut: los objetos que calman a los tímidos van por id; pasan a un dato del catálogo cuando haya más que estos dos.
        private static readonly string[] CalmingItems = { "Arbusto", "RocaDecorativa" };

        private readonly Dictionary<int, List<PlacedItem>> _inside = new Dictionary<int, List<PlacedItem>>();
        private readonly Dictionary<int, bool> _calm = new Dictionary<int, bool>();
        private readonly Dictionary<(int enclosureId, string speciesId), bool> _requirementsMet = new Dictionary<(int, string), bool>();

        /// Vuelve a mirar el parque.
        public void Refresh(ParkGrid grid)
        {
            _inside.Clear();
            _calm.Clear();
            _requirementsMet.Clear();
            foreach (var enclosure in grid.Placements.Where(p => p.Item.Kind == ItemKind.Enclosure))
            {
                var inside = grid.ItemsInEnclosure(enclosure.Id).ToList();
                _inside[enclosure.Id] = inside;
                _calm[enclosure.Id] = inside.Any(p => CalmingItems.Contains(p.Item.Id));
            }
        }

        /// Lo que hay dentro del recinto, sin el recinto.
        public IReadOnlyList<PlacedItem> Of(int enclosureId) =>
            _inside.TryGetValue(enclosureId, out var items) ? items : (IReadOnlyList<PlacedItem>)Array.Empty<PlacedItem>();

        /// Si tiene algo que calma a los tímidos.
        public bool IsCalm(int enclosureId) => _calm.TryGetValue(enclosureId, out var calm) && calm;

        /// Si tiene lo que exige la especie; se calcula la primera vez que se pide tras cada cambio del parque.
        public bool RequirementsMet(int enclosureId, SpeciesData species)
        {
            var key = (enclosureId, species.Id);
            if (!_requirementsMet.TryGetValue(key, out var met))
                _requirementsMet[key] = met = EnclosureRules.MissingItems(species, Of(enclosureId)).Count == 0;
            return met;
        }
    }
}
