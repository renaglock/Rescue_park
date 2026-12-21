using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Sanctuary;

namespace RescueRanch.Saving
{
    /// Arma la grilla de una partida guardada (aparte de SaveGame para que ninguna de las dos pase de 300 líneas).
    internal static class PlacementRestore
    {
        /// Arma la grilla con ParkGrid.Validate: lo que no cabe se quita, se devuelve lo pagado y un regalo vuelve al inventario.
        /// La clínica no se quita (decisiones.md, 1): pasa al primer lugar libre. Una copia con id repetido nunca se pagó: de cada
        /// id cuenta su primera aparición, y solo si al final ninguna copia quedó colocada. Devuelve las monedas a devolver.
        public static long Restore(SaveData data, Func<string, ItemDefinition> findItem, LoadedGame result, List<string> returnedGifts)
        {
            var failed = PlaceSaved(data, findItem, result);
            return RefundFailed(failed, result, returnedGifts);
        }

        // Coloca lo guardado; lo que no cabe queda en failed (la primera copia de cada id) o se anota como quitado.
        private static Dictionary<int, (PlacedItemSave save, ItemDefinition item, string problem)> PlaceSaved(SaveData data,
            Func<string, ItemDefinition> findItem, LoadedGame result)
        {
            var grid = result.Grid;
            var failed = new Dictionary<int, (PlacedItemSave save, ItemDefinition item, string problem)>();
            // Los recintos primero, para que lo de adentro encuentre su recinto, y el agua antes que los puentes.
            var placements = (data.placements ?? new List<PlacedItemSave>())
                .Select(p => (save: p, item: findItem(p.itemId)))
                .OrderBy(p => ParkGrid.PlacementOrder(p.item))
                .ThenBy(p => p.save.id);
            foreach (var (save, item) in placements)
            {
                var problem = item == null ? "no existe en el catálogo"
                    : save.id <= 0 || grid.GetPlacement(save.id) != null ? "id repetido o inválido"
                    : ProblemOf(grid.Validate(item, save.x, save.y, int.MaxValue)); // ya está pagado
                if (problem == null) grid.Place(item, save.x, save.y, PaidFor(save, item), save.id);
                else if (save.id > 0 && !failed.ContainsKey(save.id)) failed.Add(save.id, (save, item, problem));
                else result.Repairs.Add(Removed(save, problem));
            }

            return failed;
        }

        // Lo que no cupo: la clínica busca otro lugar; lo demás se quita, se devuelve lo pagado y un regalo vuelve al inventario.
        private static long RefundFailed(Dictionary<int, (PlacedItemSave save, ItemDefinition item, string problem)> failed, LoadedGame result,
            List<string> returnedGifts)
        {
            var grid = result.Grid;
            long refund = 0;
            foreach (var (save, item, problem) in failed.Values.OrderBy(f => f.save.id))
            {
                if (grid.GetPlacement(save.id) != null)
                {
                    result.Repairs.Add(Removed(save, problem)); // quedó colocada otra copia con ese id
                    continue;
                }

                var spot = item?.Id == ParkServices.ClinicItem && grid.CountOf(item.Id) == 0 ? FirstFreeSpot(grid, item) : null;
                if (spot != null)
                {
                    grid.Place(item, spot.Value.x, spot.Value.y, PaidFor(save, item), save.id);
                    result.Repairs.Add($"La clínica no cabía en ({save.x},{save.y}) ({problem}): pasó a ({spot.Value.x},{spot.Value.y})");
                    continue;
                }

                refund += PaidFor(save, item);
                if (item?.IsGift == true) returnedGifts.Add(item.Id); // vuelve al inventario, como al quitarlo
                result.Repairs.Add(Removed(save, problem));
            }

            return refund;
        }

        private static string ProblemOf(EditError error) => error == EditError.None ? null : error.ToString();

        // Un regalo de amistad nunca se pagó: quitarlo no puede dar monedas.
        private static int PaidFor(PlacedItemSave save, ItemDefinition item) => item?.IsGift == true ? 0 : Math.Max(0, save.paidCost);

        private static string Removed(PlacedItemSave save, string problem) => $"Se quitó {save.itemId} #{save.id} en ({save.x},{save.y}): {problem}";

        // La primera esquina, recorriendo desde la entrada, donde el objeto pasa la validación de siempre; null si no cabe.
        private static (int x, int y)? FirstFreeSpot(ParkGrid grid, ItemDefinition item)
        {
            for (var y = 0; y + item.Height <= grid.Height; y++)
                for (var x = 0; x + item.Width <= grid.Width; x++)
                    if (grid.Validate(item, x, y, int.MaxValue) == EditError.None) return (x, y);
            return null;
        }
    }
}
