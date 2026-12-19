namespace RescueRanch.Sanctuary
{
    // Un paso que se puede deshacer: qué se colocó o qué se quitó.
    internal readonly struct EditAction
    {
        public EditAction(bool wasPlacement, PlacedItem item)
        {
            WasPlacement = wasPlacement;
            Item = item;
        }

        public bool WasPlacement { get; }
        public PlacedItem Item { get; }
    }
}
