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
        BlocksPath,
        // La clínica no se quita, solo se mueve (decisiones.md, 1).
        ClinicCannotBeRemoved,
        // Caminos, puente, arco de flores, servicios y negocios van solo afuera de los recintos (decisiones.md, 4).
        OutsideEnclosuresOnly
    }
}
