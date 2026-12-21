using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// La hoja de contacto que mira el director de arte (tanda del 21, tarea 2): la hoja a ×8 sobre un damero, con la grilla
    /// de los cuadros, y debajo la misma hoja a ×1, a tamaño real, sobre pasto y sobre camino.
    public static class ContactSheet
    {
        public const int Scale = 8;
        public const int Margin = 8;
        private static readonly Color32 Background = new Color32(96, 96, 104, 255);
        private static readonly Color32 CheckerLight = new Color32(112, 112, 120, 255);
        private static readonly Color32 CheckerDark = new Color32(88, 88, 96, 255);
        private static readonly Color32 Grid = new Color32(40, 40, 48, 255);

        /// La hoja de contacto de sheet. grass y path son los tiles de fondo de las copias a ×1. Quien la pide la destruye.
        public static Texture2D Build(PixelSheet sheet, IReadOnlyDictionary<char, Color32> palette, char[,] grass, char[,] path)
        {
            if (sheet == null) throw new ArgumentNullException(nameof(sheet));
            if (palette == null) throw new ArgumentNullException(nameof(palette));
            if (grass == null) throw new ArgumentNullException(nameof(grass));
            if (path == null) throw new ArgumentNullException(nameof(path));
            var canvas = new Canvas(Mathf.Max(sheet.Width * Scale, 2 * sheet.Width + 3 * Margin), sheet.Height * Scale + sheet.Height + 2 * Margin);
            for (var y = 0; y < sheet.Height * Scale; y++)
                for (var x = 0; x < sheet.Width * Scale; x++)
                    canvas.Put(x, y, Zoomed(sheet, palette, x, y));
            var top = sheet.Height * Scale + Margin;
            Copy(canvas, sheet, palette, grass, Margin, top);
            Copy(canvas, sheet, palette, path, 2 * Margin + sheet.Width, top);
            var texture = new Texture2D(canvas.Width, canvas.Height, TextureFormat.RGBA32, false);
            texture.SetPixels32(canvas.Pixels);
            texture.Apply();
            return texture;
        }

        // Un píxel de la vista a ×8: el color, o donde es transparente, la grilla en el borde de cada cuadro o el damero. La grilla
        // no tapa el arte: un contorno en el borde del cuadro se ve entero.
        private static Color32 Zoomed(PixelSheet sheet, IReadOnlyDictionary<char, Color32> palette, int x, int y)
        {
            var c = sheet.At(x / Scale, y / Scale);
            if (c != PixelSheet.Transparent) return palette[c];
            if (x % (sheet.FrameWidth * Scale) == 0 || y % (sheet.FrameHeight * Scale) == 0) return Grid;
            return (x / Scale + y / Scale) % 2 == 0 ? CheckerLight : CheckerDark;
        }

        // La hoja a ×1, con su esquina de arriba a la izquierda en (left, top), sobre el tile repetido.
        private static void Copy(Canvas canvas, PixelSheet sheet, IReadOnlyDictionary<char, Color32> palette, char[,] tile, int left, int top)
        {
            for (var y = 0; y < sheet.Height; y++)
                for (var x = 0; x < sheet.Width; x++)
                {
                    var c = sheet.At(x, y);
                    if (c == PixelSheet.Transparent) c = tile[x % tile.GetLength(0), y % tile.GetLength(1)];
                    // Un tile con huecos deja ver el fondo.
                    if (c != PixelSheet.Transparent) canvas.Put(left + x, top + y, palette[c]);
                }
        }

        private sealed class Canvas
        {
            public readonly int Width;
            public readonly int Height;
            public readonly Color32[] Pixels;

            public Canvas(int width, int height)
            {
                Width = width;
                Height = height;
                Pixels = new Color32[width * height];
                for (var i = 0; i < Pixels.Length; i++) Pixels[i] = Background;
            }

            // y crece hacia abajo, como en las hojas de texto; la textura va de abajo hacia arriba.
            public void Put(int x, int y, Color32 color) => Pixels[(Height - 1 - y) * Width + x] = color;
        }
    }
}
