using System;
using System.Collections.Generic;
using RescueRanch.Core;
using RescueRanch.Inventory;

namespace RescueRanch.Sanctuary
{
    /// Modo edición: colocar, mover, quitar y deshacer, con el cobro y la devolución de monedas.
    public class ParkEditor
    {
        private readonly ParkGrid _grid;
        private readonly Wallet _wallet;
        private readonly GiftInventory _gifts;
        private readonly Stack<EditAction> _history = new Stack<EditAction>();
        private readonly List<(PlacedItem from, PlacedItem to)> _moved = new List<(PlacedItem from, PlacedItem to)>();

        public event Action<PlacedItem> ItemPlaced;
        public event Action<PlacedItem> ItemRemoved;
        /// Cada pieza movida, con su lugar viejo y el nuevo (un recinto publica también lo de adentro).
        public event Action<PlacedItem, PlacedItem> ItemMoved;

        /// Editor sobre esa grilla, esas monedas y esos regalos de amistad. El inventario es el de la partida: con uno aparte, un
        /// regalo quitado se perdería al guardar.
        public ParkEditor(ParkGrid grid, Wallet wallet, GiftInventory gifts)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _gifts = gifts ?? throw new ArgumentNullException(nameof(gifts));
        }

        /// Responde si un recinto tiene animales; lo conecta quien sabe dónde vive cada animal.
        /// Sin conectar, ningún recinto tiene animales.
        public Func<int, bool> EnclosureHasAnimals { get; set; }

        public bool CanUndo => _history.Count > 0;

        /// Lo mismo que decide Place: verde si devuelve None, rojo con el motivo si no. Un regalo de amistad se coloca solo si está
        /// en el inventario (decisiones.md, 12), y la entrada decorada no choca con los caminos que reemplaza (16).
        public EditError Preview(ItemDefinition item, int x, int y)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            // Lo que devuelven los caminos reemplazados alcanza para pagar, igual que quitarlos antes a mano.
            var refund = 0;
            foreach (var path in EntranceRules.ReplacedBy(_grid, item, x, y)) refund += path.PaidCost;
            return _grid.Validate(item, x, y, _wallet.Coins + refund, replacingPaths: true, giftsInHand: _gifts.Count(item.Id));
        }

        /// Lo mismo que decide Move, sin mover nada.
        public EditError PreviewMove(int placementId, int x, int y) => _grid.Move(placementId, x, y, false);

        /// Coloca y cobra; si no se puede, no cambia nada y devuelve el motivo.
        public EditError Place(ItemDefinition item, int x, int y)
        {
            var error = Preview(item, x, y);
            if (error != EditError.None) return error;
            // La entrada decorada reemplaza los caminos que tapa (decisiones.md, 16): se quitan con su devolución, como al quitarlos.
            var replaced = EntranceRules.ReplacedBy(_grid, item, x, y);
            foreach (var path in replaced)
            {
                _grid.Remove(path.Id, false); // la entrada también se camina: nadie pierde el acceso
                _wallet.Add(path.PaidCost);
            }

            var placed = _grid.Place(item, x, y, item.Cost);
            if (item.IsGift) _gifts.TryTake(item.Id); // Validate ya confirmó que hay uno.
            _wallet.TrySpend(item.Cost); // Validate ya confirmó que alcanza, contando lo devuelto.
            _history.Push(new EditAction(EditActionKind.Place, placed, replaced: replaced));
            // Los avisos van con la grilla ya completa, para que nadie vea el parque sin entrada.
            foreach (var path in replaced) ItemRemoved?.Invoke(path);
            ItemPlaced?.Invoke(placed);
            return EditError.None;
        }

        /// Aviso de la vista previa, sin impedir colocar: ahí no atendería a nadie (ParkServices.Serves). Un servicio o negocio
        /// sin un camino que llegue a uno de sus lados, o un basurero sin camino a binReach casillas o menos (decisiones.md, 10 y 15).
        public bool PreviewLacksPath(ItemDefinition item, int x, int y, EconomySettings settings)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            // Corta antes de calcular el acceso (un arreglo nuevo): lo demás atiende siempre.
            if (item.Id != ParkServices.BinItem && !ParkServices.IsService(item)) return false;
            return !ParkServices.Serves(_grid, item, x, y, ParkPaths.Reachable(_grid), settings);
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
            if (removed.Item.IsGift) _gifts.Add(removed.Item.Id);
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
                    if (item.Item.IsGift) _gifts.Add(item.Item.Id);
                    _history.Pop();
                    // Vuelven los caminos que reemplazó la entrada decorada, pagados como estaban: caben porque eran sus casillas.
                    var back = new List<PlacedItem>();
                    foreach (var path in action.Replaced)
                    {
                        back.Add(_grid.Place(path.Item, path.X, path.Y, path.PaidCost, path.Id));
                        _wallet.TrySpend(path.PaidCost);
                    }

                    ItemRemoved?.Invoke(item);
                    foreach (var path in back) ItemPlaced?.Invoke(path);
                    return true;
                case EditActionKind.Move:
                    if (MoveAndNotify(item.Id, action.FromX, action.FromY, false) != EditError.None) return false;
                    _history.Pop();
                    return true;
            }

            // Con la pila en orden esto siempre se cumple; se revisa igual para no dejar monedas negativas.
            var error = _grid.Validate(item.Item, item.X, item.Y, int.MaxValue, giftsInHand: _gifts.Count(item.Item.Id));
            if (_wallet.Coins < item.PaidCost || error != EditError.None) return false;
            var restored = _grid.Place(item.Item, item.X, item.Y, item.PaidCost, item.Id);
            if (item.Item.IsGift) _gifts.TryTake(item.Item.Id); // Validate ya confirmó que hay uno.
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
