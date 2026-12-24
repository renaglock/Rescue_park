using System;
using RescueRanch.Core;

namespace RescueRanch.Playtest
{
    /// Monedas de sobra para probar el modo edición sin tocar sus reglas: llena la billetera y, al apagarlo, la deja como estaba.
    public sealed class UnlimitedCoins
    {
        /// Más de lo que cuesta llenar entero el terreno de la Reserva.
        public const int Amount = 9_999_999;

        private readonly Wallet _wallet;
        private int _before;

        /// Sobre esa billetera, apagado.
        public UnlimitedCoins(Wallet wallet) => _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));

        public bool IsOn { get; private set; }

        /// Enciende o apaga. Lo que se compró mientras tanto queda, y lo que se ganó o se devolvió no.
        public void Toggle()
        {
            IsOn = !IsOn;
            if (IsOn)
            {
                _before = _wallet.Coins;
                _wallet.Add(Math.Max(0, Amount - _wallet.Coins));
            }
            else if (_wallet.Coins >= _before) _wallet.TrySpend(_wallet.Coins - _before);
            else _wallet.Add(_before - _wallet.Coins);
        }
    }
}
