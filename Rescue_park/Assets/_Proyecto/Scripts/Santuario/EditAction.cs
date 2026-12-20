using System;
using System.Collections.Generic;

namespace RescueRanch.Sanctuary
{
    /// Un paso que se puede deshacer: qué se colocó, qué se quitó o qué se movió y desde dónde.
    internal readonly struct EditAction
    {
        public EditAction(EditActionKind kind, PlacedItem item, int fromX = 0, int fromY = 0, IReadOnlyList<PlacedItem> replaced = null)
        {
            Kind = kind;
            Item = item;
            FromX = fromX;
            FromY = fromY;
            Replaced = replaced ?? Array.Empty<PlacedItem>();
        }

        public EditActionKind Kind { get; }
        /// Para mover: el objeto ya en su lugar nuevo.
        public PlacedItem Item { get; }
        public int FromX { get; }
        public int FromY { get; }
        /// Para colocar la entrada decorada: los caminos que reemplazó, que vuelven al deshacer.
        public IReadOnlyList<PlacedItem> Replaced { get; }
    }
}
