using System.IO;
using NUnit.Framework;
using RescueRanch.EditorTools;
using UnityEngine;

namespace RescueRanch.Tests
{
    public class ToolPathsTests
    {
        [Test]
        public void Load_WithoutTheLocalFile_SaysHowToCreateIt()
        {
            var error = Assert.Throws<FileNotFoundException>(() => ToolPaths.Load(Path.Combine(Path.GetTempPath(), "no-existe", "rutas.local.json")));
            StringAssert.Contains("rutas.ejemplo.json", error.Message);
            StringAssert.Contains("rutas.local.json", error.Message);
        }

        [Test]
        public void TheExample_HasEveryTool()
        {
            // El ejemplo versionado es lo que copia el socio: tiene que traer todas las claves.
            var example = ToolPaths.Load(Path.Combine(Application.dataPath, "..", "..", "herramientas", "rutas.ejemplo.json"));
            Assert.IsNotEmpty(example.unity);
            Assert.IsNotEmpty(example.pixelorama);
            Assert.IsNotEmpty(example.flStudio);
            Assert.IsNotNull(example.ffmpeg);
        }
    }
}
