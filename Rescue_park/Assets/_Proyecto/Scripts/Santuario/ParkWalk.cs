using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueRanch.Sanctuary
{
    /// Por dónde camina el jugador en el parque: lo construido y el agua no se atraviesan, y a un recinto se entra por su puerta.
    /// Los visitantes tienen sus propias reglas (ParkPaths).
    public sealed class ParkWalk
    {
        // Un cuadro largo se camina en pasos más cortos que una casilla: si no, se saltaría una cerca.
        private const float MaxStep = 0.25f;

        // Lo que está a ras de suelo y se pisa.
        // shortcut: se reconocen por su id, si se agrega otro objeto que se pisa pasa a ser un campo de ItemData.
        private static readonly HashSet<string> Flat = new HashSet<string> { "Flores", "Hongos", "TierraBlanda", "CharcoDeBarro" };

        private readonly ParkGrid _grid;
        private IReadOnlyList<Rect> _obstacles = Array.Empty<Rect>();

        public ParkWalk(ParkGrid grid) => _grid = grid ?? throw new ArgumentNullException(nameof(grid));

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
