using System;
using UnityEngine;

namespace RescueRanch.View
{
    /// Las curvas de las animaciones chicas, en funciones puras para probarlas.
    public static class Feel
    {
        /// La escala del objeto recién puesto a los t segundos: primero se estira hacia arriba, después se aplasta y vuelve
        /// a 1 al terminar. El área se mantiene más o menos (cuando crece Y, X se achica).
        public static Vector2 Squash(float t, float duration, float amount)
        {
            if (duration <= 0f || t >= duration || t < 0f) return Vector2.one;
            // Una oscilación amortiguada: sube, baja y se apaga.
            var phase = t / duration;
            var y = 1f + amount * Mathf.Sin(phase * Mathf.PI * 2f) * (1f - phase);
            return new Vector2(1f / y, y);
        }

        // En diagonal, un eje tiene que ganar por este factor para cambiar la dirección.
        private const float DiagonalBand = 1.5f;

        /// Hacia dónde mira quien se movió delta: 0 abajo, 1 de lado (flip: a la izquierda), 2 arriba. En diagonal sigue
        /// mirando a donde miraba si esa dirección es parte del movimiento, y si no, hacia el eje que más avanza: comparar
        /// dx con dy en cada cuadro lo haría saltar entre lado y arriba, porque el redondeo cambia cuál es mayor.
        public static (int direction, bool flip) Facing(Vector2 delta, int direction, bool flip)
        {
            if (direction < 0 || direction > 2) throw new ArgumentOutOfRangeException(nameof(direction));
            var ax = Mathf.Abs(delta.x);
            var ay = Mathf.Abs(delta.y);
            if (ax > ay * DiagonalBand) return Side(delta);
            if (ay > ax * DiagonalBand) return Vertical(delta);
            var keeps = direction == 1 ? flip == (delta.x < 0f) : direction == 2 ? delta.y > 0f : delta.y < 0f;
            if (keeps) return (direction, flip);
            return ax >= ay ? Side(delta) : Vertical(delta);
        }

        private static (int, bool) Side(Vector2 delta) => (1, delta.x < 0f);

        private static (int, bool) Vertical(Vector2 delta) => (delta.y > 0f ? 2 : 0, false);

        /// El rebote al caminar: siempre hacia arriba, de 0 a height, redondeado a píxeles enteros.
        public static float Bob(float time, float speed, float height) => SnapToPixel(Mathf.Abs(Mathf.Sin(time * speed * Mathf.PI)) * height);

        /// El salto del conejo en un paseo: un arco que vale 0 al empezar y al llegar.
        public static float Hop(float progress, float height) => SnapToPixel(Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI) * height);

        /// Cuánto subió y qué tan visible es el corazón (o la nota) a los t segundos.
        public static (float rise, float alpha) Reaction(float t, float duration, float rise)
        {
            if (duration <= 0f) return (rise, 0f);
            var phase = Mathf.Clamp01(t / duration);
            return (SnapToPixel(rise * (1f - (1f - phase) * (1f - phase))), phase < 0.6f ? 1f : 1f - (phase - 0.6f) / 0.4f);
        }

        /// Un punto al azar dentro del recinto, dejando media casilla de margen con la cerca.
        public static Vector2 WanderTarget(Rect area, float randomX, float randomY)
        {
            var inner = new Rect(area.x + 0.5f, area.y + 0.5f, Mathf.Max(0f, area.width - 1f), Mathf.Max(0f, area.height - 1f));
            return new Vector2(inner.x + inner.width * Mathf.Clamp01(randomX), inner.y + inner.height * Mathf.Clamp01(randomY));
        }

        /// Redondea a 1/16 de casilla: así lo que se mueve no queda entre dos píxeles.
        public static float SnapToPixel(float value) => Mathf.Round(value * 16f) / 16f;
    }
}
