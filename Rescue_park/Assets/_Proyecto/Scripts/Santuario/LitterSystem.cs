using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Core;
using UnityEngine;
using Random = System.Random;

namespace RescueRanch.Sanctuary
{
    /// La basura que los visitantes dejan en los caminos cuando no alcanzan los basureros (GDD, "Necesidades de visitantes"): una por
    /// casilla, y ahí se queda, restando atractivo, hasta que alguien la recoge.
    public sealed class LitterSystem
    {
        private readonly ParkGrid _grid;
        private readonly List<Vector2Int> _pieces = new List<Vector2Int>();
        // Lo que tiene un objeto encima: no se ve ni cuenta, pero vuelve si el objeto se quita o se deshace. No se guarda.
        private readonly List<Vector2Int> _covered = new List<Vector2Int>();

        public LitterSystem(ParkGrid grid) => _grid = grid ?? throw new ArgumentNullException(nameof(grid));

        /// Cayó o se recogió algo.
        public event Action Changed;

        /// Las casillas con basura.
        public IReadOnlyList<Vector2Int> Pieces => _pieces;
        public int Count => _pieces.Count;

        /// Caen amount basuras en caminos por donde pasan los visitantes. Si ya no quedan casillas limpias, el resto no cae.
        public void Drop(int amount, Random random)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (amount == 0) return;
            var clean = CleanPaths();
            var dropped = Math.Min(amount, clean.Count);
            for (var i = 0; i < dropped; i++)
            {
                var at = random.Next(clean.Count);
                _pieces.Add(clean[at]);
                clean.RemoveAt(at);
            }

            if (dropped > 0) Changed?.Invoke();
        }

        /// El conserje recoge amount, empezando por las más viejas.
        public void Sweep(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            amount = Math.Min(amount, _pieces.Count);
            if (amount == 0) return;
            _pieces.RemoveRange(0, amount);
            Changed?.Invoke();
        }

        /// Recoge la de esa casilla; false si no había.
        public bool PickUp(Vector2Int cell)
        {
            if (!_pieces.Remove(cell)) return false;
            Changed?.Invoke();
            return true;
        }

        /// La casilla con basura más cercana a ese punto y a qué distancia, o null si no hay.
        public Vector2Int? Nearest(Vector2 point, out float distance)
        {
            Vector2Int? nearest = null;
            distance = float.PositiveInfinity;
            // for y no foreach: la escena lo mira en cada cuadro.
            for (var i = 0; i < _pieces.Count; i++)
            {
                var away = Vector2.Distance(point, Cells.Center(_pieces[i].x, _pieces[i].y));
                if (away >= distance) continue;
                (nearest, distance) = (_pieces[i], away);
            }

            return nearest;
        }

        /// Cambió el parque: tapa lo que quedó debajo de un objeto y destapa lo que ya no. Construir y deshacer no limpia.
        public void ParkChanged()
        {
            var covered = _pieces.Where(c => !CanLie(c)).ToList();
            var uncovered = _covered.Where(CanLie).ToList();
            if (covered.Count + uncovered.Count == 0) return;
            _pieces.RemoveAll(covered.Contains);
            _covered.RemoveAll(uncovered.Contains);
            _pieces.AddRange(uncovered);
            _covered.AddRange(covered);
            Changed?.Invoke();
        }

        /// Las casillas como x, y seguidas, para el guardado.
        public int[] ToArray() => _pieces.SelectMany(c => new[] { c.x, c.y }).ToArray();

        /// Devuelve cuántos valores se descartaron.
        public int Load(int[] saved)
        {
            _pieces.Clear();
            _covered.Clear();
            if (saved == null) return 0;
            for (var i = 0; i + 1 < saved.Length; i += 2)
            {
                var cell = new Vector2Int(saved[i], saved[i + 1]);
                if (CanLie(cell) && !_pieces.Contains(cell)) _pieces.Add(cell);
            }

            return saved.Length - 2 * _pieces.Count;
        }

        private List<Vector2Int> CleanPaths()
        {
            var reachable = ParkPaths.Reachable(_grid);
            var dirty = new HashSet<Vector2Int>(_pieces);
            var clean = new List<Vector2Int>();
            for (var x = 0; x < _grid.Width; x++)
                for (var y = 0; y < _grid.Height; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (reachable[x, y] && cell != _grid.Entrance && !dirty.Contains(cell)) clean.Add(cell);
                }

            return clean;
        }

        private bool CanLie(Vector2Int cell)
        {
            if (!_grid.IsOpen(cell.x, cell.y)) return false;
            var content = _grid.GetCell(cell.x, cell.y);
            return _grid.IsWalkable(cell.x, cell.y) || (content.EnclosureId == 0 && content.PlacementId == 0);
        }
    }
}
