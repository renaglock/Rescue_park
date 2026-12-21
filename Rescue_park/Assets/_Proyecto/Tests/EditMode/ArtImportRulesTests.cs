using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using RescueRanch.EditorTools;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Lo que entra a Arte/ se importa con 16 PPU, Point y sin compresión (GDD, "Guía de pixel art"). Las pruebas importan
    /// archivos de verdad en una carpeta temporal que se borra al terminar.
    public class ArtImportRulesTests
    {
        private const string Folder = ArtImportRules.ArtFolder + "PruebaDeImportacion";

        [SetUp]
        public void SetUp() => AssetDatabase.CreateFolder(ArtImportRules.ArtFolder.TrimEnd('/'), "PruebaDeImportacion");

        [TearDown]
        public void TearDown() => AssetDatabase.DeleteAsset(Folder);

        [Test]
        public void Png_InArt_IsImportedAsPixelArt()
        {
            var path = Folder + "/cuadro.png";
            File.WriteAllBytes(path, Png());
            AssetDatabase.ImportAsset(path);
            AssertPixelArt(path);
        }

        [Test]
        public void Png_ChangedByHandInTheInspector_GoesBackToPixelArt()
        {
            var path = Folder + "/cuadro.png";
            File.WriteAllBytes(path, Png());
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.filterMode = FilterMode.Bilinear;
            importer.spritePixelsPerUnit = 100;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
            AssertPixelArt(path);
        }

        [Test]
        public void Aseprite_InArt_IsImportedAsPixelArt()
        {
            var path = Folder + "/cuadro.aseprite";
            File.WriteAllBytes(path, Aseprite());
            AssetDatabase.ImportAsset(path);
            AssertPixelArt(path);
        }

        [Test]
        public void Png_OutsideArt_KeepsUnitysDefaults()
        {
            // La regla es solo para el arte: un PNG en otra carpeta (UI, pruebas) conserva lo que elija quien lo importa.
            const string path = "Assets/_Proyecto/prueba_fuera_de_arte.png";
            try
            {
                File.WriteAllBytes(path, Png());
                AssetDatabase.ImportAsset(path);
                Assert.AreNotEqual(ArtImportRules.PixelsPerUnit, AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single().pixelsPerUnit);
            }
            finally
            {
                AssetDatabase.DeleteAsset(path);
            }
        }

        private static void AssertPixelArt(string path)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(path);
            var sprite = assets.OfType<Sprite>().First();
            var texture = sprite.texture;
            Assert.AreEqual(ArtImportRules.PixelsPerUnit, sprite.pixelsPerUnit);
            Assert.AreEqual(FilterMode.Point, texture.filterMode);
            Assert.AreEqual(TextureFormat.RGBA32, texture.format, "Sin compresión");
            Assert.AreEqual(1, texture.mipmapCount, "Sin mipmaps");
        }

        // Un cuadro de 16×16 con un píxel de cada color y la mitad transparente, como un sprite: sin transparencia, Unity lo
        // importaría sin canal alfa (RGB24).
        private static Color32[] Pixels() =>
            Enumerable.Range(0, 256).Select(i => new Color32((byte)i, (byte)(255 - i), 128, (byte)(i < 128 ? 0 : 255))).ToArray();

        private static byte[] Png()
        {
            var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            try
            {
                texture.SetPixels32(Pixels());
                return texture.EncodeToPNG();
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        // Un .aseprite mínimo según el formato publicado: cabecera de 128 bytes y un cuadro con una capa y un cel RGBA sin
        // comprimir. Aseprite guarda las filas de arriba hacia abajo.
        private static byte[] Aseprite()
        {
            var name = Encoding.UTF8.GetBytes("Capa");
            var layer = Chunk(0x2004, w =>
            {
                w.Write((ushort)3); // visible y editable
                w.Write((ushort)0); // capa normal
                w.Write((ushort)0);
                w.Write((ushort)0);
                w.Write((ushort)0);
                w.Write((ushort)0);
                w.Write((byte)255);
                w.Write(new byte[3]);
                w.Write((ushort)name.Length);
                w.Write(name);
            });
            var cel = Chunk(0x2005, w =>
            {
                w.Write((ushort)0); // capa 0
                w.Write((short)0);
                w.Write((short)0);
                w.Write((byte)255);
                w.Write((ushort)0); // sin comprimir
                w.Write((short)0);
                w.Write(new byte[5]);
                w.Write((ushort)16);
                w.Write((ushort)16);
                foreach (var p in Pixels())
                {
                    w.Write(p.r);
                    w.Write(p.g);
                    w.Write(p.b);
                    w.Write(p.a);
                }
            });

            var frameSize = 16 + layer.Length + cel.Length;
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write((uint)(128 + frameSize));
            writer.Write((ushort)0xA5E0);
            writer.Write((ushort)1); // cuadros
            writer.Write((ushort)16);
            writer.Write((ushort)16);
            writer.Write((ushort)32); // RGBA
            writer.Write((uint)1); // la opacidad de las capas vale
            writer.Write((ushort)100);
            writer.Write(0u);
            writer.Write(0u);
            writer.Write((byte)0);
            writer.Write(new byte[3]);
            writer.Write((ushort)0);
            writer.Write((byte)1);
            writer.Write((byte)1);
            writer.Write((short)0);
            writer.Write((short)0);
            writer.Write((ushort)16);
            writer.Write((ushort)16);
            writer.Write(new byte[84]);

            writer.Write((uint)frameSize);
            writer.Write((ushort)0xF1FA);
            writer.Write((ushort)2); // trozos
            writer.Write((ushort)100); // ms
            writer.Write(new byte[2]);
            writer.Write(2u);
            writer.Write(layer);
            writer.Write(cel);
            writer.Flush();
            return stream.ToArray();
        }

        private static byte[] Chunk(ushort type, System.Action<BinaryWriter> body)
        {
            using var data = new MemoryStream();
            using (var w = new BinaryWriter(data, Encoding.UTF8, true)) body(w);
            using var chunk = new MemoryStream();
            using (var w = new BinaryWriter(chunk))
            {
                w.Write((uint)(6 + data.Length));
                w.Write(type);
                w.Write(data.ToArray());
            }

            return chunk.ToArray();
        }
    }
}
