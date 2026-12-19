using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueRanch.Core
{
    /// La luz global según la hora: mezcla los colores de los momentos del día vecinos (GDD, "Luz": mañana dorada,
    /// día neutro, tarde naranja y noche azul). Pasada la última hora vuelve a la primera, cruzando la medianoche.
    public static class DayLight
    {
        /// keys: momentos del día ordenados por hora (0 a 24). hour: la hora con decimales.
        public static Color Evaluate(IReadOnlyList<DayLightKey> keys, float hour)
        {
            if (keys == null) throw new ArgumentNullException(nameof(keys));
            if (keys.Count == 0) throw new ArgumentException("Hace falta al menos un momento del día", nameof(keys));
            for (var i = 1; i < keys.Count; i++)
                if (keys[i].hour < keys[i - 1].hour) throw new ArgumentException("Los momentos del día van ordenados por hora", nameof(keys));
            hour = Mathf.Repeat(hour, 24f);
            for (var i = 0; i < keys.Count; i++)
            {
                var from = keys[(i + keys.Count - 1) % keys.Count];
                var to = keys[i];
                if (hour > to.hour) continue;
                // Entre el último del día anterior y el primero de hoy, la espera cruza la medianoche.
                var start = i == 0 ? from.hour - 24f : from.hour;
                return Mix(from, to, start, hour);
            }

            var last = keys[keys.Count - 1];
            return Mix(last, keys[0], last.hour, hour, keys[0].hour + 24f);
        }

        private static Color Mix(DayLightKey from, DayLightKey to, float start, float hour, float? end = null)
        {
            var span = (end ?? to.hour) - start;
            return span <= 0f ? to.color : Color.Lerp(from.color, to.color, (hour - start) / span);
        }
    }
}
