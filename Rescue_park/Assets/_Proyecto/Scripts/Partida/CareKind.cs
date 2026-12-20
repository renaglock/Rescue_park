namespace RescueRanch.Game
{
    /// Qué cuidado recibió un animal al interactuar con él.
    public enum CareKind
    {
        Food,
        Water,
        Play,
        /// Está enfermo: no se lo cuida en el recinto, necesita la clínica.
        NeedsClinic
    }
}
