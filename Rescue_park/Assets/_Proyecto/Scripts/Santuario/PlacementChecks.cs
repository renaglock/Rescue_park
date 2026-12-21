using System;
using System.Linq;

namespace RescueRanch.Sanctuary
{
    /// Los chequeos de ParkGrid.Validate, aparte para que la grilla no pase de 300 líneas. Solo los llama Validate.
    internal static class PlacementChecks
    {
        // Dónde puede ir: dentro de la grilla y del terreno abierto; la entrada decorada solo en la entrada, y lo único una vez.
        public static EditError CheckArea(ParkGrid grid, ItemDefinition item, int x, int y)
        {
            if (x < 0 || y < 0 || x + item.Width > grid.Width || y + item.Height > grid.Height) return EditError.OutOfBounds;
            if (!grid.IsOpenArea(x, y, item.Width, item.Height, grid.OpenWidth, grid.OpenHeight)) return EditError.OutsideTerrain;
            if (item.Id == EntranceRules.DecoratedEntranceItem && (x != grid.Entrance.x || y != grid.Entrance.y)) return EditError.EntranceOnly;
            if (item.MaxPerPark > 0 && grid.CountOf(item.Id) >= item.MaxPerPark) return EditError.OnePerPark;
            return EditError.None;
        }

        // Lo que hay debajo: casillas libres, agua solo para el puente, y nada que cruce la cerca de un recinto.
        public static EditError CheckCells(ParkGrid grid, ItemDefinition item, int x, int y, bool replacingPaths)
        {
            var replaced = replacingPaths ? EntranceRules.ReplacedBy(grid, item, x, y) : Array.Empty<PlacedItem>();
            var occupied = false;
            var water = false;
            var crossesFence = false;
            var enclosure = grid.GetCell(x, y).EnclosureId;
            for (var cx = x; cx < x + item.Width; cx++)
                for (var cy = y; cy < y + item.Height; cy++)
                {
                    var cell = grid.GetCell(cx, cy);
                    var isReplaced = replaced.Count > 0 && replaced.Any(p => p.Id == cell.PlacementId);
                    if (!isReplaced && (cell.Content == CellContent.Object || cell.Content == CellContent.Path || cell.BridgeId != 0)) occupied = true;
                    else if (cell.Content == CellContent.Water) water = true;

                    // Un recinto no pisa otro; un objeto queda todo adentro o todo afuera de un recinto.
                    if (item.Kind == ItemKind.Enclosure) occupied |= cell.EnclosureId != 0;
                    else crossesFence |= cell.EnclosureId != enclosure;
                }

            if (occupied) return EditError.Occupied;
            // El puente pide agua debajo; todo lo demás, que no la haya.
            if (item.Kind == ItemKind.Bridge && !water) return EditError.NeedsWater;
            if (item.Kind != ItemKind.Bridge && water) return EditError.Water;
            if (crossesFence) return EditError.CrossesFence;
            if (enclosure != 0 && item.Kind != ItemKind.Enclosure && !item.GoesInsideEnclosures) return EditError.OutsideEnclosuresOnly;
            return EditError.None;
        }
    }
}
