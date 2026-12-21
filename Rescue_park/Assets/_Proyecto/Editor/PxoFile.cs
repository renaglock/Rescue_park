using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Escribe una hoja de sprites como proyecto de Pixelorama 1.2.4 (.pxo): un ZIP con data.json y los píxeles RGBA de cada
    /// cuadro. El formato sale del código de Pixelorama (OpenSave.gd y Project.gd, licencia MIT). Lleva los cuadros en orden,
    /// una etiqueta por animación, guías cada 16 px y el perfil de exportación con las columnas de la hoja, para que
    /// "--export --spritesheet" devuelva la misma imagen.
    public static class PxoFile
    {
        private const int PxoVersion = 8;
        private const int TileSize = 16;
        private const int Fps = 8;
        private const int PaletteWidth = 8;
        // Export.gd: Orientation.ROWS llena filas de lines_count cuadros.
        private const string OrientationRows = "1";
        private const string TabSpritesheet = "1";
        private const string DirectionForward = "0";
        private static readonly string[] TagColors = { "78a94bff", "4593b3ff", "e8915cff", "b9a0e8ff", "f2c14eff", "f4a7c0ff" };

        /// Los bytes del .pxo de la hoja.
        public static byte[] Write(PixelSheet sheet, IReadOnlyDictionary<char, Color32> palette)
        {
            if (sheet == null) throw new ArgumentNullException(nameof(sheet));
            if (palette == null) throw new ArgumentNullException(nameof(palette));
            using var stream = new MemoryStream();
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                Add(zip, "data.json", Encoding.UTF8.GetBytes(JsonUtility.ToJson(Data(sheet))));
                Add(zip, "mimetype", Encoding.UTF8.GetBytes("application/x-pixelorama"));
                for (var i = 0; i < sheet.Frames.Count; i++) Add(zip, $"image_data/frames/{i + 1}/layer_1", Rgba(sheet.Frame(i), palette));
            }

            return stream.ToArray();
        }

        /// La paleta del juego en el formato de paletas de Pixelorama, para pintar con los mismos colores.
        public static string Palette(IReadOnlyDictionary<char, Color32> palette)
        {
            var colors = palette.Values.Select((c, i) => new PaletteColorJson { color = $"({Channel(c.r)}, {Channel(c.g)}, {Channel(c.b)}, 1)", index = i }).ToArray();
            return JsonUtility.ToJson(new PaletteJson { colors = colors, height = (colors.Length + PaletteWidth - 1) / PaletteWidth }, true);
        }

        // Un cuarto de paso más arriba: Godot pasa el color a 8 bits cortando los decimales, y sin esto 47 podría pintarse como 46.
        private static string Channel(byte value) => ((value + 0.25f) / 255f).ToString("0.000000", CultureInfo.InvariantCulture);

        /// Las animaciones de la hoja, como las etiquetas de Pixelorama: los cuadros seguidos que se llaman igual menos el número,
        /// contados desde 1.
        public static List<(string name, int from, int to)> Tags(IReadOnlyList<string> frames)
        {
            var tags = new List<(string name, int from, int to)>();
            for (var i = 0; i < frames.Count; i++)
            {
                if (frames[i] == "-") continue;
                var name = frames[i].TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
                var last = tags.Count - 1;
                if (last >= 0 && tags[last].name == name && tags[last].to == i) tags[last] = (name, tags[last].from, i + 1);
                else tags.Add((name, i + 1, i + 1));
            }

            return tags;
        }

        /// Qué cambió en los cuadros o en la exportación de un .pxo retocado, que haría que el juego muestre otro dibujo; null si
        /// calza con su hoja.
        public static string Mismatch(byte[] pxo, PixelSheet sheet)
        {
            using var zip = new ZipArchive(new MemoryStream(pxo));
            var entry = zip.GetEntry("data.json");
            if (entry == null) return "no es un proyecto de Pixelorama 1.x";
            var data = JsonUtility.FromJson<ProjectJson>(new StreamReader(entry.Open()).ReadToEnd());
            if (data.size_x != sheet.FrameWidth || data.size_y != sheet.FrameHeight)
                return $"cada cuadro mide {data.size_x}×{data.size_y} y tiene que medir {sheet.FrameWidth}×{sheet.FrameHeight}";
            // Cada cuadro lleva su nombre desde el borrador. Un cuadro nuevo, o de un proyecto hecho desde cero, viene sin nombre.
            var names = data.frames.Select(f => f.user_data ?? "").ToArray();
            if (names.Length != sheet.Frames.Count || names.Where((n, i) => n.Length > 0 && n != sheet.Frames[i]).Any())
                return $"los cuadros tienen que ser estos {sheet.Frames.Count} y en este orden: {string.Join(", ", sheet.Frames)}. Con uno de más, de menos o cambiado de lugar, las animaciones muestran otro dibujo";
            var export = data.export_profile;
            if (export.orientation != OrientationRows || export.lines_count != sheet.Columns.ToString() || export.direction != DirectionForward)
                return $"en Archivo > Exportar > Hoja de sprites, deja la orientación en filas, con {sheet.Columns} cuadros por fila y la dirección hacia adelante, y guárdalo de nuevo";
            return null;
        }

        /// Si el .pxo lo guardó Pixelorama (le agrega una vista previa) y no Write: puede tener trabajo del usuario.
        public static bool SavedByUser(byte[] pxo)
        {
            using var zip = new ZipArchive(new MemoryStream(pxo));
            return zip.GetEntry("preview.png") != null;
        }

        private static void Add(ZipArchive zip, string name, byte[] bytes)
        {
            using var entry = zip.CreateEntry(name).Open();
            entry.Write(bytes, 0, bytes.Length);
        }

        // Fila por fila desde arriba, como Image.FORMAT_RGBA8 de Godot.
        private static byte[] Rgba(char[,] frame, IReadOnlyDictionary<char, Color32> palette)
        {
            int width = frame.GetLength(0), height = frame.GetLength(1);
            var bytes = new byte[width * height * 4];
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    if (frame[x, y] == PixelSheet.Transparent) continue;
                    var color = palette[frame[x, y]];
                    var i = (y * width + x) * 4;
                    bytes[i] = color.r;
                    bytes[i + 1] = color.g;
                    bytes[i + 2] = color.b;
                    bytes[i + 3] = 255;
                }

            return bytes;
        }

        private static ProjectJson Data(PixelSheet sheet) => new ProjectJson
        {
            size_x = sheet.FrameWidth,
            size_y = sheet.FrameHeight,
            tile_mode_x_basis_x = sheet.FrameWidth,
            tile_mode_y_basis_y = sheet.FrameHeight,
            layers = new[] { new LayerJson() },
            tags = Tags(sheet.Frames).Select((t, i) => new TagJson { name = t.name, color = TagColors[i % TagColors.Length], from = t.from, to = t.to }).ToArray(),
            guides = Guides(sheet).ToArray(),
            frames = sheet.Frames.Select(f => new FrameJson { user_data = f, cels = new[] { new CelJson { image_size = $"Vector2i({sheet.FrameWidth}, {sheet.FrameHeight})" } } }).ToArray(),
            export_profile = new ExportJson { lines_count = sheet.Columns.ToString() }
        };

        // Guide.gd: el tipo 0 es horizontal y el 1, vertical. Un cuadro de 16×16 no lleva.
        private static IEnumerable<GuideJson> Guides(PixelSheet sheet)
        {
            for (var y = TileSize; y < sheet.FrameHeight; y += TileSize) yield return new GuideJson { type = 0, pos = y };
            for (var x = TileSize; x < sheet.FrameWidth; x += TileSize) yield return new GuideJson { type = 1, pos = x };
        }

        // Los nombres de los campos son los de data.json: JsonUtility los escribe tal cual.
        [Serializable]
        private sealed class ProjectJson
        {
            public string pixelorama_version = "v1.2.4-stable";
            public int pxo_version = PxoVersion;
            public int size_x, size_y;
            // Image.FORMAT_RGBA8.
            public int color_mode = 5;
            public int tile_mode_x_basis_x, tile_mode_x_basis_y, tile_mode_y_basis_x, tile_mode_y_basis_y;
            public LayerJson[] layers;
            public TagJson[] tags;
            public GuideJson[] guides;
            public FrameJson[] frames;
            public int fps = Fps;
            public ExportJson export_profile;
        }

        [Serializable]
        private sealed class LayerJson
        {
            public string name = "Dibujo";
            public bool visible = true;
            public bool locked;
            public int blend_mode;
            public bool clipping_mask;
            public float opacity = 1f;
            public int parent = -1;
            public int type;
        }

        [Serializable]
        private sealed class TagJson
        {
            public string name, color;
            public int from, to;
        }

        [Serializable]
        private sealed class GuideJson
        {
            public int type, pos;
        }

        [Serializable]
        private sealed class FrameJson
        {
            public CelJson[] cels;
            public float duration = 1f;
            public string user_data;
        }

        [Serializable]
        private sealed class CelJson
        {
            public float opacity = 1f;
            public int z_index;
            public string image_size;
        }

        [Serializable]
        private sealed class PaletteJson
        {
            public string comment = "Rescue Ranch: la paleta del juego (herramientas/arte/sprites/paleta.txt)";
            public PaletteColorJson[] colors;
            public int width = PaletteWidth;
            public int height;
        }

        [Serializable]
        private sealed class PaletteColorJson
        {
            public string color;
            public int index;
        }

        // Cada valor va como texto de Godot (var_to_str).
        [Serializable]
        private sealed class ExportJson
        {
            public string current_tab = TabSpritesheet;
            public string orientation = OrientationRows;
            public string lines_count;
            public string direction = DirectionForward;
        }
    }
}
