using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueRanch.Sanctuary
{
    /// Alguien que camina solo por el parque (Rosa y los vecinos) y rodea lo construido. Si algo le corta el paso, busca otra ruta.
    public sealed class RouteWalker
    {
        private readonly ParkWalk _walk;
        private List<Vector2> _route = new List<Vector2>();
        private int _next, _revision;
        private Vector2? _goal;

        public RouteWalker(ParkWalk walk) => _walk = walk ?? throw new ArgumentNullException(nameof(walk));

        public Vector2 Position { get; private set; }
        /// Si llegó, o hasta donde se podía.
        public bool HasArrived => _next >= _route.Count;

        /// Aparece lo más cerca de ese punto que se llega caminando desde from.
        public void Appear(Vector2 from, Vector2 at)
        {
            var route = _walk.Route(from, at);
            Position = route.Count > 0 ? route[route.Count - 1] : from;
            (_goal, _next, _revision) = (at, route.Count, _walk.Revision);
            _route = route;
        }

        /// Camina esa distancia hacia el destino.
        public void Step(Vector2 goal, float distance)
        {
            // Quien no pudo llegar vuelve a intentarlo cuando cambia lo construido.
            var isStuck = HasArrived ? _walk.IsBlocked(Position) || (Position != goal && _revision != _walk.Revision) : !_walk.CanGo(Position, _route[_next]);
            if (_goal != goal || isStuck)
            {
                (_goal, _revision) = (goal, _walk.Revision);
                _route = _walk.Route(Position, goal);
                _next = 0;
            }

            while (!HasArrived && distance > 0f)
            {
                var left = Vector2.Distance(Position, _route[_next]);
                Position = Vector2.MoveTowards(Position, _route[_next], distance);
                if (left <= distance) _next++;
                distance -= left;
            }
        }
    }
}
