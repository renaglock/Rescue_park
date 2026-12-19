using System;

namespace RescueRanch.Sanctuary
{
    /// Metas que faltan para subir de nivel (se combinan).
    [Flags]
    public enum LevelGoal
    {
        None = 0,
        Animals = 1,
        SatisfiedVisitors = 2,
        DaysWithoutSick = 4,
        RequiredSpecies = 8,
        JungleAnimals = 16
    }
}
