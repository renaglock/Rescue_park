using RescueRanch.Inventory;
using UnityEngine;

namespace RescueRanch.Exploration
{
    /// Un lugar del mapa donde crece o cae algo que se recoge.
    public sealed class ForageSpot
    {
        public ForageSpot(Forage forage, Vector2 position, bool isReady) => (Forage, Position, IsReady) = (forage, position, isReady);

        public Forage Forage { get; }
        /// Sus pies en el mapa.
        public Vector2 Position { get; }
        /// Si queda algo por recoger.
        public bool IsReady { get; internal set; }
    }
}
