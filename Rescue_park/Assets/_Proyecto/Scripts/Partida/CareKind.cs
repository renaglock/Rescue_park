namespace RescueRanch.Game
{
    /// Qué cuidado recibió un animal al interactuar con él.
    public enum CareKind
    {
        Food,
        Water,
        Play,
        /// Se limpió su recinto con la pala.
        Clean,
        /// Está enfermo: no se lo cuida en el recinto, necesita la clínica.
        NeedsClinic
    }
}
