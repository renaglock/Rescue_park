using System;

namespace RescueRanch.Core
{
    /// Un botón que hay que mantener apretado. Soltarlo antes de tiempo no castiga: se vuelve a empezar.
    public sealed class HoldTimer
    {
        private readonly float _seconds;
        private float _held;

        public HoldTimer(float seconds)
        {
            if (seconds <= 0f) throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Tiene que ser mayor que 0");
            _seconds = seconds;
        }

        /// Cuánto lleva, de 0 a 1.
        public float Progress => Math.Min(1f, _held / _seconds);

        /// Pasa el tiempo. Devuelve true en el momento en que se completa, y queda listo para empezar otra vez.
        public bool Advance(bool pressed, float seconds)
        {
            _held = pressed ? _held + seconds : 0f;
            if (_held < _seconds) return false;
            _held = 0f;
            return true;
        }

        /// Vuelve a cero.
        public void Reset() => _held = 0f;
    }
}
