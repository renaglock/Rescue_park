using System;
using System.Collections.Generic;
using System.Linq;

namespace RescueRanch.Sanctuary
{
    // La grilla del parque. Validate es la única regla de colocación: la usan la vista previa,
    // la colocación y la carga de la partida.
    public class ParkGrid
    {
        private readonly Cell[,] _cells;
        private readonly Dictionary<int, PlacedItem> _placements = new Dictionary<int, PlacedItem>();
        private int _nextId = 1;

        public ParkGrid(int width, int height)
        {
            if (width < 1 || height < 1) throw new ArgumentOutOfRangeException(nameof(width));
            Width = width;
            Height = height;
            _cells = new Cell[width, height];
        }

        public int Width { get; }
        public int Height { get; }

        // Ordenados por id, para que el guardado y las comparaciones sean estables.
        public IEnumerable<PlacedItem> Placements => _placements.Values.OrderBy(p => p.Id);

        public bool IsInside(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public Cell GetCell(int x, int y) => _cells[x, y];

        public PlacedItem GetPlacement(int id) => _placements.TryGetValue(id, out var p) ? p : null;

        // Lo que se quitaría al tocar la casilla: primero el objeto y, si no hay, su recinto.
        public PlacedItem GetPlacementAt(int x, int y)
        {
            if (!IsInside(x, y)) return null;
            var cell = _cells[x, y];
            return GetPlacement(cell.PlacementId != 0 ? cell.PlacementId : cell.EnclosureId);
        }

        public IEnumerable<PlacedItem> ItemsInEnclosure(int enclosureId)
        {
            return Placements.Where(p => p.Item.Kind != ItemKind.Enclosure && _cells[p.X, p.Y].EnclosureId == enclosureId);
        }

        public EditError Validate(ItemDefinition item, int x, int y, int coins)
        {
            if (x < 0 || y < 0 || x + item.Width > Width || y + item.Height > Height) return EditError.OutOfBounds;

            var occupied = false;
            var water = false;
            var crossesFence = false;
            var enclosure = _cells[x, y].EnclosureId;
            for (var cx = x; cx < x + item.Width; cx++)
            for (var cy = y; cy < y + item.Height; cy++)
            {
                var cell = _cells[cx, cy];
                if (cell.Content == CellContent.Object || cell.Content == CellContent.Path) occupied = true;
                else if (cell.Content == CellContent.Water) water = true;

                // Un recinto no pisa otro; un objeto queda todo adentro o todo afuera de un recinto.
                if (item.Kind == ItemKind.Enclosure) occupied |= cell.EnclosureId != 0;
                else crossesFence |= cell.EnclosureId != enclosure;
            }

            if (occupied) return EditError.Occupied;
            if (water) return EditError.Water;
            if (crossesFence) return EditError.CrossesFence;
            if (coins < item.Cost) return EditError.NotEnoughCoins;
            return EditError.None;
        }

        // Coloca sin cobrar: las monedas las maneja ParkEditor. id > 0 solo al deshacer o al cargar.
        public PlacedItem Place(ItemDefinition item, int x, int y, int paidCost, int id = 0)
        {
            var error = Validate(item, x, y, int.MaxValue);
            if (error != EditError.None) throw new InvalidOperationException($"No se puede colocar {item.Id} en ({x},{y}): {error}");
            if (id <= 0) id = _nextId;
            if (_placements.ContainsKey(id)) throw new InvalidOperationException($"El id {id} ya existe");
            _nextId = Math.Max(_nextId, id + 1);

            var placed = new PlacedItem(id, item, x, y, paidCost);
            _placements.Add(id, placed);
            SetCells(placed, true);
            return placed;
        }

        public EditError CanRemove(int id)
        {
            var placed = GetPlacement(id);
            if (placed == null) return EditError.NothingToRemove;
            if (placed.Item.Kind == ItemKind.Enclosure && ItemsInEnclosure(id).Any()) return EditError.EnclosureNotEmpty;
            return EditError.None;
        }

        public PlacedItem Remove(int id)
        {
            var error = CanRemove(id);
            if (error != EditError.None) throw new InvalidOperationException($"No se puede quitar {id}: {error}");
            var placed = _placements[id];
            _placements.Remove(id);
            SetCells(placed, false);
            return placed;
        }

        private void SetCells(PlacedItem placed, bool add)
        {
            for (var cx = placed.X; cx < placed.X + placed.Item.Width; cx++)
            for (var cy = placed.Y; cy < placed.Y + placed.Item.Height; cy++)
            {
                ref var cell = ref _cells[cx, cy];
                if (placed.Item.Kind == ItemKind.Enclosure)
                {
                    cell.EnclosureId = add ? placed.Id : 0;
                    continue;
                }

                cell.PlacementId = add ? placed.Id : 0;
                cell.Content = !add ? CellContent.Ground
                    : placed.Item.Kind == ItemKind.Path ? CellContent.Path
                    : placed.Item.Kind == ItemKind.Water ? CellContent.Water
                    : CellContent.Object;
            }
        }
    }
}
