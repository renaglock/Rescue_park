using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using RescueRanch.View;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace RescueRanch.EditorTools
{
    /// Convierte los mapas de texto de herramientas/arte/sprites en hojas de sprites (Arte/Generado), exporta los .pxo de
    /// herramientas/arte/pixelorama a Arte/Final con Pixelorama, y arma Arte/Arte.asset (ArtLibrary). Un sprite de Final
    /// gana siempre: lo que se retoca a mano nunca se pisa. Deja vistas a ×8 en Logs/arte para revisarlas.
    /// En modo batch: -executeMethod RescueRanch.EditorTools.ArtGenerator.Generate
    public static class ArtGenerator
    {
        public const string GeneratedFolder = "Assets/_Proyecto/Arte/Generado";
        public const string FinalFolder = "Assets/_Proyecto/Arte/Final";
        public const string LibraryPath = "Assets/_Proyecto/Arte/Arte.asset";
        public const int PixelsPerUnit = 16;
        private const int PreviewScale = 8;

        /// herramientas/arte, fuera del proyecto de Unity.
        public static string ArtFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "herramientas", "arte"));
        public static string SpritesFolder => Path.Combine(ArtFolder, "sprites");

        [MenuItem("Rescue Ranch/Generar arte")]
        public static void Generate()
        {
            ExportPixelorama();
            var palette = PixelSheet.ParsePalette(File.ReadAllText(Path.Combine(SpritesFolder, "paleta.txt")));
            var sheets = LoadSheets(palette);
            foreach (var sheet in sheets)
            {
                var texture = new Texture2D(sheet.Width, sheet.Height, TextureFormat.RGBA32, false);
                texture.SetPixels32(sheet.Pixels(palette));
                texture.Apply();
                Write(Path.Combine(GeneratedFolder, sheet.Name + ".png"), texture.EncodeToPNG());
                Write(Path.Combine(Application.dataPath, "..", "Logs", "arte", sheet.Name + ".png"), Preview(texture).EncodeToPNG());
                Object.DestroyImmediate(texture);
            }

            AssetDatabase.Refresh();
            var library = AssetDatabase.LoadAssetAtPath<ArtLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<ArtLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            library.Set(sheets.Select(Import).ToArray(), ItemArt());
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ArtGenerator] {sheets.Count} hojas en {GeneratedFolder}; vistas a ×{PreviewScale} en Logs/arte");
        }

        /// Las hojas de texto y sus variantes de estación (estaciones.txt).
        public static List<PixelSheet> LoadSheets(IReadOnlyDictionary<char, Color32> palette)
        {
            var sheets = Directory.GetFiles(SpritesFolder, "*.txt", SearchOption.AllDirectories)
                .Where(f => File.ReadLines(f).FirstOrDefault()?.StartsWith("# hoja:") == true)
                .OrderBy(f => f)
                .Select(f => PixelSheet.Parse(File.ReadAllText(f), palette))
                .ToList();
            foreach (var line in DataLines("estaciones.txt"))
            {
                var parts = line.Split(' ');
                var source = sheets.FirstOrDefault(s => s.Name == parts[0]) ?? throw new FileNotFoundException($"estaciones.txt: no existe la hoja {parts[0]}");
                var swap = parts.Skip(2).ToDictionary(p => p[0], p => p[2]);
                if (swap.Values.Any(c => !palette.ContainsKey(c))) throw new InvalidDataException($"estaciones.txt: color fuera de la paleta en \"{line}\"");
                sheets.Add(source.Recolor($"{parts[0]}_{parts[1]}", swap));
            }

            return sheets;
        }

        // Los .pxo de herramientas/arte/pixelorama pasan a PNG en Arte/Final, con la misma ruta (cuadros en una fila).
        private static void ExportPixelorama()
        {
            var folder = Path.Combine(ArtFolder, "pixelorama");
            if (!Directory.Exists(folder)) return;
            string exe = null;
            foreach (var pxo in Directory.GetFiles(folder, "*.pxo", SearchOption.AllDirectories))
            {
                // La ruta se lee solo si hay algo que exportar: sin .pxo, Generar arte no necesita rutas.local.json.
                exe ??= ToolPaths.Load().pixelorama;
                var relative = Path.ChangeExtension(Path.GetRelativePath(folder, pxo), ".png");
                var output = Path.GetFullPath(Path.Combine(FinalFolder, relative));
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                if (!File.Exists(exe))
                {
                    Debug.LogWarning($"[ArtGenerator] No está Pixelorama en \"{exe}\" (herramientas/rutas.local.json): exporta {relative} a mano a {FinalFolder}");
                    return;
                }

                var info = new ProcessStartInfo(exe, $"--headless --quit -- \"{pxo}\" --export --spritesheet --output \"{output}\"")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using var process = new Process { StartInfo = info };
                // Las dos salidas se leen a la vez y se descartan: leer una tras otra puede trabar a Pixelorama si la otra se llena.
                process.OutputDataReceived += (_, __) => { };
                process.ErrorDataReceived += (_, __) => { };
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                if (!process.WaitForExit(60000))
                {
                    process.Kill();
                    Debug.LogWarning($"[ArtGenerator] Pixelorama tardó más de un minuto con {pxo}: se cerró");
                }
                else if (!File.Exists(output)) Debug.LogWarning($"[ArtGenerator] Pixelorama no exportó {pxo}");
            }
        }

        // Configura la importación (GDD: 16 PPU, Point, sin compresión) y corta los cuadros con su pivote. Si hay una versión
        // en Final, esa es la que se corta y se usa.
        private static ArtLibrary.Sheet Import(PixelSheet sheet)
        {
            var final = Path.Combine(FinalFolder, sheet.Name + ".png").Replace('\\', '/');
            var path = File.Exists(final) ? final : Path.Combine(GeneratedFolder, sheet.Name + ".png").Replace('\\', '/');
            var importer = ConfigureImporter(path);

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var columns = Mathf.Max(1, texture.width / sheet.FrameWidth);
            var prefix = Path.GetFileName(sheet.Name);
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            // Se conservan los ids de los cuadros que ya existían: las escenas y los assets que los usan no se rompen.
            var oldIds = provider.GetSpriteRects().GroupBy(r => r.name).ToDictionary(g => g.Key, g => g.First().spriteID);
            var rects = FrameRects(sheet, texture.height, columns, prefix, oldIds);
            provider.SetSpriteRects(rects.ToArray());
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();

            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);
            return new ArtLibrary.Sheet
            {
                name = sheet.Name,
                frames = sheet.Frames.ToArray(),
                sprites = sheet.Frames.Select(f => sprites.TryGetValue($"{prefix}_{f}", out var s) ? s : null).ToArray()
            };
        }

        // GDD: 16 PPU, Point, sin compresión ni mipmaps, recortado en cuadros.
        private static TextureImporter ConfigureImporter(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return importer;
        }

        // Un rectángulo por cuadro con nombre ("-" es un hueco), de arriba a la izquierda, con el pivote de la hoja.
        private static List<SpriteRect> FrameRects(PixelSheet sheet, int textureHeight, int columns, string prefix, Dictionary<string, GUID> oldIds)
        {
            var rects = new List<SpriteRect>();
            for (var i = 0; i < sheet.Frames.Count; i++)
            {
                if (sheet.Frames[i] == "-") continue;
                var row = i / columns;
                var name = $"{prefix}_{sheet.Frames[i]}";
                rects.Add(new SpriteRect
                {
                    name = name,
                    spriteID = oldIds.TryGetValue(name, out var id) ? id : GUID.Generate(),
                    rect = new Rect(i % columns * sheet.FrameWidth, textureHeight - (row + 1) * sheet.FrameHeight, sheet.FrameWidth, sheet.FrameHeight),
                    alignment = sheet.PivotBottom ? SpriteAlignment.BottomCenter : SpriteAlignment.Center,
                    pivot = sheet.PivotBottom ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f)
                });
            }

            return rects;
        }

        private static ArtLibrary.ItemArt[] ItemArt() =>
            DataLines("objetos_del_catalogo.txt").Select(l => l.Split(' '))
                .Select(p => new ArtLibrary.ItemArt { itemId = p[0], sheet = p[1], frame = p[2] }).ToArray();

        private static IEnumerable<string> DataLines(string file) =>
            File.ReadAllLines(Path.Combine(SpritesFolder, file)).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith('#'));

        // La hoja a ×8 sobre un gris medio, para revisarla con los ojos.
        private static Texture2D Preview(Texture2D source)
        {
            var preview = new Texture2D(source.width * PreviewScale, source.height * PreviewScale, TextureFormat.RGBA32, false);
            var src = source.GetPixels32();
            var pixels = new Color32[preview.width * preview.height];
            var background = new Color32(96, 96, 104, 255);
            for (var y = 0; y < preview.height; y++)
                for (var x = 0; x < preview.width; x++)
                {
                    var c = src[y / PreviewScale * source.width + x / PreviewScale];
                    pixels[y * preview.width + x] = c.a == 0 ? background : c;
                }

            preview.SetPixels32(pixels);
            preview.Apply();
            return preview;
        }

        private static void Write(string path, byte[] bytes)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, bytes);
        }
    }
}
