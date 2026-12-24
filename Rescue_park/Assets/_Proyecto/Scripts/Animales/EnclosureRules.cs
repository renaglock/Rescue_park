using System;
using System.Collections.Generic;
using RescueRanch.Sanctuary;

namespace RescueRanch.Animals
{
    /// Qué recinto acepta a cada especie, cuántos caben y qué objetos exige. La misma regla sirve para alojar
    /// a un animal que llega y para moverlo a otro recinto (RF-10).
    public static class EnclosureRules
    {
        /// El id del recinto más chico que le sirve a una especie con ese mínimo.
        public static string SmallestItem(EnclosureSize minimum) => minimum switch
        {
            EnclosureSize.Medium => "RecintoMediano",
            EnclosureSize.Large => "RecintoGrande",
            EnclosureSize.Aviary => "AviarioMediano",
            _ => "RecintoPequeno"
        };

        /// Si el recinto acepta a la especie por tamaño y tipo: aviario solo para aves, y si no, al menos el mínimo.
        public static bool SizeFits(EnclosureSize minimum, EnclosureSize enclosure)
        {
            if (minimum == EnclosureSize.Aviary || enclosure == EnclosureSize.Aviary) return minimum == enclosure;
            return enclosure >= minimum;
        }

        /// Los ids de los objetos que la especie necesita dentro y faltan (vacío si no falta nada). El agua es un estanque dentro.
        public static List<string> MissingItems(SpeciesData species, IReadOnlyCollection<PlacedItem> itemsInside)
        {
            if (species == null) throw new ArgumentNullException(nameof(species));
            if (itemsInside == null) throw new ArgumentNullException(nameof(itemsInside));
            var ids = new HashSet<string>();
            var hasWater = false;
            var hasTree = false;
            foreach (var item in itemsInside)
            {
                ids.Add(item.Item.Id);
                hasWater |= item.Item.Id == WaterItem; // GDD: la tortuga necesita un estanque (un arroyo no sirve)
                hasTree |= item.Item.Id == TreeItem || item.Item.Id == BigTreeItem;
            }

            var missing = new List<string>();
            foreach (var id in species.RequiredItems)
                if (!ids.Contains(id)) missing.Add(id);
            if (species.NeedsWater && !hasWater) missing.Add(WaterItem);
            if (species.NeedsTree && !hasTree) missing.Add(TreeItem);
            return missing;
        }

        /// Id del estanque; aparece en MissingItems cuando falta dentro.
        public const string WaterItem = "Estanque";

        /// Id del árbol; aparece en MissingItems cuando no hay árbol ni árbol grande dentro.
        public const string TreeItem = "Arbol";

        /// Id del árbol grande, que también cumple con el árbol.
        public const string BigTreeItem = "ArbolGrande";

        /// Si el animal puede vivir en ese recinto (tamaño, tipo, especie y capacidad). others: los animales que ya están ahí, sin contar al que se aloja.
        public static HousingError CanHouse(SpeciesData species, PlacedItem enclosure, IReadOnlyCollection<AnimalState> others,
            IReadOnlyCollection<PlacedItem> itemsInside)
        {
            if (species == null) throw new ArgumentNullException(nameof(species));
            if (others == null) throw new ArgumentNullException(nameof(others));
            if (enclosure == null || enclosure.Item.Kind != ItemKind.Enclosure) return HousingError.NotAnEnclosure;
            if (!SizeFits(species.MinEnclosure, enclosure.Item.EnclosureSize))
                return species.MinEnclosure == EnclosureSize.Aviary || enclosure.Item.EnclosureSize == EnclosureSize.Aviary
                    ? HousingError.WrongType
                    : HousingError.TooSmall;
            foreach (var other in others)
                if (other.speciesId != species.Id) return HousingError.OtherSpecies;
            // Los objetos que exige no bloquean: GDD, sin tierra blanda el conejo "se aburre rápido" (TraitRules.Rates).
            return others.Count >= enclosure.Item.Capacity ? HousingError.Full : HousingError.None;
        }

        /// Aloja al animal (desde la caja de transporte o desde otro recinto de su especie). Si no se puede, no cambia nada.
        public static HousingError House(AnimalState animal, SpeciesData species, PlacedItem enclosure, IReadOnlyCollection<AnimalState> others,
            IReadOnlyCollection<PlacedItem> itemsInside)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (species == null || species.Id != animal.speciesId) throw new ArgumentException("La especie no es la del animal", nameof(species));
            if (enclosure != null && enclosure.Id == animal.enclosureId) return HousingError.None;
            var error = CanHouse(species, enclosure, others, itemsInside);
            if (error == HousingError.None) animal.enclosureId = enclosure.Id;
            return error;
        }

        /// Cuántos animales más caben: lo que la camada puede ocupar.
        public static int FreeSpaces(PlacedItem enclosure, int animalsInside)
        {
            if (enclosure == null || enclosure.Item.Kind != ItemKind.Enclosure) return 0;
            return Math.Max(0, enclosure.Item.Capacity - animalsInside);
        }
    }
}
