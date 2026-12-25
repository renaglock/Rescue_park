using System;
using UnityEngine;

namespace RescueRanch.View
{
    /// El autotile "blob" de 47 piezas del camino y del agua (herramientas/arte/semilla/tiles/blob.json): cada casilla mira a
    /// sus 8 vecinas y elige la pieza que dibuja sus bordes.
    public static class BlobTiles
    {
        public const int North = 1, NorthEast = 2, East = 4, SouthEast = 8, South = 16, SouthWest = 32, West = 64, NorthWest = 128;
        /// La pieza rodeada por todos lados.
        public const int Full = 255;

        // La máscara de cada pieza, en el orden de la hoja.
        private static readonly int[] Order =
        {
            0, 1, 4, 5, 7, 16, 17, 20, 21, 23, 28, 29, 31, 64, 65, 68, 69, 71, 80, 81, 84, 85, 87, 92, 93, 95, 112, 113, 116, 117, 119, 124, 125, 127,
            193, 197, 199, 209, 213, 215, 221, 223, 241, 245, 247, 253, 255
        };

        /// Cuántas piezas tiene el conjunto.
        public static int Count => Order.Length;

        /// La máscara de una casilla según qué vecinas son del mismo tipo (norte es hacia arriba). Una diagonal solo cuenta si
        /// cuentan sus dos lados.
        public static int Mask(Func<int, int, bool> same, int x, int y)
        {
            bool n = same(x, y + 1), e = same(x + 1, y), s = same(x, y - 1), w = same(x - 1, y);
            var mask = (n ? North : 0) | (e ? East : 0) | (s ? South : 0) | (w ? West : 0);
            if (n && e && same(x + 1, y + 1)) mask |= NorthEast;
            if (s && e && same(x + 1, y - 1)) mask |= SouthEast;
            if (s && w && same(x - 1, y - 1)) mask |= SouthWest;
            if (n && w && same(x - 1, y + 1)) mask |= NorthWest;
            return mask;
        }

        /// La escala que dibuja la pieza en espejo sin cortar sus uniones: de lado a lado si sigue igual hacia el este y el oeste, de
        /// arriba a abajo si sigue igual hacia el norte y el sur, y 1 si no se puede.
        public static Vector3 Mirror(int mask)
        {
            bool Same(int a, int b) => (mask & a) != 0 == ((mask & b) != 0);
            if ((mask & East) != 0 && Same(East, West) && Same(NorthEast, NorthWest) && Same(SouthEast, SouthWest)) return new Vector3(-1f, 1f, 1f);
            return (mask & North) != 0 && Same(North, South) && Same(NorthEast, SouthEast) && Same(NorthWest, SouthWest) ? new Vector3(1f, -1f, 1f) : Vector3.one;
        }

        /// La posición de la pieza en la hoja.
        public static int Index(int mask)
        {
            var index = Array.IndexOf(Order, mask);
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(mask), $"La máscara {mask} tiene una diagonal sin sus dos lados");
            return index;
        }
    }
}
