using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RescueRanch.EditorTools;
using RescueRanch.View;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Control del arte (tanda del 20, tarea 11): paleta, tamaños, sin semitransparencias y contorno en personajes y animales.
    public class ArtTests
    {
        // Los tamaños de cuadro de la guía de pixel art del GDD, por carpeta.
        private static readonly Dictionary<string, (int w, int h)[]> Sizes = new Dictionary<string, (int, int)[]>
        {
            ["personajes"] = new[] { (16, 24) },
            ["animales"] = new[] { (16, 16) },
            ["tiles"] = new[] { (16, 16) },
            ["objetos"] = new[] { (16, 16), (32, 32), (32, 16), (16, 32) },
            ["efectos"] = new[] { (16, 16), (8, 8), (16, 8), (32, 8) },
            ["iconos"] = new[] { (16, 16) }
        };

        // Los colores del contorno: oscuros, sin ser negro (GDD, "Estilo y tono").
        private static readonly string[] OutlineColors = { "#46303f", "#2e2438", "#4a2b33", "#22443e", "#6e5a70" };

        private Dictionary<char, Color32> _palette;
        private List<PixelSheet> _sheets;

        [OneTimeSetUp]
        public void Load()
        {
            _palette = PixelSheet.ParsePalette(File.ReadAllText(Path.Combine(ArtGenerator.SpritesFolder, "paleta.txt")));
            _sheets = ArtGenerator.LoadSheets(_palette);
        }

        [Test]
        public void Palette_HasBetween32And48ColorsAndNoBlack()
        {
            Assert.That(_palette.Count, Is.InRange(32, 48));
            Assert.IsFalse(_palette.Values.Any(c => c.r + c.g + c.b < 30), "El contorno no es negro");
        }

        [Test]
        public void EverySheet_UsesOnlyThePaletteAndHasTheGuideSizes()
        {
            // Parse ya falla con un carácter fuera de la paleta; aquí se revisan los tamaños de la guía.
            Assert.Greater(_sheets.Count, 20);
            foreach (var sheet in _sheets)
            {
                var folder = sheet.Name.Split('/')[0];
                Assert.IsTrue(Sizes.ContainsKey(folder), $"{sheet.Name}: carpeta sin tamaños en la guía");
                Assert.Contains((sheet.FrameWidth, sheet.FrameHeight), Sizes[folder], sheet.Name);
            }
        }

        [Test]
        public void CharactersAndAnimals_HaveAnOutline()
        {
            var outline = OutlineColors.Select(h => _palette.First(p => "#" + ColorUtility.ToHtmlStringRGB(p.Value).ToLowerInvariant() == h).Key).ToHashSet();
            // Las capas del jugador (cuerpo, ropa, pelo) no llevan contorno propio: lo trae la hoja completa.
            foreach (var sheet in _sheets.Where(s => (s.Name.StartsWith("personajes/") || s.Name.StartsWith("animales/")) && !s.Name.Contains("jugador_")))
                for (var i = 0; i < sheet.Frames.Count; i++)
                {
                    if (sheet.Frames[i] == "-") continue;
                    var frame = sheet.Frame(i);
                    var edge = EdgePixels(frame).ToList();
                    Assert.Greater(edge.Count, 0, $"{sheet.Name} {sheet.Frames[i]} está vacío");
                    var outlined = edge.Count(c => outline.Contains(c)) / (float)edge.Count;
                    // Se permite algo de borde sin contorno: la comida en la boca o un brillo.
                    Assert.GreaterOrEqual(outlined, 0.9f, $"{sheet.Name} {sheet.Frames[i]}: solo {outlined:P0} del borde es contorno");
                }
        }

        [Test]
        public void GeneratedPngs_HaveNoSemiTransparentPixelsAndAreImportedForPixelArt()
        {
            var pngs = Directory.GetFiles(ArtGenerator.GeneratedFolder, "*.png", SearchOption.AllDirectories);
            Assume.That(pngs.Length, Is.GreaterThan(0), "Corre Rescue Ranch > Generar arte");
            foreach (var png in pngs)
            {
                var texture = new Texture2D(2, 2);
                texture.LoadImage(File.ReadAllBytes(png));
                Assert.IsTrue(texture.GetPixels32().All(c => c.a == 0 || c.a == 255), $"{png} tiene píxeles semitransparentes");
                Object.DestroyImmediate(texture);
                var importer = (TextureImporter)AssetImporter.GetAtPath(png.Replace('\\', '/'));
                Assert.AreEqual(16f, importer.spritePixelsPerUnit, png);
                Assert.AreEqual(FilterMode.Point, importer.filterMode, png);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, png);
            }
        }

        [Test]
        public void Library_HasEveryFrameAndTheSeasons()
        {
            var library = AssetDatabase.LoadAssetAtPath<ArtLibrary>(ArtGenerator.LibraryPath);
            Assume.That(library, Is.Not.Null, "Corre Rescue Ranch > Generar arte");
            foreach (var sheet in _sheets)
                foreach (var frame in sheet.Frames.Where(f => f != "-"))
                    Assert.IsNotNull(library.Get(sheet.Name, frame), $"{sheet.Name} {frame}");
            Assert.AreEqual("tiles/suelo_otono", library.ForSeason("tiles/suelo", Core.Season.Autumn));
            Assert.AreEqual("tiles/suelo", library.ForSeason("tiles/suelo", Core.Season.Spring));
            Assert.AreEqual(4, library.Sequence("personajes/jugador", "abajo_camina").Length);
        }

        // Los píxeles opacos que tocan uno transparente o el borde del cuadro.
        private static IEnumerable<char> EdgePixels(char[,] frame)
        {
            int w = frame.GetLength(0), h = frame.GetLength(1);
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    if (frame[x, y] == PixelSheet.Transparent) continue;
                    if (x == 0 || y == 0 || x == w - 1 || y == h - 1 || frame[x - 1, y] == PixelSheet.Transparent || frame[x + 1, y] == PixelSheet.Transparent
                        || frame[x, y - 1] == PixelSheet.Transparent || frame[x, y + 1] == PixelSheet.Transparent)
                        yield return frame[x, y];
                }
        }
    }
}
