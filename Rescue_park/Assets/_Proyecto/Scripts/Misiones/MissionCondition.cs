namespace RescueRanch.Missions
{
    /// Cuándo se abre una misión (GDD, "Misiones de historia").
    public enum MissionCondition
    {
        /// Desde el comienzo (el tutorial).
        Start,
        /// Al llegar a ese nivel del parque.
        Level,
        /// Al terminar esa misión.
        AfterMission,
        /// Con esa cantidad de animales de la selva en el santuario.
        JungleAnimals
    }
}
