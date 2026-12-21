using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RescueRanch.EditorTools;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// La ida y vuelta con Pixelorama: texto → .pxo → exportado por línea de comandos → el mismo PNG.
    public class PixeloramaTests
    {
        private const string Sheet = "# hoja: prueba/bicho\n# cuadro: 2x2\n# columnas: 2\n# pivote: abajo\n# cuadros: quieto0 quieto1 come0 -\n"
            + "0.1.\n.0.1\n1...\n01..\n";

        private Dictionary<char, Color32> _palette;

        [SetUp]
        public void SetUp()
        {
            _palette = ArtGenerator.LoadPalette();
        }

        [Test]
        public void Tags_FramesWithNumbers_GroupsEachAnimation()
        {
            var tags = PxoFile.Tags(new[] { "quieto0", "quieto1", "come0", "-", "come1" });
            CollectionAssert.AreEqual(new[] { ("quieto", 1, 2), ("come", 3, 3), ("come", 5, 5) }, tags);
        }

        [Test]
        public void Write_SmallSheet_HasTheRawPixelsOfEachFrame()
        {
            using var zip = new ZipArchive(new MemoryStream(PxoFile.Write(PixelSheet.Parse(Sheet, _palette), _palette)));
            Assert.AreEqual("application/x-pixelorama", new StreamReader(zip.GetEntry("mimetype").Open()).ReadToEnd());
            var second = Bytes(zip, "image_data/frames/2/layer_1");
            Color32 color = _palette['1'];
            CollectionAssert.AreEqual(new byte[] { color.r, color.g, color.b, 255, 0, 0, 0, 0, 0, 0, 0, 0, color.r, color.g, color.b, 255 }, second);
            Assert.AreEqual(4, zip.Entries.Count(e => e.FullName.StartsWith("image_data/frames/")));
        }

        [Test]
        public void Palette_EveryColor_StaysTheSameWhenGodotCutsTheDecimals()
        {
            var colors = Regex.Matches(PxoFile.Palette(_palette), @"\((\S+), (\S+), (\S+), 1\)")
                .Select(m => new Color32(Cut(m.Groups[1].Value), Cut(m.Groups[2].Value), Cut(m.Groups[3].Value), 255));
            CollectionAssert.AreEqual(_palette.Values, colors);
        }

        [Test]
        public void Problems_ColorOutsideThePaletteOrOtherSize_SayWhatIsWrong()
        {
            var sheet = PixelSheet.Parse(Sheet, _palette);
            var pixels = sheet.Pixels(_palette);
            var good = Png(pixels, sheet.Width, sheet.Height);
            Assert.IsNull(PixeloramaBridge.SizeProblem(good, sheet));
            Assert.IsNull(PixeloramaBridge.ColorProblem(good, _palette));
            StringAssert.Contains("mide 2×8", PixeloramaBridge.SizeProblem(Png(pixels, 2, 8), sheet));
            pixels[0] = new Color32(1, 2, 3, 255);
            StringAssert.Contains("1 píxeles", PixeloramaBridge.ColorProblem(Png(pixels, sheet.Width, sheet.Height), _palette));
        }

        // Un cuadro de menos, otro orden u otra exportación dan un PNG del mismo tamaño, con los dibujos corridos.
        [TestCase("quieto1", "quieto0", "los cuadros tienen que ser estos 4")]
        [TestCase("\"orientation\":\"1\"", "\"orientation\":\"0\"", "deja la orientación en filas")]
        [TestCase("\"direction\":\"0\"", "\"direction\":\"1\"", "la dirección hacia adelante")]
        [TestCase("\"size_x\":2", "\"size_x\":3", "cada cuadro mide 3×2")]
        public void Mismatch_EditedProject_SaysWhatToFix(string from, string to, string expected)
        {
            var sheet = PixelSheet.Parse(Sheet, _palette);
            var pxo = PxoFile.Write(sheet, _palette);
            Assert.IsNull(PxoFile.Mismatch(pxo, sheet));
            StringAssert.Contains(expected, PxoFile.Mismatch(Edited(pxo, from, to), sheet));
        }

        [Test]
        public void SavedByUser_OnlyWithThePreviewThatPixeloramaAdds()
        {
            var pxo = PxoFile.Write(PixelSheet.Parse(Sheet, _palette), _palette);
            Assert.IsFalse(PxoFile.SavedByUser(pxo));
            Assert.IsTrue(PxoFile.SavedByUser(Edited(pxo, "", "")));
        }

        [Test]
        public void WithPixels_RetouchedPng_BecomesTheSheetForTheOtherSeasons()
        {
            var sheet = PixelSheet.Parse(Sheet, _palette);
            var pixels = sheet.Pixels(_palette);
            pixels[0] = _palette['2'];
            var retouched = sheet.WithPixels(pixels, sheet.Width, _palette);
            Assert.AreEqual('2', retouched.At(0, sheet.Height - 1));
            CollectionAssert.AreEqual(sheet.Frames, retouched.Frames);
            Assert.IsNull(sheet.WithPixels(pixels, sheet.Width / 2, _palette));
            pixels[0] = new Color32(1, 2, 3, 255);
            Assert.IsNull(sheet.WithPixels(pixels, sheet.Width, _palette));
        }

        // Una hoja con varias filas y animaciones, y una de cuadros más altos que una casilla.
        [TestCase("animales/copito")]
        [TestCase("personajes/jugador")]
        [TestCase("tiles/puente")]
        public void DraftExportedByPixelorama_IsTheSamePixelByPixel(string name)
        {
            Assume.That(File.Exists(ToolPaths.LocalFile), "Falta herramientas/rutas.local.json");
            var exe = ToolPaths.Load().pixelorama;
            Assume.That(File.Exists(exe), "Pixelorama no está en este PC");
            var folder = Path.Combine(Path.GetTempPath(), "rescue-ranch-prueba", Path.GetRandomFileName());
            Directory.CreateDirectory(folder);
            var texture = new Texture2D(2, 2);
            try
            {
                var sheet = PixelSheet.Parse(File.ReadAllText(Path.Combine(ArtGenerator.SpritesFolder, name + ".txt")), _palette);
                var pxo = Path.Combine(folder, "hoja con ñandú.pxo");
                var png = Path.Combine(folder, "final", "hoja.png");
                File.WriteAllBytes(pxo, PxoFile.Write(sheet, _palette));
                Assert.IsNull(PixeloramaBridge.Import(exe, pxo, sheet, _palette, png));
                texture.LoadImage(File.ReadAllBytes(png));
                Assert.AreEqual((sheet.Width, sheet.Height), (texture.width, texture.height));
                CollectionAssert.AreEqual(sheet.Pixels(_palette).Select(Visible), texture.GetPixels32().Select(Visible));
                Assert.AreEqual(1, Directory.GetFiles(Path.Combine(folder, "final")).Length, "Solo queda el PNG");
            }
            finally
            {
                Object.DestroyImmediate(texture);
                Directory.Delete(folder, true);
            }
        }

        // El .pxo como lo guardaría Pixelorama: con su vista previa y data.json cambiado.
        private static byte[] Edited(byte[] pxo, string from, string to)
        {
            using var stream = new MemoryStream();
            stream.Write(pxo, 0, pxo.Length);
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Update, true))
            {
                var entry = zip.GetEntry("data.json");
                string json;
                using (var reader = new StreamReader(entry.Open())) json = reader.ReadToEnd();
                if (from.Length > 0) StringAssert.Contains(from, json);
                entry.Delete();
                using (var writer = new StreamWriter(zip.CreateEntry("data.json").Open())) writer.Write(from.Length == 0 ? json : json.Replace(from, to));
                zip.CreateEntry("preview.png");
            }

            return stream.ToArray();
        }

        private static byte Cut(string value) => (byte)(float.Parse(value, CultureInfo.InvariantCulture) * 255f);

        private static byte[] Png(Color32[] pixels, int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            var png = texture.EncodeToPNG();
            Object.DestroyImmediate(texture);
            return png;
        }

        // El color de un píxel transparente no se ve: solo importa que lo sea.
        private static Color32 Visible(Color32 color) => color.a == 0 ? default : color;

        private static byte[] Bytes(ZipArchive zip, string entry)
        {
            using var stream = new MemoryStream();
            using var source = zip.GetEntry(entry).Open();
            source.CopyTo(stream);
            return stream.ToArray();
        }
    }
}
