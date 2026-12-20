namespace RescueRanch.Game
{
    /// Lo que pasó al intentar dormir.
    public enum SleepResult
    {
        /// Durmió hasta la mañana.
        Slept,
        /// Antes de la hora de dormir: la cama se niega con una frase (decisiones.md, 17).
        TooEarly,
        /// El reloj está detenido (modo edición o recuento abierto).
        Paused
    }
}
