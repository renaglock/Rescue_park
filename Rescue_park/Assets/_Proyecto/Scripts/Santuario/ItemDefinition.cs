using System;

namespace RescueRanch.Sanctuary
{
    // Datos de un objeto del catálogo que necesita la grilla.
    public class ItemDefinition
    {
        public ItemDefinition(string id, int cost, float attractiveness, int width, int height, ItemKind kind)
        {
            if (width < 1 || height < 1) throw new ArgumentOutOfRangeException(nameof(width), "El tamaño mínimo es 1x1");
            if (cost < 0) throw new ArgumentOutOfRangeException(nameof(cost));
            Id = id;
            Cost = cost;
            Attractiveness = attractiveness;
            Width = width;
            Height = height;
            Kind = kind;
        }

        public string Id { get; }
        public int Cost { get; }
        public float Attractiveness { get; }
        public int Width { get; }
        public int Height { get; }
        public ItemKind Kind { get; }
    }
}
