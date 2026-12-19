using System;
using RescueRanch.Animals;
using RescueRanch.Sanctuary;

namespace RescueRanch.Inventory
{
    /// Lo que queda por recolectar hoy en el bosque o en la selva. Cada mañana se repone (GDD: el bosque unas 8 ramas,
    /// 6 piedras, 4 hierbas y 8 bayas; la selva suma frutas, ramas y hierbas). Lo que no se recoge no se acumula.
    public class ForageZone
    {
        private readonly int[] _available = new int[Backpack.Kinds];

        public ForageZone(Zone zone) => Zone = zone;

        public Zone Zone { get; }

        public int Available(Forage forage) => _available[(int)forage];

        /// Repone lo del día según la zona.
        public void Replenish(EconomySettings s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            var forest = Zone == Zone.Forest;
            _available[(int)Forage.Berry] = forest ? s.forestBerries : 0;
            _available[(int)Forage.Herb] = forest ? s.forestHerbs : s.jungleHerbs;
            _available[(int)Forage.Branch] = forest ? s.forestBranches : s.jungleBranches;
            _available[(int)Forage.Stone] = forest ? s.forestStones : 0;
            _available[(int)Forage.Fruit] = forest ? 0 : s.jungleFruits;
        }

        /// Recoge uno y lo pone en la mochila; false si ya no queda.
        public bool Gather(Forage forage, Backpack backpack)
        {
            if (backpack == null) throw new ArgumentNullException(nameof(backpack));
            if (_available[(int)forage] == 0) return false;
            _available[(int)forage]--;
            backpack.Add(forage);
            return true;
        }

        /// Lo que queda, en el orden de Forage, para el guardado.
        public int[] ToArray() => (int[])_available.Clone();

        /// Carga lo guardado; devuelve cuántos valores se corrigieron. Sin datos (partida vieja) la zona queda vacía hasta
        /// que se repone a la mañana siguiente.
        public int Load(int[] available)
        {
            Array.Clear(_available, 0, Backpack.Kinds);
            if (available == null) return 0;
            var repaired = Math.Max(0, available.Length - Backpack.Kinds);
            for (var i = 0; i < Math.Min(Backpack.Kinds, available.Length); i++)
            {
                if (available[i] < 0) repaired++;
                _available[i] = Math.Max(0, available[i]);
            }

            return repaired;
        }
    }
}
