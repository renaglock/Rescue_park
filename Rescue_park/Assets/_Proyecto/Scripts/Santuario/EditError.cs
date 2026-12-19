namespace RescueRanch.Sanctuary
{
    // Motivo por el que no se puede colocar o quitar algo. La UI lo traduce con Localization.
    public enum EditError
    {
        None,
        OutOfBounds,
        Occupied,
        Water,
        CrossesFence,
        NotEnoughCoins,
        NothingToRemove,
        EnclosureNotEmpty,
        EnclosureHasAnimals,
        NeedsWater,
        HoldsBridge,
        OnePerPark,
        OutsideTerrain,
        BlocksPath
    }
}
