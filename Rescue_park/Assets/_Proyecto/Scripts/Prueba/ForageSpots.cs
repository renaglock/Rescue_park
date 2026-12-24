using System.Collections.Generic;
using RescueRanch.Exploration;
using RescueRanch.Inventory;
using RescueRanch.View;
using UnityEngine;

namespace RescueRanch.Playtest
{
    /// Lo que se puede recoger hoy en el mapa. ForageZone dice cuántos quedan, y el día, desde qué lugar se reparten.
    /// shortcut: no se guarda cuáles se recogieron; al volver a entrar quedan los mismos, pero en los primeros lugares de la lista.
    public sealed class ForageSpots
    {
        private static readonly (Forage forage, char cell, string sheet, string frame)[] Kinds =
        {
            (Forage.Berry, ZoneMap.Berry, "objetos/objetos", "arbusto_bayas"), (Forage.Herb, ZoneMap.Herb, "objetos/bosque_chicos", "hierba_medicinal"),
            (Forage.Branch, ZoneMap.Branch, "objetos/bosque_chicos", "rama"), (Forage.Stone, ZoneMap.Stone, "objetos/bosque_chicos", "piedra")
        };

        private sealed class Spot
        {
            public Forage Forage;
            public SpriteRenderer View;
        }

        private readonly ZoneMap _map;
        private readonly FieldMapView _view;
        private readonly ArtLibrary _art;
        private readonly ForageZone _zone;
        private readonly List<Spot> _spots = new List<Spot>();
        private readonly List<GameObject> _empty = new List<GameObject>();

        public ForageSpots(ZoneMap map, FieldMapView view, ArtLibrary art, ForageZone zone, int day)
        {
            (_map, _view, _art, _zone) = (map, view, art, zone);
            Refill(day);
        }

        /// Cuántos quedan a la vista.
        public int Count => _spots.Count;

        /// Empieza otro día: vuelve a crecer todo.
        public void Refill(int day)
        {
            foreach (var spot in _spots) Object.Destroy(spot.View.gameObject);
            foreach (var bush in _empty) Object.Destroy(bush);
            _spots.Clear();
            _empty.Clear();
            foreach (var (forage, cell, sheet, frame) in Kinds)
            {
                var cells = _map.Cells(cell);
                for (var i = 0; i < cells.Count; i++)
                {
                    // Desde un lugar distinto cada día, dando la vuelta a la lista.
                    var at = cells[(i + day * 3) % cells.Count];
                    var position = new Vector2(at.x + 0.5f, at.y + 0.2f);
                    if (i < _zone.Available(forage)) _spots.Add(new Spot { Forage = forage, View = _view.Prop(frame, _art.Get(sheet, frame), position) });
                    else if (forage == Forage.Berry) LeaveBush(position);
                }
            }
        }

        /// Lo más cercano a ese punto, o null si no hay nada tan cerca.
        public Forage? Nearest(Vector2 player, float distance) => Find(player, distance)?.Forage;

        /// Recoge lo más cercano a la mochila. false si no había nada.
        public bool Gather(Vector2 player, float distance, Backpack backpack)
        {
            var spot = Find(player, distance);
            if (spot == null || !_zone.Gather(spot.Forage, backpack)) return false;
            _spots.Remove(spot);
            if (spot.Forage == Forage.Berry) LeaveBush(spot.View.transform.position);
            Object.Destroy(spot.View.gameObject);
            return true;
        }

        // Sin bayas, el arbusto se queda.
        private void LeaveBush(Vector2 position) => _empty.Add(_view.Prop("Arbusto", _art.Get("objetos/objetos", "arbusto"), position).gameObject);

        private Spot Find(Vector2 player, float distance)
        {
            Spot nearest = null;
            foreach (var spot in _spots)
            {
                var away = Vector2.Distance(player, spot.View.transform.position);
                if (away > distance) continue;
                (distance, nearest) = (away, spot);
            }

            return nearest;
        }
    }
}
