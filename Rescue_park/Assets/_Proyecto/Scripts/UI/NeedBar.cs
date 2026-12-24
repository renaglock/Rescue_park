namespace RescueRanch.UI
{
    /// Una barra de la ficha: la clave de su nombre y cuánto tiene, de 0 a 100.
    public readonly struct NeedBar
    {
        public NeedBar(string key, float value, bool isLow) => (Key, Value, IsLow) = (key, value, isLow);

        public string Key { get; }
        public float Value { get; }
        /// Si ya hace falta hacer algo.
        public bool IsLow { get; }
    }
}
