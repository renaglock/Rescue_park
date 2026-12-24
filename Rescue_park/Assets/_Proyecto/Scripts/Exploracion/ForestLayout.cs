using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueRanch.Exploration
{
    /// Reparte los árboles del bosque cerrado: juntos en la orilla de lo que se camina, más sueltos adentro, sin hileras, y con
    /// matorrales bajos delante de lo que se recoge, se rescata o se pisa. Con el mismo mapa sale siempre lo mismo.
    public static class ForestLayout
    {
        // Un árbol alto tapa las 2 casillas de atrás y las de los lados.
        private const int CoveredRows = 2;

        // De cada 100 árboles, hasta dónde llega cada tipo.
        private static readonly (int upTo, TreeKind kind)[] Mix =
        {
            (42, TreeKind.Pine), (66, TreeKind.TallPine), (80, TreeKind.YoungPine), (94, TreeKind.Leafy), (100, TreeKind.Araucaria)
        };

        /// Los árboles del mapa y de margin casillas a su alrededor.
        public static List<(Vector2Int cell, TreeKind kind)> Plant(ZoneMap map, int margin)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            if (margin < 0) throw new ArgumentOutOfRangeException(nameof(margin));
            var (edge, inside) = (new List<Vector2Int>(), new List<Vector2Int>());
            for (var x = -margin; x < map.Width + margin; x++)
                for (var y = -margin; y < map.Height + margin; y++)
                    if (map[x, y] == ZoneMap.Tree && !map.IsPath(x, y)) (IsEdge(map, x, y) ? edge : inside).Add(new Vector2Int(x, y));
            var used = new HashSet<Vector2Int>();
            Pick(edge, used, false);
            Pick(inside, used, true);
            var trees = new List<(Vector2Int cell, TreeKind kind)>();
            foreach (var cell in used) trees.Add((cell, KindAt(map, cell)));
            return trees;
        }

        /// Si desde esa casilla cerrada se toca una que se camina.
        public static bool IsEdge(ZoneMap map, int x, int y) =>
            map.IsWalkable(x, y - 1, true) || map.IsWalkable(x, y + 1, true) || map.IsWalkable(x - 1, y, true) || map.IsWalkable(x + 1, y, true);

        /// Un número revuelto y siempre igual para esa casilla.
        public static int Scramble(Vector2Int cell)
        {
            unchecked
            {
                var h = (uint)cell.x * 73856093u ^ (uint)cell.y * 19349663u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return (int)((h ^ (h >> 16)) & 0x7fffffff);
            }
        }

        // En un orden revuelto, cada casilla se planta si no tiene un vecino ya plantado (loose: tampoco en diagonal).
        private static void Pick(List<Vector2Int> cells, HashSet<Vector2Int> used, bool loose)
        {
            cells.Sort((a, b) => Scramble(a).CompareTo(Scramble(b)));
            foreach (var cell in cells)
                if (!HasNeighbor(cell, used, loose)) used.Add(cell);
        }

        private static bool HasNeighbor(Vector2Int cell, HashSet<Vector2Int> used, bool diagonals)
        {
            for (var dx = -1; dx <= 1; dx++)
                for (var dy = -1; dy <= 1; dy++)
                    if ((diagonals || dx == 0 || dy == 0) && used.Contains(cell + new Vector2Int(dx, dy))) return true;
            return false;
        }

        private static TreeKind KindAt(ZoneMap map, Vector2Int cell)
        {
            if (WouldCover(map, cell)) return TreeKind.Thicket;
            var roll = Scramble(cell + new Vector2Int(17, 31)) % 100;
            foreach (var (upTo, kind) in Mix)
                if (roll < upTo) return kind;
            return TreeKind.Pine;
        }

        private static bool WouldCover(ZoneMap map, Vector2Int cell)
        {
            for (var dy = 1; dy <= CoveredRows; dy++)
                for (var dx = -1; dx <= 1; dx++)
                {
                    var (x, y) = (cell.x + dx, cell.y + dy);
                    if (map.IsInUse(x, y) || (dy == 1 && map.IsPath(x, y))) return true;
                }

            return false;
        }
    }
}
