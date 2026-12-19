using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Core;
using UnityEngine;

namespace RescueRanch.Sanctuary
{
    /// Áreas extra de la Reserva (economia.csv): 7 de 12×12 casillas, cada una más cara que la anterior, solo con monedas
    /// del juego. Dónde va cada una lo dicen los lugares de EconomySettings (a balancear); el jugador elige cuál comprar.
    public static class ExtraAreaRules
    {
        /// El área de ese lugar.
        public static RectInt Slot(int slot, EconomySettings s) =>
            new RectInt(s.extraAreaSlots[slot].x, s.extraAreaSlots[slot].y, s.extraAreaSize, s.extraAreaSize);

        /// Lo que cuesta la próxima; -1 si ya se compraron todas.
        public static int NextPrice(ParkGrid grid, EconomySettings s) =>
            grid.ExtraAreas.Count < s.extraAreaPrices.Length ? s.extraAreaPrices[grid.ExtraAreas.Count] : -1;

        /// Los lugares que todavía se pueden comprar (no comprados y dentro de la grilla).
        public static IEnumerable<int> FreeSlots(ParkGrid grid, EconomySettings s) =>
            Enumerable.Range(0, s.extraAreaSlots.Length).Where(i => CanUse(i, grid, s));

        /// Compra el área de ese lugar: solo en la Reserva y si alcanzan las monedas.
        public static bool TryBuy(int slot, ParkGrid grid, LevelProgress level, Wallet wallet, EconomySettings s)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (level == null) throw new ArgumentNullException(nameof(level));
            if (wallet == null) throw new ArgumentNullException(nameof(wallet));
            if (s == null) throw new ArgumentNullException(nameof(s));
            var price = NextPrice(grid, s);
            if (!level.IsMaxLevel || price < 0 || slot < 0 || slot >= s.extraAreaSlots.Length || !CanUse(slot, grid, s)) return false;
            if (!wallet.TrySpend(price)) return false;
            grid.AddOpenArea(Slot(slot, s));
            return true;
        }

        private static bool CanUse(int slot, ParkGrid grid, EconomySettings s)
        {
            var area = Slot(slot, s);
            return area.xMin >= 0 && area.yMin >= 0 && area.xMax <= grid.Width && area.yMax <= grid.Height && !grid.ExtraAreas.Contains(area);
        }
    }
}
