using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Una hoja de sprites escrita como mapa de texto (herramientas/arte/sprites): una cabecera con '#' y un carácter por píxel,
    /// '.' transparente y los demás según la paleta. C# puro, para que las pruebas del arte la lean igual que el generador.
    public sealed class PixelSheet
    {
        public const char Transparent = '.';
        // La rampa de la nieve en paleta.txt, y el gris del contorno de los techos y las copas nevadas.
        private const char SnowShadow = '1', Snow = '0', SnowLight = 'A', SnowOutline = 'p';
        private const int LowestSnow = 4;
        private const int OutlinedSnow = 4;
        // Cuánto baja la nieve en cada columna: tramos anchos, no dientes de un píxel.
        private static readonly int[] SnowWave = { 0, 0, 0, 1, 1, 1, 1, 0, 0, -1, -1, -1 };
        private const int ChimneySnow = 2, ChimneyStep = 4, WidestChimney = 10;

        private readonly string[] _rows;

        private PixelSheet(string name, int frameWidth, int frameHeight, int columns, bool pivotBottom, string[] frames, string[] rows)
        {
            Name = name;
            FrameWidth = frameWidth;
            FrameHeight = frameHeight;
            Columns = columns;
            PivotBottom = pivotBottom;
            Frames = frames;
            _rows = rows;
        }

        /// La ruta de la hoja sin extensión, por ejemplo animales/copito.
        public string Name { get; }
        public int FrameWidth { get; }
        public int FrameHeight { get; }
        public int Columns { get; }
        /// Pivote abajo al centro (personajes, animales y objetos) o al centro (tiles, íconos y efectos).
        public bool PivotBottom { get; }
        /// Los nombres de los cuadros en orden; "-" marca un hueco sin cuadro.
        public IReadOnlyList<string> Frames { get; }
        public int Width => _rows[0].Length;
        public int Height => _rows.Length;

        /// El carácter del píxel (x, y), contando desde arriba a la izquierda como en el texto.
        public char At(int x, int y) => _rows[y][x];

        /// Lee la paleta: una línea "c #rrggbb" por color; las que empiezan con '#' son comentarios.
        public static Dictionary<char, Color32> ParsePalette(string text)
        {
            var palette = new Dictionary<char, Color32>();
            foreach (var line in Lines(text).Where(l => !l.StartsWith('#')))
            {
                var parts = line.Split(' ');
                if (parts.Length != 2 || parts[0].Length != 1 || !ColorUtility.TryParseHtmlString(parts[1], out var color))
                    throw new FormatException($"Línea de paleta inválida: \"{line}\"");
                if (parts[0][0] == Transparent || !palette.TryAdd(parts[0][0], color))
                    throw new FormatException($"Carácter de paleta repetido o reservado: '{parts[0][0]}'");
            }

            return palette;
        }

        /// Lee una hoja y comprueba que calce: filas del mismo ancho, cuadros enteros y solo colores de la paleta.
        public static PixelSheet Parse(string text, IReadOnlyDictionary<char, Color32> palette)
        {
            var lines = Lines(text).ToList();
            var header = lines.Where(l => l.StartsWith("# ") && l.Contains(':'))
                .ToDictionary(l => l.Substring(2, l.IndexOf(':') - 2).Trim(), l => l.Substring(l.IndexOf(':') + 1).Trim());
            string Field(string key) => header.TryGetValue(key, out var value) ? value : throw new FormatException($"Falta \"# {key}:\" en la cabecera");
            var name = Field("hoja");
            var size = Field("cuadro").Split('x');
            var rows = lines.Where(l => !l.StartsWith('#')).ToArray();
            var sheet = new PixelSheet(name, int.Parse(size[0]), int.Parse(size[1]), int.Parse(Field("columnas")), Field("pivote") == "abajo",
                Field("cuadros").Split(' ', StringSplitOptions.RemoveEmptyEntries), rows);
            if (rows.Length == 0 || rows.Any(r => r.Length != rows[0].Length)) throw new FormatException($"{name}: las filas no tienen el mismo ancho");
            if (sheet.Width != sheet.Columns * sheet.FrameWidth || sheet.Height % sheet.FrameHeight != 0)
                throw new FormatException($"{name}: {sheet.Width}x{sheet.Height} no calza con cuadros de {sheet.FrameWidth}x{sheet.FrameHeight} en {sheet.Columns} columnas");
            if (sheet.Frames.Count > sheet.Columns * (sheet.Height / sheet.FrameHeight)) throw new FormatException($"{name}: hay más nombres que cuadros");
            var unknown = rows.SelectMany(r => r).Where(c => c != Transparent && !palette.ContainsKey(c)).Distinct().ToList();
            if (unknown.Count > 0) throw new FormatException($"{name}: caracteres fuera de la paleta: {string.Join(" ", unknown)}");
            return sheet;
        }

        /// Cuánto ocupa de verdad el primer cuadro, en píxeles: su ancho pintado y su alto desde el suelo del cuadro.
        public Vector2Int DrawnSize()
        {
            var (left, right, top) = (FrameWidth, -1, FrameHeight);
            for (var y = 0; y < FrameHeight; y++)
                for (var x = 0; x < FrameWidth; x++)
                    if (At(x, y) != Transparent) (left, right, top) = (Math.Min(left, x), Math.Max(right, x), Math.Min(top, y));
            return right < 0 ? Vector2Int.zero : new Vector2Int(right - left + 1, FrameHeight - top);
        }

        /// La misma hoja con otros colores (por ejemplo, el pasto de otra estación).
        public PixelSheet Recolor(string name, IReadOnlyDictionary<char, char> swap) =>
            new PixelSheet(name, FrameWidth, FrameHeight, Columns, PivotBottom, Frames.ToArray(),
                _rows.Select(r => new string(r.Select(c => swap.TryGetValue(c, out var to) ? to : c).ToArray())).ToArray());

        /// La misma hoja nevada: cada columna del dibujo lleva hasta depth píxeles de nieve desde su punta, con el borde irregular y
        /// una sombra fría abajo. Lo que sigue en la casilla de arriba (una cerca que se une) no se nieva, y nada queda enterrado.
        public PixelSheet WithSnow(string name, int depth)
        {
            if (depth < 1) throw new ArgumentOutOfRangeException(nameof(depth));
            var rows = _rows.Select(r => r.ToCharArray()).ToArray();
            for (var left = 0; left < Width; left += FrameWidth)
                for (var top = 0; top < Height; top += FrameHeight) SnowFrame(rows, left, top, depth);
            return new PixelSheet(name, FrameWidth, FrameHeight, Columns, PivotBottom, Frames.ToArray(), rows.Select(r => new string(r)).ToArray());
        }

        private void SnowFrame(char[][] rows, int left, int top, int depth)
        {
            var tops = Enumerable.Range(left, FrameWidth).Select(x => Enumerable.Range(0, FrameHeight).TakeWhile(y => _rows[top + y][x] == Transparent).Count()).ToArray();
            for (var column = 0; column < FrameWidth; column++)
            {
                // Lo muy bajo (una sombra, unas flores) no junta nieve.
                if (tops[column] >= FrameHeight - LowestSnow || (tops[column] == 0 && !PivotBottom)) continue;
                var roof = RoofBelow(tops, column);
                SnowColumn(rows, left + column, top, tops[column], roof < 0 ? depth : ChimneySnow);
                if (roof >= 0) SnowColumn(rows, left + column, top, roof, depth);
            }
        }

        // La altura del techo si la columna es de una chimenea o un asta (algo angosto que sobresale de golpe por los dos lados), o -1.
        private int RoofBelow(int[] tops, int column)
        {
            int Edge(int step)
            {
                for (var i = column; i + step >= 0 && i + step < tops.Length && Math.Abs(i - column) < WidestChimney; i += step)
                    if (Math.Abs(tops[i + step] - tops[i]) >= ChimneyStep) return tops[i + step] > tops[i] ? tops[i + step] : -1;
                return -1;
            }

            var (before, after) = (Edge(-1), Edge(1));
            return before < 0 || after < 0 || Math.Max(before, after) >= FrameHeight - LowestSnow ? -1 : Math.Min(before, after);
        }

        private void SnowColumn(char[][] rows, int x, int top, int first, int depth)
        {
            var tall = 0;
            while (first + tall < FrameHeight && _rows[top + first + tall][x] != Transparent) tall++;
            var column = x % FrameWidth;
            var deep = depth >= OutlinedSnow;
            var snow = Math.Min(depth + (depth > 1 ? SnowWave[column % SnowWave.Length] : 0), tall / 2);
            for (var k = 0; k < snow; k++)
            {
                // Lleva contorno arriba y a los lados: si no, se pierde sobre el suelo nevado.
                var outside = k == 0 || IsOutside(column - 1, x - 1, top + first + k) || IsOutside(column + 1, x + 1, top + first + k);
                var edge = outside && snow > 1;
                rows[top + first + k][x] = edge ? (deep ? SnowOutline : SnowShadow) : deep && k == snow - 1 ? SnowShadow : k <= snow / 2 ? SnowLight : Snow;
            }
        }

        private bool IsOutside(int column, int x, int y) => column < 0 || column >= FrameWidth || _rows[y][x] == Transparent;

        /// La misma hoja con los píxeles de una Texture2D (de abajo hacia arriba); null si no mide lo mismo o usa otros colores.
        public PixelSheet WithPixels(Color32[] pixels, int width, IReadOnlyDictionary<char, Color32> palette)
        {
            if (width != Width || pixels.Length != Width * Height) return null;
            var characters = palette.ToDictionary(p => (p.Value.r, p.Value.g, p.Value.b), p => p.Key);
            var rows = new string[Height];
            for (var y = 0; y < Height; y++)
            {
                var row = new char[Width];
                for (var x = 0; x < Width; x++)
                {
                    var pixel = pixels[(Height - 1 - y) * Width + x];
                    if (pixel.a == 0) row[x] = Transparent;
                    else if (!characters.TryGetValue((pixel.r, pixel.g, pixel.b), out row[x])) return null;
                }

                rows[y] = new string(row);
            }

            return new PixelSheet(Name, FrameWidth, FrameHeight, Columns, PivotBottom, Frames.ToArray(), rows);
        }

        /// Los píxeles para una Texture2D (de abajo hacia arriba).
        public Color32[] Pixels(IReadOnlyDictionary<char, Color32> palette)
        {
            var pixels = new Color32[Width * Height];
            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                {
                    var c = _rows[y][x];
                    pixels[(Height - 1 - y) * Width + x] = c == Transparent ? new Color32(0, 0, 0, 0) : palette[c];
                }

            return pixels;
        }

        /// Los caracteres de un cuadro, fila por fila desde arriba.
        public char[,] Frame(int index)
        {
            var frame = new char[FrameWidth, FrameHeight];
            var x0 = index % Columns * FrameWidth;
            var y0 = index / Columns * FrameHeight;
            for (var y = 0; y < FrameHeight; y++)
                for (var x = 0; x < FrameWidth; x++)
                    frame[x, y] = _rows[y0 + y][x0 + x];
            return frame;
        }

        private static IEnumerable<string> Lines(string text) =>
            text.Replace("\r", "").Split('\n').Select(l => l.TrimEnd()).Where(l => l.Length > 0);
    }
}
