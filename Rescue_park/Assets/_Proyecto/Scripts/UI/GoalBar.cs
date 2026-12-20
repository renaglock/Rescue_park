using RescueRanch.Sanctuary;

namespace RescueRanch.UI
{
    /// Una meta del nivel siguiente con su avance (HUD y recuento).
    public readonly struct GoalBar
    {
        public GoalBar(LevelGoal goal, int current, int target)
        {
            Goal = goal;
            Current = current;
            Target = target;
        }

        public LevelGoal Goal { get; }
        public int Current { get; }
        public int Target { get; }
        /// Cuánto se llena la barra, de 0 a 1.
        public float Fill => Target <= 0 ? 1f : System.Math.Min(1f, Current / (float)Target);
        /// "62/200".
        public string Value => $"{TextFormat.Thousands(System.Math.Min(Current, Target))}/{TextFormat.Thousands(Target)}";
        /// La clave del nombre de la meta en la tabla UI.
        public string Key => $"meta_{Goal}";
    }
}
