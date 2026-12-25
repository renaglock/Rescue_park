namespace RescueRanch.Audio
{
    /// Cuánto suena cada ambiente, de 0 a 1.
    public readonly struct AmbienceMix
    {
        public AmbienceMix(float birds, float crickets, float wind, float water) => (Birds, Crickets, Wind, Water) = (birds, crickets, wind, water);

        public float Birds { get; }
        public float Crickets { get; }
        public float Wind { get; }
        public float Water { get; }
    }
}
