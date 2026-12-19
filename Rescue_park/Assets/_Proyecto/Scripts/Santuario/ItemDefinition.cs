using System;

namespace RescueRanch.Sanctuary
{
    /// Datos de un objeto del catálogo que necesita la grilla.
    public class ItemDefinition
    {
        /// Definición con sus datos; falla si el id falta o el tamaño o el costo no tienen sentido.
        public ItemDefinition(string id, int cost, float attractiveness, int width, int height, ItemKind kind, bool countsAsPath = false, int maxPerPark = 0, int level = 1)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("El objeto necesita un id", nameof(id));
            if (width < 1 || height < 1) throw new ArgumentOutOfRangeException(nameof(width), "El tamaño mínimo es 1x1");
            if (cost < 0) throw new ArgumentOutOfRangeException(nameof(cost));
            Id = id;
            Cost = cost;
            Attractiveness = attractiveness;
            Width = width;
            Height = height;
            Kind = kind;
            CountsAsPath = countsAsPath;
            if (maxPerPark < 0) throw new ArgumentOutOfRangeException(nameof(maxPerPark));
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
            MaxPerPark = maxPerPark;
            Level = level;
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
    }
}
