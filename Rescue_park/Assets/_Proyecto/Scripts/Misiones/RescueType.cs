namespace RescueRanch.Missions
{
    /// Cómo se libera al animal. Cada misión estrena uno, y desde ahí aparece en los rescates diarios (GDD).
    public enum RescueType
    {
        /// La misión no estrena un tipo de rescate (la 4 estrena el mapa de la selva).
        None,
        NetOrFence,
        Litter,
        Storm,
        Tracks,
        Shy
    }
}
