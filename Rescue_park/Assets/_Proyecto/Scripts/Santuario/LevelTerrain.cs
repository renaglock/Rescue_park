using System;

namespace RescueRanch.Sanctuary
{
    /// Abre en la grilla el terreno de un nivel (recortado a la grilla). Lo usan la carga de la partida y
    /// quien escuche LevelProgress.LevelChanged.
    public static class LevelTerrain
    {
        /// Fija el terreno abierto del nivel en la grilla.
        public static void Apply(ParkGrid grid, ParkLevel level)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (level == null) throw new ArgumentNullException(nameof(level));
            grid.SetOpenArea(Math.Max(1, Math.Min(grid.Width, level.Terrain.x)), Math.Max(1, Math.Min(grid.Height, level.Terrain.y)));
        }
    }
}
