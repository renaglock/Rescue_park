using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueRanch.View
{
    /// Dónde se para cada animal de un recinto: lejos de donde están o van los demás, nunca encima de un objeto y sin pisar
    /// ninguno en el camino. Prueba lugares al azar y se queda con el primero libre; si el recinto está muy lleno, con el mejor, que
    /// puede ser donde ya está.
    public static class RestingSpots
    {
        private const int Tries = 40;
        private const int WaySteps = 6;
        // Cada cuánto se mira si el camino pisa un objeto, en casillas.
        private const float WayCheck = 0.1f;
        // A lo alto se pueden acercar más que a lo ancho: el de atrás se sigue viendo sobre el de adelante.
        private const float DepthShare = 0.8f;
        private const float MinDepth = 0.7f;
        // Más arriba o más abajo de esto, ni el animal tapa al objeto ni el objeto al animal.
        private const float ItemDepth = 0.9f;
        private const float FenceMargin = 0.5f;
        // Cuánto pesa no taparse, al lado de no pegarse a un objeto y de no cruzarse con nadie en el camino.
        private const float Apart = 6f;
        // Quedarse donde está vale un poco menos que un lugar igual de bueno: en un recinto lleno también pasean.
        private const float StayingCost = 1f;
        // El puntaje de un lugar sin nada cerca.
        private const float Free = Apart + 2f;

        /// Un lugar para un animal de ese tamaño dibujado (en casillas). others: dónde están o van los demás, con su tamaño; items:
        /// las casillas con objetos; random: un número de 0 a 1; current: dónde está ahora, si ya está en el recinto.
        public static Vector2 Pick(Rect home, Vector2 size, IReadOnlyList<(Vector2 spot, Vector2 size)> others, IReadOnlyList<Vector2Int> items, Func<float> random,
            Vector2? current = null)
        {
            if (others == null) throw new ArgumentNullException(nameof(others));
            if (items == null) throw new ArgumentNullException(nameof(items));
            if (random == null) throw new ArgumentNullException(nameof(random));
            var side = Mathf.Max(FenceMargin, size.x / 2f);
            var inner = Rect.MinMaxRect(home.xMin + side, home.yMin + FenceMargin, Mathf.Max(home.xMin + side, home.xMax - side), Mathf.Max(home.yMin + FenceMargin, home.yMax - FenceMargin));
            var (best, bestScore) = current is { } now && inner.Contains(now) ? (now, Score(now, now, size, others, items) - StayingCost) : (inner.center, float.NegativeInfinity);
            for (var i = 0; i < Tries; i++)
            {
                var spot = new Vector2(Mathf.Lerp(inner.xMin, inner.xMax, random()), Mathf.Lerp(inner.yMin, inner.yMax, random()));
                var score = Score(current ?? spot, spot, size, others, items);
                if (score >= Free) return spot;
                if (score > bestScore) (best, bestScore) = (spot, score);
            }

            return best;
        }

        // Lo peor es pisar un objeto; después, taparse entre ellos, y al final, cruzarse con otro en el camino.
        private static float Score(Vector2 from, Vector2 spot, Vector2 size, IReadOnlyList<(Vector2 spot, Vector2 size)> others, IReadOnlyList<Vector2Int> items) =>
            CrossesItem(from, spot, items) ? -Free : Apart * FromOthers(spot, size, others) + FromItems(spot, size, items) + OnTheWay(from, spot, size, others);

        private static float OnTheWay(Vector2 from, Vector2 spot, Vector2 size, IReadOnlyList<(Vector2 spot, Vector2 size)> others)
        {
            var nearest = 1f;
            for (var i = 1; i < WaySteps; i++) nearest = Mathf.Min(nearest, FromOthers(Vector2.Lerp(from, spot, (float)i / WaySteps), size, others));
            return nearest;
        }

        /// Si en línea recta de from a to se pisa la casilla de un objeto.
        public static bool CrossesItem(Vector2 from, Vector2 to, IReadOnlyList<Vector2Int> items)
        {
            var steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, to) / WayCheck));
            for (var i = 0; i <= steps; i++)
                if (OnItem(Vector2.Lerp(from, to, (float)i / steps), items)) return true;
            return false;
        }

        /// Cuán separados están dos animales: desde 1 no se tapan.
        public static float Separation(Vector2 a, Vector2 sizeA, Vector2 b, Vector2 sizeB)
        {
            var width = (sizeA.x + sizeB.x) / 2f;
            // El que tapa es el de adelante, el de más abajo.
            var depth = Mathf.Max(MinDepth, (a.y < b.y ? sizeA.y : sizeB.y) * DepthShare);
            return Mathf.Max(Mathf.Abs(a.x - b.x) / width, Mathf.Abs(a.y - b.y) / depth);
        }

        /// Si ese punto cae en la casilla de un objeto.
        public static bool OnItem(Vector2 spot, IReadOnlyList<Vector2Int> items)
        {
            var cell = Vector2Int.FloorToInt(spot);
            for (var i = 0; i < items.Count; i++)
                if (items[i] == cell) return true;
            return false;
        }

        private static float FromOthers(Vector2 spot, Vector2 size, IReadOnlyList<(Vector2 spot, Vector2 size)> others)
        {
            var nearest = 1f;
            for (var i = 0; i < others.Count; i++) nearest = Mathf.Min(nearest, Separation(spot, size, others[i].spot, others[i].size));
            return nearest;
        }

        private static float FromItems(Vector2 spot, Vector2 size, IReadOnlyList<Vector2Int> items)
        {
            var nearest = 1f;
            for (var i = 0; i < items.Count; i++)
            {
                var separation = Mathf.Max(Mathf.Abs(spot.x - items[i].x - 0.5f) / ((1f + size.x) / 2f), Mathf.Abs(spot.y - items[i].y) / ItemDepth);
                nearest = Mathf.Min(nearest, separation);
            }

            return nearest;
        }
    }
}
