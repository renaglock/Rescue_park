using System;
using RescueRanch.Animals;

namespace RescueRanch.Sanctuary
{
    /// Datos de un objeto del catálogo que necesita la grilla.
    public class ItemDefinition
    {
        /// Definición con sus datos; falla si el id falta o el tamaño o el costo no tienen sentido. Sin categoría cuenta como
        /// decoración (solo en las pruebas: el catálogo siempre la trae).
        public ItemDefinition(string id, int cost, float attractiveness, int width, int height, ItemKind kind, bool countsAsPath = false, int maxPerPark = 0, int level = 1,
            EnclosureSize enclosureSize = EnclosureSize.Small, int capacity = 0, ItemCategory category = ItemCategory.Decoration, bool isGift = false)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("El objeto necesita un id", nameof(id));
            if (width < 1 || height < 1) throw new ArgumentOutOfRangeException(nameof(width), "El tamaño mínimo es 1x1");
            if (cost < 0) throw new ArgumentOutOfRangeException(nameof(cost));
            Id = id;
            Cost = isGift ? 0 : cost;
            Attractiveness = attractiveness;
            Width = width;
            Height = height;
            Kind = kind;
            CountsAsPath = countsAsPath;
            if (maxPerPark < 0) throw new ArgumentOutOfRangeException(nameof(maxPerPark));
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
            MaxPerPark = maxPerPark;
            Level = level;
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            EnclosureSize = enclosureSize;
            Capacity = kind == ItemKind.Enclosure ? capacity : 0;
            Category = category;
            IsGift = isGift;
        }

        public string Id { get; }
        public int Cost { get; }
        public float Attractiveness { get; }
        public int Width { get; }
        public int Height { get; }
        public ItemKind Kind { get; }

        /// Los visitantes pueden pasar por encima o por debajo (puente, arco de flores).
        public bool CountsAsPath { get; }

        /// Cuántos puede haber en el parque; 0 = sin límite (la clínica y la entrada decorada, 1).
        public int MaxPerPark { get; }

        /// Nivel del parque en que se desbloquea.
        public int Level { get; }
        /// Tamaño del recinto (solo recintos).
        public EnclosureSize EnclosureSize { get; }
        /// Cuántos animales de una especie caben; 0 si no es un recinto.
        public int Capacity { get; }
        /// Pestaña del catálogo.
        public ItemCategory Category { get; }
        /// Regalo de amistad: no se vende, se coloca desde el inventario y nunca cuesta monedas (decisiones.md, 12).
        public bool IsGift { get; }

        /// Si puede ir dentro de un recinto: el agua y los objetos de cuidado, juguetes, naturaleza y decoración, menos lo que
        /// cuenta como camino, como el arco de flores (decisiones.md, 4).
        public bool GoesInsideEnclosures => Kind == ItemKind.Water || (Kind == ItemKind.Object && !CountsAsPath
            && (Category == ItemCategory.EnclosuresAndCare || Category == ItemCategory.Toys || Category == ItemCategory.Nature
                || Category == ItemCategory.Decoration));
    }
}
