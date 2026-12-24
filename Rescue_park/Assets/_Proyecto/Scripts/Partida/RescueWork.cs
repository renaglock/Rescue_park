namespace RescueRanch.Game
{
    /// Qué pasó al ayudar a un animal en un rescate.
    public enum RescueWork
    {
        /// La caja de transporte ya lleva a otro: primero hay que darle un recinto.
        BoxFull,
        /// Falta menos.
        Progress,
        /// Quedó libre y va en la caja.
        Freed
    }
}
