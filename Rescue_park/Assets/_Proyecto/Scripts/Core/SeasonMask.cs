using System;

namespace RescueRanch.Core
{
    // Varias estaciones juntas, por ejemplo la temporada de celo. El bit de cada una es 1 << (int)Season.
    [Flags]
    public enum SeasonMask
    {
        None = 0,
        Spring = 1,
        Summer = 2,
        Autumn = 4,
        Winter = 8,
        All = Spring | Summer | Autumn | Winter
    }
}
