using System;

namespace RescueRanch.Inventory
{
    /// La mochila: cuántas cosas recolectadas lleva el jugador de cada tipo. El GDD no da un límite; MaxPerKind solo
    /// evita desbordes con una partida alterada.
    public class Backpack
    {
        public const int MaxPerKind = 9999;

        /// Cuántos tipos hay; los arreglos de conteos tienen este largo.
        public static readonly int Kinds = Enum.GetValues(typeof(Forage)).Length;

        private readonly int[] _counts = new int[Kinds];

        /// Cada vez que cambia un conteo, con el tipo y el valor nuevo.
        public event Action<Forage, int> Changed;

        public int Count(Forage forage) => _counts[(int)forage];

        public void Add(Forage forage, int amount = 1)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (amount == 0) return;
            _counts[(int)forage] = (int)Math.Min(MaxPerKind, (long)_counts[(int)forage] + amount);
            Changed?.Invoke(forage, _counts[(int)forage]);
        }

        /// Saca esa cantidad si la hay; si no, no saca nada y devuelve false.
        public bool TryTake(Forage forage, int amount = 1)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (_counts[(int)forage] < amount) return false;
            if (amount == 0) return true;
            _counts[(int)forage] -= amount;
            Changed?.Invoke(forage, _counts[(int)forage]);
            return true;
        }

        /// Los conteos en el orden de Forage, para el guardado.
        public int[] ToArray() => (int[])_counts.Clone();

        /// Carga los conteos guardados; los negativos o que sobran se ignoran y devuelve cuántos se corrigieron.
        public int Load(int[] counts)
        {
            Array.Clear(_counts, 0, Kinds);
            if (counts == null) return 0;
            var repaired = Math.Max(0, counts.Length - Kinds);
            for (var i = 0; i < Math.Min(Kinds, counts.Length); i++)
            {
                if (counts[i] < 0 || counts[i] > MaxPerKind) repaired++;
                _counts[i] = Math.Max(0, Math.Min(MaxPerKind, counts[i]));
            }

            return repaired;
        }
    }
}
