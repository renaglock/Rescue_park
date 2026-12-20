using System;

namespace RescueRanch.UI
{
    /// Números y horas como los muestran las maquetas (español de Chile), sin depender de la cultura del sistema: en la Web y
    /// en IL2CPP los datos de cultura pueden no estar.
    public static class TextFormat
    {
        /// El signo menos tipográfico de las maquetas.
        public const char Minus = '\u2212';

        /// 1250 → "1.250".
        public static string Thousands(long value)
        {
            var digits = Math.Abs(value).ToString(System.Globalization.CultureInfo.InvariantCulture);
            var result = new System.Text.StringBuilder();
            for (var i = 0; i < digits.Length; i++)
            {
                if (i > 0 && (digits.Length - i) % 3 == 0) result.Append('.');
                result.Append(digits[i]);
            }

            return value < 0 ? Minus + result.ToString() : result.ToString();
        }

        /// 430 → "+430", −34 → "−34", 0 → "0".
        public static string Signed(long value) => value > 0 ? "+" + Thousands(value) : Thousands(value);

        /// Los segundos del día como "08:40".
        public static string Clock(double secondsIntoDay)
        {
            var minutes = (int)(secondsIntoDay / Core.GameClock.SecondsPerHour * 60.0) % (24 * 60);
            return $"{minutes / 60:00}:{minutes % 60:00}";
        }
    }
}
