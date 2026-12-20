using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueRanch.Sanctuary
{
    /// Rutas de los visitantes: solo caminan por caminos y puentes (nunca dentro de un recinto), desde la entrada del parque,
    /// que tiene que ser camino para que entren. Un destino (recinto, servicio o negocio) tiene acceso si un camino alcanzable toca alguno de sus lados: la puerta del
    /// recinto va en cualquier lado (catálogo).
    public static class ParkPaths
    {
        private static readonly Vector2Int[] Steps = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        /// Si los visitantes pueden pisar la casilla.
        public static bool IsVisitorWalkable(ParkGrid grid, int x, int y) => IsVisitorWalkable(grid, x, y, 0);

        /// Si el objeto necesita que los visitantes lleguen a él: los recintos, los servicios y los negocios, menos el basurero y la
        /// clínica (GDD, "nunca se bloquea el parque", y decisiones.md, 10).
        // shortcut: los servicios se reconocen por su id (ParkServices.IsService); si se agrega un servicio o negocio, pasa a ItemDefinition.Category.
        public static bool NeedsVisitorAccess(ItemDefinition item) => item.Kind == ItemKind.Enclosure || ParkServices.IsService(item);

        /// Si el objeto, colocado en (x, y), tendría un camino desde la entrada que llega a uno de sus lados.
        public static bool WouldHaveAccess(ParkGrid grid, ItemDefinition item, int x, int y, bool[,] reachable = null)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (item == null) throw new ArgumentNullException(nameof(item));
            return HasAccess(grid, new PlacedItem(0, item, x, y, 0), reachable ?? Reachable(grid));
        }

        /// Las casillas a las que se llega a pie desde la entrada. ignoreId: como si ese objeto ya no estuviera (para revisar
        /// si quitarlo corta el paso sin tocar la grilla).
        public static bool[,] Reachable(ParkGrid grid, int ignoreId = 0)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            var seen = new bool[grid.Width, grid.Height];
            var entrance = grid.Entrance;
            if (IsVisitorWalkable(grid, entrance.x, entrance.y, ignoreId)) Search(grid, entrance, seen, null, (x, y) => false, ignoreId);
            return seen;
        }

        /// Los ids de los destinos a los que llegan los visitantes (sin contar ignoreId, ver Reachable).
        public static HashSet<int> AccessibleTargets(ParkGrid grid, int ignoreId = 0)
        {
            var reachable = Reachable(grid, ignoreId);
            var ids = new HashSet<int>();
            foreach (var placed in grid.Placements)
                if (placed.Id != ignoreId && NeedsVisitorAccess(placed.Item) && HasAccess(grid, placed, reachable)) ids.Add(placed.Id);
            return ids;
        }

        /// Si alguna casilla alcanzable toca un lado del objeto.
        public static bool HasAccess(ParkGrid grid, PlacedItem target, bool[,] reachable)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            for (var x = target.X - 1; x <= target.X + target.Item.Width; x++)
                for (var y = target.Y - 1; y <= target.Y + target.Item.Height; y++)
                    if (Touches(target, x, y) && grid.IsInside(x, y) && reachable[x, y]) return true;
            return false;
        }

        /// La ruta más corta por los caminos desde from hasta una casilla junto al destino (incluye las dos puntas), o null.
        public static List<Vector2Int> PathTo(ParkGrid grid, Vector2Int from, PlacedItem target)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            return FindPath(grid, from, (x, y) => Touches(target, x, y));
        }

        /// La ruta más corta por los caminos desde from hasta la primera casilla que cumpla isGoal, o null si no hay.
        public static List<Vector2Int> FindPath(ParkGrid grid, Vector2Int from, Func<int, int, bool> isGoal)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (isGoal == null) throw new ArgumentNullException(nameof(isGoal));
            if (!grid.IsInside(from.x, from.y)) return null;
            var parent = new Vector2Int[grid.Width, grid.Height];
            var goal = Search(grid, from, new bool[grid.Width, grid.Height], parent, isGoal, 0);
            if (goal == null) return null;
            var path = new List<Vector2Int> { goal.Value };
            while (path[path.Count - 1] != from) path.Add(parent[path[path.Count - 1].x, path[path.Count - 1].y]);
            path.Reverse();
            return path;
        }

        // Una casilla vecina (no diagonal) y fuera del objeto.
        private static bool Touches(PlacedItem target, int x, int y)
        {
            var insideX = x >= target.X && x < target.X + target.Item.Width;
            var insideY = y >= target.Y && y < target.Y + target.Item.Height;
            return insideX != insideY && x >= target.X - 1 && x <= target.X + target.Item.Width && y >= target.Y - 1 && y <= target.Y + target.Item.Height;
        }

        private static bool IsVisitorWalkable(ParkGrid grid, int x, int y, int ignoreId)
        {
            if (!grid.IsWalkable(x, y)) return false;
            var cell = grid.GetCell(x, y);
            // Defensa: desde decisiones.md, 4 ningún camino, puente ni arco va dentro de un recinto.
            return cell.EnclosureId == 0 && (ignoreId == 0 || (cell.PlacementId != ignoreId && cell.BridgeId != ignoreId));
        }

        // Búsqueda en anchura por las casillas caminables (en una grilla sin costos da la ruta más corta, como A*). El punto de
        // partida vale aunque ya no sea camino: un visitante que quedó sobre un camino quitado puede salir de ahí.
        private static Vector2Int? Search(ParkGrid grid, Vector2Int start, bool[,] seen, Vector2Int[,] parent, Func<int, int, bool> isGoal, int ignoreId)
        {
            if (!grid.IsInside(start.x, start.y)) return null;
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            seen[start.x, start.y] = true;
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                if (isGoal(cell.x, cell.y)) return cell;
                foreach (var step in Steps)
                {
                    var next = cell + step;
                    if (!grid.IsInside(next.x, next.y) || seen[next.x, next.y] || !IsVisitorWalkable(grid, next.x, next.y, ignoreId)) continue;
                    seen[next.x, next.y] = true;
                    if (parent != null) parent[next.x, next.y] = cell;
                    queue.Enqueue(next);
                }
            }

            return null;
        }
    }
}
