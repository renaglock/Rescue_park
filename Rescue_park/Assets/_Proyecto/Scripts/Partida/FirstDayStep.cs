namespace RescueRanch.Game
{
    /// En qué va el primer día, en el orden en que pasa. None: ya terminó.
    public enum FirstDayStep
    {
        None,
        /// Salir al bosque y soltar a Copito.
        Rescue,
        /// Construirle otro recinto: el jugador quitó el de regalo.
        NeedsPen,
        /// Llevarlo a su recinto.
        Return,
        /// Darle lo que pide.
        Care,
        /// Esperar a los primeros visitantes.
        Visitors,
        /// Poner algo en el parque.
        Build,
        /// Lo que quiera, hasta la noche.
        Free,
        Sleep
    }
}
