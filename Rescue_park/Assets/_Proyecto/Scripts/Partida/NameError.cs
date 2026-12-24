namespace RescueRanch.Game
{
    /// Por qué un nombre no sirve.
    public enum NameError
    {
        None,
        Empty,
        TooLong,
        /// Ya lo usa otro animal del santuario.
        Repeated,
        /// Tiene una palabra ofensiva.
        Rude
    }
}
