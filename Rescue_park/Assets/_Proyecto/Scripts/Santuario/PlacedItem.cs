namespace RescueRanch.Sanctuary
{
    // Un objeto colocado. PaidCost es lo que se devuelve al quitarlo.
    public class PlacedItem
    {
        public PlacedItem(int id, ItemDefinition item, int x, int y, int paidCost)
        {
            Id = id;
            Item = item;
            X = x;
            Y = y;
            PaidCost = paidCost;
        }

        public int Id { get; }
        public ItemDefinition Item { get; }
        public int X { get; }
        public int Y { get; }
        public int PaidCost { get; }
    }
}
