using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Controles automáticos del arte (tanda del 21, tarea 2). Trabajan sobre los caracteres de un cuadro como los da
    /// PixelSheet.Frame: frame[x, y], con y hacia abajo y PixelSheet.Transparent como transparente.
    public static class ArtChecks
    {
        /// Los colores del contorno: oscuros, sin ser negro (GDD, "Estilo y tono", y docs/arte.md, "Contornos").
        public static readonly IReadOnlyList<string> OutlineColors = new[] { "#46303f", "#2e2438", "#4a2b33", "#22443e", "#6e5a70" };

        // Hasta dónde se corre todo el cuerpo entre dos cuadros antes de compararlos: el salto de Copito sube 3 píxeles.
        private const int MaxShiftX = 2;
        private const int MaxShiftY = 3;

        /// Píxeles opacos sin ningún vecino opaco, ni siquiera en diagonal.
        public static List<Vector2Int> StrayPixels(char[,] frame)
        {
            Validate(frame);
            var stray = new List<Vector2Int>();
            for (var y = 0; y < frame.GetLength(1); y++)
                for (var x = 0; x < frame.GetLength(0); x++)
                    if (Opaque(frame, x, y) && CountAround(x, y, true, (nx, ny) => Opaque(frame, nx, ny)) == 0)
                        stray.Add(new Vector2Int(x, y));
            return stray;
        }

        /// Píxeles del borde de la figura (tocan uno transparente o el borde del cuadro) que no son del contorno: un hueco.
        public static List<Vector2Int> OutlineGaps(char[,] frame, ICollection<char> outline)
        {
            Validate(frame);
            if (outline == null) throw new ArgumentNullException(nameof(outline));
            var gaps = new List<Vector2Int>();
            for (var y = 0; y < frame.GetLength(1); y++)
                for (var x = 0; x < frame.GetLength(0); x++)
                    if (Opaque(frame, x, y) && !outline.Contains(frame[x, y]) && CountAround(x, y, false, (nx, ny) => !Opaque(frame, nx, ny)) > 0)
                        gaps.Add(new Vector2Int(x, y));
            return gaps;
        }

        /// Las filas vacías bajo la figura: 0 si apoya en la última fila del cuadro.
        public static int FeetGap(char[,] frame)
        {
            Validate(frame);
            var height = frame.GetLength(1);
            for (var y = height - 1; y >= 0; y--)
                for (var x = 0; x < frame.GetLength(0); x++)
                    if (Opaque(frame, x, y))
                        return height - 1 - y;
            return height;
        }

        /// Cuántos píxeles salta la figura al espejarla: la diferencia entre su margen izquierdo y el derecho.
        public static int MirrorShift(char[,] frame)
        {
            Validate(frame);
            int width = frame.GetLength(0), left = width, right = -1;
            for (var y = 0; y < frame.GetLength(1); y++)
                for (var x = 0; x < width; x++)
                {
                    if (!Opaque(frame, x, y)) continue;
                    left = Mathf.Min(left, x);
                    right = Mathf.Max(right, x);
                }

            return right < 0 ? 0 : Mathf.Abs(left - (width - 1 - right));
        }

        /// Si b se parece más al espejo de a que a a: un cuadro de lado dibujado mirando hacia el otro lado.
        public static bool FacesOpposite(char[,] a, char[,] b)
        {
            ValidatePair(a, b);
            int width = a.GetLength(0), same = 0, mirrored = 0;
            for (var y = 0; y < a.GetLength(1); y++)
                for (var x = 0; x < width; x++)
                {
                    if (a[x, y] == b[x, y]) same++;
                    if (a[width - 1 - x, y] == b[x, y]) mirrored++;
                }

            return mirrored > same;
        }

        /// Los píxeles que cambian solos entre dos cuadros seguidos, sin ningún vecino que cambie con ellos, después de correr b
        /// entero lo que más lo acerque a a (así un salto o un paso no cuentan). Un cambio suelto es un píxel que aparece y
        /// desaparece en una parte quieta: temblor.
        public static int LoneChanges(char[,] a, char[,] b)
        {
            ValidatePair(a, b);
            int bestCount = int.MaxValue, bestLone = 0;
            for (var dx = -MaxShiftX; dx <= MaxShiftX; dx++)
                for (var dy = -MaxShiftY; dy <= MaxShiftY; dy++)
                {
                    var changed = Changes(a, b, dx, dy);
                    if (changed.Count > bestCount) continue;
                    // Si dos corrimientos cambian lo mismo, gana el de menos cambios sueltos: no depende del orden de los bucles.
                    var lone = Lone(changed);
                    if (changed.Count < bestCount || lone < bestLone)
                    {
                        bestCount = changed.Count;
                        bestLone = lone;
                    }
                }

            return bestLone;
        }

        private static int Lone(HashSet<Vector2Int> changed)
        {
            var lone = 0;
            foreach (var p in changed)
                if (CountAround(p.x, p.y, true, (nx, ny) => changed.Contains(new Vector2Int(nx, ny))) == 0)
                    lone++;
            return lone;
        }

        // Los píxeles donde a no coincide con b corrido en (dx, dy).
        private static HashSet<Vector2Int> Changes(char[,] a, char[,] b, int dx, int dy)
        {
            var changed = new HashSet<Vector2Int>();
            for (var y = 0; y < a.GetLength(1); y++)
                for (var x = 0; x < a.GetLength(0); x++)
                    if (a[x, y] != At(b, x - dx, y - dy))
                        changed.Add(new Vector2Int(x, y));
            return changed;
        }

        private static int CountAround(int x, int y, bool diagonals, Func<int, int, bool> test)
        {
            var count = 0;
            for (var dy = -1; dy <= 1; dy++)
                for (var dx = -1; dx <= 1; dx++)
                    if ((dx != 0 || dy != 0) && (diagonals || dx == 0 || dy == 0) && test(x + dx, y + dy))
                        count++;
            return count;
        }

        private static bool Opaque(char[,] frame, int x, int y) => At(frame, x, y) != PixelSheet.Transparent;

        // Fuera del cuadro todo es transparente.
        private static char At(char[,] frame, int x, int y) =>
            x >= 0 && y >= 0 && x < frame.GetLength(0) && y < frame.GetLength(1) ? frame[x, y] : PixelSheet.Transparent;

        private static void Validate(char[,] frame)
        {
            if (frame == null) throw new ArgumentNullException(nameof(frame));
        }

        private static void ValidatePair(char[,] a, char[,] b)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            if (b == null) throw new ArgumentNullException(nameof(b));
            if (a.GetLength(0) != b.GetLength(0) || a.GetLength(1) != b.GetLength(1))
                throw new ArgumentException("Los dos cuadros deben medir lo mismo", nameof(b));
        }
    }
}
