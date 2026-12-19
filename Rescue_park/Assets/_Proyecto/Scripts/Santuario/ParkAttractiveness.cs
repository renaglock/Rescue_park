using System;

namespace RescueRanch.Sanctuary
{
    /// GDD: cada objeto y cada animal feliz suma; la basura y los recintos sucios restan. El total decide los visitantes.
    public static class ParkAttractiveness
    {
        /// Lo que suman los objetos colocados. Caminos y agua se pintan casilla por casilla, así que cada casilla suma.
        public static float Items(ParkGrid grid)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            var total = 0f;
            foreach (var placed in grid.Placements) total += placed.Item.Attractiveness;
            return total;
        }

        /// El atractivo total, nunca negativo. animals: la suma de NeedsRules.Attractiveness de cada animal
        /// (feliz suma todo, normal una parte, triste o enfermo nada; las raras ya traen el doble en su especie).
        public static float Total(ParkGrid grid, float animals, int litter, int dirtyEnclosures, EconomySettings s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (animals < 0) throw new ArgumentOutOfRangeException(nameof(animals));
            if (litter < 0) throw new ArgumentOutOfRangeException(nameof(litter));
            if (dirtyEnclosures < 0) throw new ArgumentOutOfRangeException(nameof(dirtyEnclosures));
            var total = Items(grid) + animals - litter * s.litterAttractivenessPenalty - dirtyEnclosures * s.dirtyEnclosureAttractivenessPenalty;
            return Math.Max(0f, total);
        }
    }
}
