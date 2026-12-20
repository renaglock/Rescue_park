using System;
using System.Collections.Generic;
using RescueRanch.Core;

namespace RescueRanch.Sanctuary
{
    /// Modo edición: colocar, mover, quitar y deshacer, con el cobro y la devolución de monedas.
    public class ParkEditor
    {
        private readonly ParkGrid _grid;
        private readonly Wallet _wallet;
        private readonly Stack<EditAction> _history = new Stack<EditAction>();
        private readonly List<(PlacedItem from, PlacedItem to)> _moved = new List<(PlacedItem from, PlacedItem to)>();

        public event Action<PlacedItem> ItemPlaced;
        public event Action<PlacedItem> ItemRemoved;
        /// Cada pieza movida, con su lugar viejo y el nuevo (un recinto publica también lo de adentro).
        public event Action<PlacedItem, PlacedItem> ItemMoved;

        /// Editor sobre esa grilla y esas monedas.
        public ParkEditor(ParkGrid grid, Wallet wallet)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
        }

        /// Responde si un recinto tiene animales; lo conecta quien sabe dónde vive cada animal.
        /// Sin conectar, ningún recinto tiene animales.
        public Func<int, bool> EnclosureHasAnimals { get; set; }

        public bool CanUndo => _history.Count > 0;

        /// Lo mismo que decide Place: verde si devuelve None, rojo con el motivo si no.
        public EditError Preview(ItemDefinition item, int x, int y) => _grid.Validate(item, x, y, _wallet.Coins);

        /// Lo mismo que decide Move, sin mover nada.
        public EditError PreviewMove(int placementId, int x, int y) => _grid.Move(placementId, x, y, false);

        /// Coloca y cobra; si no se puede, no cambia nada y devuelve el motivo.
        public EditError Place(ItemDefinition item, int x, int y)
        {
            var error = Preview(item, x, y);
            if (error != EditError.None) return error;
            var placed = _grid.Place(item, x, y, item.Cost);
            _wallet.TrySpend(item.Cost); // Validate ya confirmó que alcanza.
            _history.Push(new EditAction(EditActionKind.Place, placed));
            ItemPlaced?.Invoke(placed);
            return EditError.None;
        }

        /// Aviso de la vista previa, sin impedir colocar: un servicio o negocio sin un camino que llegue a uno de sus lados no
        /// atiende a nadie (decisiones.md, 10).
        public bool PreviewLacksPath(ItemDefinition item, int x, int y)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            return ParkServices.IsService(item) && !ParkPaths.WouldHaveAccess(_grid, item, x, y);
        }

        /// Lo mismo que decide Remove, sin quitar nada.
        public EditError PreviewRemove(int placementId) => CanRemove(placementId);

        /// Quita lo que hay en la casilla (ver ParkGrid.GetPlacementAt).
        public EditError RemoveAt(int x, int y)
        {
            var placed = _grid.GetPlacementAt(x, y);
            return placed == null ? EditError.NothingToRemove : Remove(placed.Id);
        }

        /// Quita el objeto y devuelve el 100 % de lo pagado.
        public EditError Remove(int placementId)
        {
            var error = CanRemove(placementId);
            if (error != EditError.None) return error;
            var removed = _grid.Remove(placementId, false); // CanRemove ya revisó el acceso
            _wallet.Add(removed.PaidCost);
            _history.Push(new EditAction(EditActionKind.Remove, removed));
            ItemRemoved?.Invoke(removed);
            return EditError.None;
        }

        /// Mueve el objeto (un recinto con todo lo de adentro, también sus animales) como un solo paso. No cuesta nada.
        public EditError Move(int placementId, int x, int y)
        {
            var main = _grid.GetPlacement(placementId);
            var fromX = main?.X ?? 0;
            var fromY = main?.Y ?? 0;
            if (main != null && fromX == x && fromY == y) return PreviewMove(placementId, x, y); // sin paso vacío en el historial
            var error = MoveAndNotify(placementId, x, y);
            if (error == EditError.None) _history.Push(new EditAction(EditActionKind.Move, _grid.GetPlacement(placementId), fromX, fromY));
            return error;
        }

        /// Deshace el último paso; devuelve false si no hay o si ya no se puede.
        public bool Undo()
        {
            if (_history.Count == 0) return false;
            var action = _history.Peek();
            var item = action.Item;
            switch (action.Kind)
            {
                // Deshacer vuelve a un estado que ya existió: no revisa el acceso de los visitantes.
                case EditActionKind.Place:
                    if (CanRemove(item.Id, false) != EditError.None) return false;
                    _grid.Remove(item.Id, false);
                    _wallet.Add(item.PaidCost);
                    _history.Pop();
                    ItemRemoved?.Invoke(item);
                    return true;
                case EditActionKind.Move:
                    if (MoveAndNotify(item.Id, action.FromX, action.FromY, false) != EditError.None) return false;
                    _history.Pop();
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

        /// Se llama al salir del modo edición: lo hecho queda firme.
        public void ClearHistory() => _history.Clear();

        private EditError CanRemove(int placementId, bool keepAccess = true)
        {
            var error = _grid.CanRemove(placementId, keepAccess);
            if (error != EditError.None) return error;
            var placed = _grid.GetPlacement(placementId);
            if (placed.Item.Kind == ItemKind.Enclosure && EnclosureHasAnimals != null && EnclosureHasAnimals(placementId))
                return EditError.EnclosureHasAnimals;
            return EditError.None;
        }

        private EditError MoveAndNotify(int placementId, int x, int y, bool keepAccess = true)
        {
            _moved.Clear();
            var error = _grid.Move(placementId, x, y, true, _moved, keepAccess);
            if (error != EditError.None) return error;
            foreach (var (from, to) in _moved) ItemMoved?.Invoke(from, to);
            return EditError.None;
        }
    }
}
