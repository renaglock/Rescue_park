using System.Collections.Generic;
using UnityEngine;

namespace RescueRanch.Sanctuary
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

            /// Si la puerta está justo entre esas dos casillas vecinas.
            public bool Joins(Vector2Int a, Vector2Int b) =>
                Horizontal ? a.x == From.x && b.x == From.x && Mathf.Max(a.y, b.y) == From.y && Mathf.Abs(a.y - b.y) == 1
                    : a.y == From.y && b.y == From.y && Mathf.Max(a.x, b.x) == From.x && Mathf.Abs(a.x - b.x) == 1;
        }

        /// El tramo por el que se puede entrar: el primero que da a un camino (abajo, izquierda, derecha y arriba, en ese orden), o
        /// abajo al centro, o cualquier otro. Si todos están tapados por adentro o por afuera, da a un camino o queda abajo al centro.
        public static GateSpot Gate(ParkGrid grid, PlacedItem enclosure)
        {
            var sides = 2 * (enclosure.Item.Width + enclosure.Item.Height);
            int open = -1, path = -1;
            for (var i = 0; i < sides; i++)
            {
                var (_, inside, outside) = Side(enclosure, i);
                var facesPath = grid.IsInside(outside.x, outside.y) && grid.GetCell(outside.x, outside.y).Content == CellContent.Path;
                var isOpen = CanEnter(grid, inside, outside);
                if (facesPath && isOpen) return Side(enclosure, i).gate;
                if (facesPath && path < 0) path = i;
                if (isOpen && open < 0) open = i;
            }

            var middle = Side(enclosure, enclosure.Item.Width / 2);
            if (CanEnter(grid, middle.inside, middle.outside)) return middle.gate;
            return open >= 0 ? Side(enclosure, open).gate : path >= 0 ? Side(enclosure, path).gate : middle.gate;
        }

        // Una puerta que da a otro recinto o al terreno cerrado no sirve para entrar.
        private static bool CanEnter(ParkGrid grid, Vector2Int inside, Vector2Int outside)
        {
            if (!ParkWalk.IsFree(grid, inside.x, inside.y) || !ParkWalk.IsFree(grid, outside.x, outside.y)) return false;
            // Debajo de la grilla está el patio, que se camina.
            if (outside.y < 0) return true;
            return grid.IsOpen(outside.x, outside.y) && grid.GetCell(outside.x, outside.y).EnclosureId == 0;
        }

        // El tramo número i del borde (abajo, izquierda, derecha y arriba), con la casilla de adentro y la de afuera.
        private static (GateSpot gate, Vector2Int inside, Vector2Int outside) Side(PlacedItem enclosure, int i)
        {
            int x = enclosure.X, y = enclosure.Y, w = enclosure.Item.Width, h = enclosure.Item.Height;
            if (i < w) return Horizontal(x + i, y, y, y - 1);
            i -= w;
            if (i < h) return Vertical(x, y + i, x, x - 1);
            i -= h;
            return i < h ? Vertical(x + w, y + i, x + w - 1, x + w) : Horizontal(x + i - h, y + h, y + h - 1, y + h);
        }

        private static (GateSpot, Vector2Int, Vector2Int) Horizontal(int x, int fence, int inside, int outside) =>
            (new GateSpot(new Vector2Int(x, fence), new Vector2Int(x + 1, fence)), new Vector2Int(x, inside), new Vector2Int(x, outside));

        private static (GateSpot, Vector2Int, Vector2Int) Vertical(int fence, int y, int inside, int outside) =>
            (new GateSpot(new Vector2Int(fence, y), new Vector2Int(fence, y + 1)), new Vector2Int(inside, y), new Vector2Int(outside, y));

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
