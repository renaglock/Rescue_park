using System;
using System.Collections.Generic;
using RescueRanch.Inventory;
using UnityEngine;

namespace RescueRanch.Exploration
{
    /// Dónde está hoy lo que se recoge en el mapa. ForageZone dice cuántos quedan, y el día, desde qué lugar se reparten.
    /// shortcut: no se guarda cuáles se recogieron; al volver a entrar quedan los mismos, pero en los primeros lugares de la lista.
    public sealed class ForageLayout
    {
        // Cuántos lugares se corre el reparto cada día.
        private const int DailyShift = 3;

        private static readonly (Forage forage, char cell)[] Kinds =
        {
            (Forage.Berry, ZoneMap.Berry), (Forage.Herb, ZoneMap.Herb), (Forage.Branch, ZoneMap.Branch), (Forage.Stone, ZoneMap.Stone)
        };

        private readonly ZoneMap _map;
        private readonly ForageZone _zone;
        private readonly List<ForageSpot> _spots = new List<ForageSpot>();

        public ForageLayout(ZoneMap map, ForageZone zone, int day)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
            _zone = zone ?? throw new ArgumentNullException(nameof(zone));
            Refill(day);
        }

        /// Todos los lugares, con algo o vacíos.
        public IReadOnlyList<ForageSpot> Spots => _spots;

        /// Empieza otro día: vuelve a crecer todo.
        public void Refill(int day)
        {
            _spots.Clear();
            foreach (var (forage, kind) in Kinds)
            {
                var cells = _map.Cells(kind);
                for (var i = 0; i < cells.Count; i++)
                {
                    // Desde un lugar distinto cada día, dando la vuelta a la lista.
                    var at = cells[(i + day * DailyShift) % cells.Count];
                    _spots.Add(new ForageSpot(forage, new Vector2(at.x + 0.5f, at.y + 0.2f), i < _zone.Available(forage)));
                }
            }
        }

        /// Lo más cercano a ese punto que se pueda recoger, o null si no hay nada tan cerca.
        public ForageSpot Nearest(Vector2 player, float distance)
        {
            ForageSpot nearest = null;
            foreach (var spot in _spots)
            {
                if (!spot.IsReady) continue;
                var away = Vector2.Distance(player, spot.Position);
                if (away > distance) continue;
                (distance, nearest) = (away, spot);
            }

            return nearest;
        }

        /// Lo pasa a la mochila. false si ahí ya no quedaba nada.
        public bool Gather(ForageSpot spot, Backpack backpack)
        {
            if (spot == null) throw new ArgumentNullException(nameof(spot));
            if (!spot.IsReady || !_zone.Gather(spot.Forage, backpack)) return false;
            spot.IsReady = false;
            return true;
        }
    }
}
