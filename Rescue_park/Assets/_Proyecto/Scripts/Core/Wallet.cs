using System;

namespace RescueRanch.Core
{
    // Las monedas del jugador. Nunca quedan negativas y nada se cobra a medias.
    public class Wallet
    {
        public event Action<int> CoinsChanged;

        public Wallet(int coins)
        {
            if (coins < 0) throw new ArgumentOutOfRangeException(nameof(coins));
            Coins = coins;
        }

        public int Coins { get; private set; }

        public bool TrySpend(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (amount > Coins) return false;
            Coins -= amount;
            CoinsChanged?.Invoke(Coins);
            return true;
        }

        public void Add(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            Coins = checked(Coins + amount);
            CoinsChanged?.Invoke(Coins);
        }
    }
}
