namespace RescueRanch.Sanctuary
{
    /// Un paso que se puede deshacer: qué se colocó, qué se quitó o qué se movió y desde dónde.
    internal readonly struct EditAction
    {
        public EditAction(EditActionKind kind, PlacedItem item, int fromX = 0, int fromY = 0)
        {
            Kind = kind;
            Item = item;
            FromX = fromX;
            FromY = fromY;
        }

        public EditActionKind Kind { get; }
        /// Para mover: el objeto ya en su lugar nuevo.
        public PlacedItem Item { get; }
        public int FromX { get; }
        public int FromY { get; }
    }
}
