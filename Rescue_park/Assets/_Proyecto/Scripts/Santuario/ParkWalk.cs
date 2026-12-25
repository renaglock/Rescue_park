using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueRanch.Sanctuary
{
    /// Por dónde camina el jugador en el parque: lo construido y el agua no se atraviesan, y a un recinto se entra por su puerta.
    /// Los vecinos rodean con Route; los visitantes tienen sus propias reglas (ParkPaths).
    public sealed class ParkWalk
    {
        // Un cuadro largo se camina en pasos más cortos que una casilla: si no, se saltaría una cerca.
        private const float MaxStep = 0.25f;

        // Lo que está a ras de suelo y se pisa.
        // shortcut: se reconocen por su id, si se agrega otro objeto que se pisa pasa a ser un campo de ItemData.
        private static readonly HashSet<string> Flat = new HashSet<string> { "Flores", "Hongos", "TierraBlanda", "CharcoDeBarro" };

        private static readonly Vector2Int[] Sides = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        private readonly ParkGrid _grid;
        private IReadOnlyList<Rect> _obstacles = Array.Empty<Rect>();

        public ParkWalk(ParkGrid grid) => _grid = grid ?? throw new ArgumentNullException(nameof(grid));

        /// Cambia cuando cambia lo construido (ParkGrid.Revision).
        public int Revision => _grid.Revision;

        /// Lo sólido que no está en la grilla: la carpa, la reja vieja y lo demás del patio.
        public void SetObstacles(IReadOnlyList<Rect> obstacles) => _obstacles = obstacles ?? throw new ArgumentNullException(nameof(obstacles));

        /// Si el objeto está a ras de suelo y se camina encima.
        public static bool IsWalkedOver(ItemDefinition item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            return Flat.Contains(item.Id);
        }

        /// Si ningún objeto ni agua ocupa la casilla (las cercas de los recintos van entre casillas). Fuera de la grilla no hay nada.
        public static bool IsFree(ParkGrid grid, int x, int y, bool frozen = false)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (!grid.IsInside(x, y)) return true;
            var cell = grid.GetCell(x, y);
            if (cell.BridgeId != 0) return true;
            if (cell.Content == CellContent.Water) return frozen;
            return cell.Content != CellContent.Object || IsWalkedOver(grid.GetPlacement(cell.PlacementId).Item);
        }

        /// A dónde llega quien va de from a to: contra un obstáculo sigue de lado. frozen: el agua es hielo y se cruza (decisión 23).
        /// Quien quedó debajo de algo recién construido puede salir, pero no por encima de una cerca.
        public Vector2 Slide(Vector2 from, Vector2 to, bool frozen)
        {
            var steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, to) / MaxStep));
            var step = (to - from) / steps;
            for (var i = 0; i < steps; i++)
            {
                from = Advance(from, new Vector2(step.x, 0f), frozen);
                from = Advance(from, new Vector2(0f, step.y), frozen);
            }

            return from;
        }

        /// Si ahí no se puede estar parado: algo construido o del patio lo ocupa.
        public bool IsBlocked(Vector2 point) => !Fits(point, false);

        /// Por dónde ir de from a to rodeando lo construido, de casilla en casilla; si no se llega, hasta lo más cerca que se pueda.
        public List<Vector2> Route(Vector2 from, Vector2 to)
        {
            Vector2Int start = Core.Cells.At(_grid.ClampToOpenLand(from)), goal = Core.Cells.At(_grid.ClampToOpenLand(to));
            var parent = new Dictionary<Vector2Int, Vector2Int> { { start, start } };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            var (best, bestDistance) = (start, IsBlocked(Center(start)) ? float.MaxValue : Vector2.Distance(Center(start), to));
            // Si construyeron sobre él, la casilla donde está no sirve de llegada: sigue buscando.
            while (queue.Count > 0 && (best != goal || IsBlocked(Center(best))))
            {
                var cell = queue.Dequeue();
                foreach (var side in Sides)
                {
                    var next = cell + side;
                    if (parent.ContainsKey(next) || !CanGo(Center(cell), Center(next))) continue;
                    parent.Add(next, cell);
                    queue.Enqueue(next);
                    var distance = Vector2.Distance(Center(next), to);
                    if (distance < bestDistance && !IsBlocked(Center(next))) (best, bestDistance) = (next, distance);
                }
            }

            var route = new List<Vector2>();
            for (var cell = best; cell != start; cell = parent[cell]) route.Add(Center(cell));
            // Al centro de su casilla primero, para no cortar una esquina.
            if (!IsBlocked(Center(start))) route.Add(Center(start));
            route.Reverse();
            if (!IsBlocked(to) && CanGo(route.Count > 0 ? route[route.Count - 1] : from, to)) route.Add(to);
            return route;
        }

        /// Si en línea recta se llega sin chocar.
        public bool CanGo(Vector2 from, Vector2 to) => Vector2.Distance(Slide(from, to, false), to) < 0.01f;

        private static Vector2 Center(Vector2Int cell) => Core.Cells.Center(cell.x, cell.y);

        private Vector2 Advance(Vector2 from, Vector2 step, bool frozen)
        {
            var to = _grid.ClampToOpenLand(from + step);
            if (!Fits(from, frozen))
            {
                // Debajo de algo se camina libre. Si la cerca quedó entre los pies, sale hacia cualquier lado.
                if (EnclosureAt(Left(from)) != EnclosureAt(Right(from))) return to;
            }
            else if (!Fits(to, frozen)) return from;

            return Crosses(Left(from), Left(to)) && Crosses(Right(from), Right(to)) ? to : from;
        }

        private bool Fits(Vector2 point, bool frozen)
        {
            Vector2Int left = Left(point), right = Right(point);
            if (!IsFree(_grid, left.x, left.y, frozen) || !IsFree(_grid, right.x, right.y, frozen) || !Crosses(left, right)) return false;
            for (var i = 0; i < _obstacles.Count; i++)
            {
                var o = _obstacles[i];
                if (point.x + Core.Cells.FootHalfWidth > o.xMin && point.x - Core.Cells.FootHalfWidth < o.xMax && point.y >= o.yMin && point.y < o.yMax) return false;
            }

            return true;
        }

        private static Vector2Int Left(Vector2 point) => Core.Cells.At(point + Vector2.left * Core.Cells.FootHalfWidth);

        private static Vector2Int Right(Vector2 point) => Core.Cells.At(point + Vector2.right * Core.Cells.FootHalfWidth);

        // Si se pasa de una casilla a la de al lado: entre dos recintos, o entre uno y afuera, solo por una puerta. Dos recintos
        // pegados tienen cada uno su cerca, y habría que tener puerta en las dos.
        private bool Crosses(Vector2Int a, Vector2Int b)
        {
            if (a == b) return true;
            int from = EnclosureAt(a), to = EnclosureAt(b);
            return from == to || (OpensBetween(from, a, b) && OpensBetween(to, a, b));
        }

        private int EnclosureAt(Vector2Int cell) => _grid.IsInside(cell.x, cell.y) ? _grid.GetCell(cell.x, cell.y).EnclosureId : 0;

        private bool OpensBetween(int enclosureId, Vector2Int a, Vector2Int b) =>
            enclosureId == 0 || EnclosureFence.Gate(_grid, _grid.GetPlacement(enclosureId)).Joins(a, b);
    }
}
