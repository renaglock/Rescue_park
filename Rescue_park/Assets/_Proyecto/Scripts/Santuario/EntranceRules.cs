using System;
using System.Collections.Generic;

namespace RescueRanch.Sanctuary
{
    /// La entrada decorada (decisiones.md, 16): solo va en la entrada del parque y reemplaza los caminos que tapa.
    public static class EntranceRules
    {
        /// Id de la entrada decorada en el catálogo.
        public const string DecoratedEntranceItem = "EntradaDecorada";

        /// Los caminos que la entrada decorada reemplaza si se coloca en (x, y): los que quedan enteros dentro de ella. Los
        /// objetos que solo cuentan como camino (el arco de flores) no se reemplazan: son decoración comprada. Para cualquier
        /// otro objeto, nada.
        public static IReadOnlyList<PlacedItem> ReplacedBy(ParkGrid grid, ItemDefinition item, int x, int y)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (item.Id != DecoratedEntranceItem || x < 0 || y < 0 || x + item.Width > grid.Width || y + item.Height > grid.Height)
                return Array.Empty<PlacedItem>();
            var replaced = new List<PlacedItem>();
            for (var cx = x; cx < x + item.Width; cx++)
                for (var cy = y; cy < y + item.Height; cy++)
                {
                    var cell = grid.GetCell(cx, cy);
                    var placed = cell.Content == CellContent.Path ? grid.GetPlacement(cell.PlacementId) : null;
                    if (placed != null && placed.Item.Kind == ItemKind.Path && !replaced.Contains(placed) && placed.X >= x && placed.Y >= y
                        && placed.X + placed.Item.Width <= x + item.Width && placed.Y + placed.Item.Height <= y + item.Height)
                        replaced.Add(placed);
                }

            return replaced;
        }
    }
}
