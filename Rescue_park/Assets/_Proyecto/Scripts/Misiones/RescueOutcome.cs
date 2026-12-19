namespace RescueRanch.Missions
{
    /// Dónde quedó un animal rescatado.
    public enum RescueOutcome
    {
        /// En un recinto compatible.
        Housed,
        /// En la caja de transporte de la entrada, hasta que haya lugar.
        InBox,
        /// La caja estaba ocupada: el rescate del día se deja pasar, sin castigo.
        Skipped
    }
}
