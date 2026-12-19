namespace RescueRanch.Animals
{
    // Cuántos puntos por día de juego baja cada barra.
    public readonly struct NeedRates
    {
        public NeedRates(float food, float water, float fun)
        {
            Food = food;
            Water = water;
            Fun = fun;
        }

        public float Food { get; }
        public float Water { get; }
        public float Fun { get; }
    }
}
