using System;

namespace RescueRanch.Saving
{
    [Serializable]
    public class PlacedItemSave
    {
        public int id;
        public string itemId;
        public int x;
        public int y;
        public int paidCost;
    }
}
