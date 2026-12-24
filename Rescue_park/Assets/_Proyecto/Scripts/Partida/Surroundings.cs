namespace RescueRanch.Game
{
    /// A qué distancia está el jugador de cada cosa que se usa en el parque (infinito si no está) y qué recinto pisa (0 = ninguno).
    public struct Surroundings
    {
        public float Bed, Bush, Animal, Litter, Box, Sign, Rosa, OldGate;
        public int EnclosureId;
        /// Si el animal de cerca pide algo: antes que la basura.
        public bool AnimalNeeds;

        /// Nada cerca.
        public static Surroundings Empty => new Surroundings
        {
            Bed = float.PositiveInfinity, Bush = float.PositiveInfinity, Animal = float.PositiveInfinity, Litter = float.PositiveInfinity, Box = float.PositiveInfinity, Sign = float.PositiveInfinity,
            Rosa = float.PositiveInfinity, OldGate = float.PositiveInfinity
        };
    }
}
