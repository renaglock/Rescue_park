using System;
using System.Collections.Generic;
using RescueRanch.Animals;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.Inventory
{
    /// Lo que queda por recolectar hoy en el bosque o en la selva. Cada mañana se repone (GDD: el bosque unas 8 ramas,
    /// 6 piedras, 4 hierbas y 8 bayas; la selva suma frutas, ramas y hierbas). Lo que no se recoge no se acumula.
    public class ForageZone
    {
        private readonly int[] _available = new int[Backpack.Kinds];
        private readonly List<Vector2Int> _taken = new List<Vector2Int>();

        public ForageZone(Zone zone) => Zone = zone;

        public Zone Zone { get; }

        public int Available(Forage forage) => _available[(int)forage];

        /// Las casillas del mapa donde ya se recogió algo hoy.
        public IReadOnlyList<Vector2Int> Taken => _taken;

        /// Repone lo del día según la zona.
        public void Replenish(EconomySettings s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            _taken.Clear();
            var forest = Zone == Zone.Forest;
            _available[(int)Forage.Berry] = forest ? s.forestBerries : 0;
            _available[(int)Forage.Herb] = forest ? s.forestHerbs : s.jungleHerbs;
            _available[(int)Forage.Branch] = forest ? s.forestBranches : s.jungleBranches;
            _available[(int)Forage.Stone] = forest ? s.forestStones : 0;
            _available[(int)Forage.Fruit] = forest ? 0 : s.jungleFruits;
        }

        /// Recoge uno y lo pone en la mochila; false si ya no queda. cell: la casilla del mapa de donde salió, que queda vacía hasta
        /// mañana (null: no está en el mapa, como el arbusto del parque).
        public bool Gather(Forage forage, Backpack backpack, Vector2Int? cell = null)
        {
            if (backpack == null) throw new ArgumentNullException(nameof(backpack));
            if (_available[(int)forage] == 0) return false;
            _available[(int)forage]--;
            if (cell.HasValue) _taken.Add(cell.Value);
            backpack.Add(forage);
            return true;
        }

        /// Lo que queda, en el orden de Forage, para el guardado.
        public int[] ToArray() => (int[])_available.Clone();

        /// Las casillas vacías como x, y seguidas, para el guardado.
        public int[] TakenToArray()
        {
            var cells = new int[_taken.Count * 2];
            for (var i = 0; i < _taken.Count; i++) (cells[2 * i], cells[2 * i + 1]) = (_taken[i].x, _taken[i].y);
            return cells;
        }

        /// Carga lo guardado; devuelve cuántos valores se corrigieron. Sin datos (partida vieja) la zona queda vacía hasta
        /// que se repone a la mañana siguiente.
        public int Load(int[] available, int[] taken = null)
        {
            Array.Clear(_available, 0, Backpack.Kinds);
            _taken.Clear();
            for (var i = 0; taken != null && i + 1 < taken.Length; i += 2) _taken.Add(new Vector2Int(taken[i], taken[i + 1]));
            if (available == null) return 0;
            var repaired = Math.Max(0, available.Length - Backpack.Kinds) + (taken?.Length ?? 0) % 2;
            for (var i = 0; i < Math.Min(Backpack.Kinds, available.Length); i++)
            {
                if (available[i] < 0) repaired++;
                _available[i] = Math.Max(0, available[i]);
            }

            return repaired;
        }
    }
}
