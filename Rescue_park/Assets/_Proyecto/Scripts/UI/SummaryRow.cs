namespace RescueRanch.UI
{
    /// Una fila de la caja del día: la clave del texto, sus datos y el monto.
    public readonly struct SummaryRow
    {
        public SummaryRow(string key, int amount, params object[] args)
        {
            Key = key;
            Amount = amount;
            Args = args;
        }

        public string Key { get; }
        public object[] Args { get; }
        public int Amount { get; }
    }
}
