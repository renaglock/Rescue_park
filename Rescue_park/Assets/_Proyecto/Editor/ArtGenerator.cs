using System.Collections.Generic;
using System.IO;
using System.Linq;
using RescueRanch.View;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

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
        private const string SnowKey = "nieve=";
        private const int LargestContact = 512;

        /// herramientas/arte, fuera del proyecto de Unity.
        public static string ArtFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "herramientas", "arte"));
        public static string SpritesFolder => Path.Combine(ArtFolder, "sprites");

        [MenuItem("Rescue Ranch/Generar arte")]
        public static void Generate()
        {
            var palette = LoadPalette();
            PixeloramaBridge.ExportAll(LoadSheets(palette), palette);
            // Recién ahora está al día Final, de donde salen las estaciones de lo retocado.
            var sheets = LoadSheets(palette);
            var grass = sheets.First(s => s.Name == "tiles/pasto").Frame(0);
            var path = sheets.First(s => s.Name == "tiles/camino_centro").Frame(0);
            foreach (var sheet in sheets)
            {
                var texture = new Texture2D(sheet.Width, sheet.Height, TextureFormat.RGBA32, false);
                texture.SetPixels32(sheet.Pixels(palette));
                texture.Apply();
                Write(Path.Combine(GeneratedFolder, sheet.Name + ".png"), texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                // Un suelo entero a ×8 pesa cientos de megas y se mira mejor en las capturas.
                if (sheet.FrameWidth >= LargestContact) continue;
                var contact = ContactSheet.Build(sheet, palette, grass, path);
                Write(Path.Combine(Application.dataPath, "..", "Logs", "arte", sheet.Name + ".png"), contact.EncodeToPNG());
                Object.DestroyImmediate(contact);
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
            Debug.Log($"[ArtGenerator] {sheets.Count} hojas en {GeneratedFolder}; hojas de contacto en Logs/arte");
        }

        /// El color de cada carácter de los mapas (paleta.txt), en orden.
        public static Dictionary<char, Color32> LoadPalette() => PixelSheet.ParsePalette(File.ReadAllText(Path.Combine(SpritesFolder, "paleta.txt")));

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
                var snow = parts.Skip(2).Where(p => p.StartsWith(SnowKey)).Select(p => int.Parse(p.Substring(SnowKey.Length))).FirstOrDefault();
                var swap = parts.Skip(2).Where(p => !p.StartsWith(SnowKey)).ToDictionary(p => p[0], p => p[2]);
                if (swap.Values.Any(c => !palette.ContainsKey(c))) throw new InvalidDataException($"estaciones.txt: color fuera de la paleta en \"{line}\"");
                var name = $"{parts[0]}_{parts[1]}";
                var sheet = Retouched(source, palette).Recolor(name, swap);
                sheets.Add(snow > 0 ? sheet.WithSnow(name, snow) : sheet);
            }

            return sheets;
        }

        // La hoja como quedó en Final, para que las demás estaciones hereden el retoque; la del texto si no está retocada.
        private static PixelSheet Retouched(PixelSheet sheet, IReadOnlyDictionary<char, Color32> palette)
        {
            var final = Path.Combine(FinalFolder, sheet.Name + ".png");
            if (!File.Exists(final)) return sheet;
            var texture = new Texture2D(2, 2);
            texture.LoadImage(File.ReadAllBytes(final));
            var retouched = sheet.WithPixels(texture.GetPixels32(), texture.width, palette);
            Object.DestroyImmediate(texture);
            if (retouched == null) Debug.LogWarning($"[ArtGenerator] {sheet.Name}: el PNG de Final no mide lo mismo o usa colores de afuera de la paleta; sus otras estaciones salen del dibujo original");
            return retouched ?? sheet;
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
                drawn = sheet.DrawnSize(),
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
                .Select(p => new ArtLibrary.ItemArt { itemId = p[0], sheet = p[1], frame = p[2], shadow = p.Length > 3 ? p[3] : "" }).ToArray();

        private static IEnumerable<string> DataLines(string file) =>
            File.ReadAllLines(Path.Combine(SpritesFolder, file)).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith('#'));

        private static void Write(string path, byte[] bytes)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, bytes);
        }
    }
}
