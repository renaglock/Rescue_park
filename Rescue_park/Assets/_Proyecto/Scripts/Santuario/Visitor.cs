using System.Collections.Generic;
using UnityEngine;

namespace RescueRanch.Sanctuary
{
    /// Un visitante caminando por el parque. Su posición está en casillas: (x, y) es la casilla x, y.
    public class Visitor
    {
        internal Visitor(Vector2Int entrance, float leaveAtHour, float patience)
        {
            Position = entrance;
            LeaveAtHour = leaveAtHour;
            Patience = patience;
        }

        public Vector2 Position { get; internal set; }
        /// El recinto o servicio al que va o que está mirando; 0 si se va.
        public int TargetId { get; internal set; }
        public bool IsLeaving { get; internal set; }
        /// Si está detenido mirando su destino.
        public bool IsLooking => LookingHours > 0f;
        public float LeaveAtHour { get; }
        /// Entre 0 y 1, repartidos parejo entre los del día (VisitorFeelings).
        public float Patience { get; }

        internal float LookingHours { get; set; }
        internal List<Vector2Int> Path { get; set; }
        internal int PathIndex { get; set; }
    }
}
