using System;
using System.Collections.Generic;
using RescueRanch.Core;

namespace RescueRanch.Sanctuary
{
    // Modo edición: colocar, quitar y deshacer, con el cobro y la devolución de monedas.
    public class ParkEditor
    {
        private readonly ParkGrid _grid;
        private readonly Wallet _wallet;
        private readonly Stack<EditAction> _history = new Stack<EditAction>();

        public event Action<PlacedItem> ItemPlaced;
        public event Action<PlacedItem> ItemRemoved;

        public ParkEditor(ParkGrid grid, Wallet wallet)
        {
            _grid = grid;
            _wallet = wallet;
        }

        public bool CanUndo => _history.Count > 0;

        // Lo mismo que decide Place: verde si devuelve None, rojo con el motivo si no.
        public EditError Preview(ItemDefinition item, int x, int y) => _grid.Validate(item, x, y, _wallet.Coins);

        public EditError Place(ItemDefinition item, int x, int y)
        {
            var error = Preview(item, x, y);
            if (error != EditError.None) return error;
            var placed = _grid.Place(item, x, y, item.Cost);
            _wallet.TrySpend(item.Cost); // Validate ya confirmó que alcanza.
            _history.Push(new EditAction(true, placed));
            ItemPlaced?.Invoke(placed);
            return EditError.None;
        }

        public EditError RemoveAt(int x, int y)
        {
            var placed = _grid.GetPlacementAt(x, y);
            return placed == null ? EditError.NothingToRemove : Remove(placed.Id);
        }

        public EditError Remove(int placementId)
        {
            var error = _grid.CanRemove(placementId);
            if (error != EditError.None) return error;
            var removed = _grid.Remove(placementId);
            _wallet.Add(removed.PaidCost);
            _history.Push(new EditAction(false, removed));
            ItemRemoved?.Invoke(removed);
            return EditError.None;
        }

        public bool Undo()
        {
            if (_history.Count == 0) return false;
            var action = _history.Peek();
            var item = action.Item;
            if (action.WasPlacement)
            {
                if (_grid.CanRemove(item.Id) != EditError.None) return false;
                _grid.Remove(item.Id);
                _wallet.Add(item.PaidCost);
                _history.Pop();
                ItemRemoved?.Invoke(item);
                return true;
            }

            // Con la pila en orden esto siempre se cumple; se revisa igual para no dejar monedas negativas.
            if (_wallet.Coins < item.PaidCost || _grid.Validate(item.Item, item.X, item.Y, int.MaxValue) != EditError.None) return false;
            var restored = _grid.Place(item.Item, item.X, item.Y, item.PaidCost, item.Id);
            _wallet.TrySpend(item.PaidCost);
            _history.Pop();
            ItemPlaced?.Invoke(restored);
            return true;
        }

        // Se llama al salir del modo edición: lo hecho queda firme.
        public void ClearHistory() => _history.Clear();
    }
}
