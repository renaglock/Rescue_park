using System.Collections.Generic;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.View
{
    /// Dónde van los postes de la cerca de un recinto y su puerta. Los postes van en las esquinas de las casillas del borde,
    /// unidos por travesaños (conexiones N=1, E=2, S=4, O=8, como tiles/cerca). C# puro, para probarlo.
    public static class EnclosureFence
    {
        public const int North = 1, East = 2, South = 4, West = 8;

        /// La puerta: el tramo de cerca entre dos postes vecinos.
        public readonly struct GateSpot
        {
            public GateSpot(Vector2Int from, Vector2Int to)
            {
                From = from;
                To = to;
            }

            /// El poste de la izquierda o de abajo.
            public Vector2Int From { get; }
            public Vector2Int To { get; }
            public bool Horizontal => From.y == To.y;
            public Vector2 Center => (Vector2)(From + To) / 2f;
        }

        /// El tramo que da a un camino de afuera (abajo, izquierda, derecha y arriba, en ese orden), o abajo al centro.
        public static GateSpot Gate(ParkGrid grid, PlacedItem enclosure)
        {
            int x0 = enclosure.X, y0 = enclosure.Y, w = enclosure.Item.Width, h = enclosure.Item.Height;
            bool Path(int x, int y) => grid.IsInside(x, y) && grid.GetCell(x, y).Content == CellContent.Path;
            for (var i = 0; i < w; i++)
                if (Path(x0 + i, y0 - 1)) return new GateSpot(new Vector2Int(x0 + i, y0), new Vector2Int(x0 + i + 1, y0));
            for (var j = 0; j < h; j++)
                if (Path(x0 - 1, y0 + j)) return new GateSpot(new Vector2Int(x0, y0 + j), new Vector2Int(x0, y0 + j + 1));
            for (var j = 0; j < h; j++)
                if (Path(x0 + w, y0 + j)) return new GateSpot(new Vector2Int(x0 + w, y0 + j), new Vector2Int(x0 + w, y0 + j + 1));
            for (var i = 0; i < w; i++)
                if (Path(x0 + i, y0 + h)) return new GateSpot(new Vector2Int(x0 + i, y0 + h), new Vector2Int(x0 + i + 1, y0 + h));
            return new GateSpot(new Vector2Int(x0 + w / 2, y0), new Vector2Int(x0 + w / 2 + 1, y0));
        }

        /// Cada poste del borde con sus travesaños; los dos postes de la puerta no se unen entre sí.
        public static IEnumerable<(Vector2Int point, int mask)> Posts(PlacedItem enclosure, GateSpot gate)
        {
            int x0 = enclosure.X, y0 = enclosure.Y, x1 = x0 + enclosure.Item.Width, y1 = y0 + enclosure.Item.Height;
            for (var x = x0; x <= x1; x++)
                for (var y = y0; y <= y1; y++)
                {
                    var side = x == x0 || x == x1;
                    var edge = y == y0 || y == y1;
                    if (!side && !edge) continue;
                    var p = new Vector2Int(x, y);
                    var mask = 0;
                    if (side && y < y1 && !IsGate(gate, p, new Vector2Int(x, y + 1))) mask |= North;
                    if (side && y > y0 && !IsGate(gate, p, new Vector2Int(x, y - 1))) mask |= South;
                    if (edge && x < x1 && !IsGate(gate, p, new Vector2Int(x + 1, y))) mask |= East;
                    if (edge && x > x0 && !IsGate(gate, p, new Vector2Int(x - 1, y))) mask |= West;
                    yield return (p, mask);
                }
        }

        private static bool IsGate(GateSpot gate, Vector2Int a, Vector2Int b) => (gate.From == a && gate.To == b) || (gate.From == b && gate.To == a);
    }
}
