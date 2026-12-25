using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.Tests
{
    public class WebTemplateTests
    {
        [Test]
        public void TheWebBuild_UsesOurTemplate_ThatKeepsTheSave()
        {
            Assert.AreEqual("PROJECT:RescueRanch", PlayerSettings.WebGL.template);
            var page = File.ReadAllText(Path.Combine(Application.dataPath, "WebGLTemplates", "RescueRanch", "index.html"));
            StringAssert.IsMatch(@"(?m)^\s*config\.autoSyncPersistentDataPath = true;", page, "Sin esto la partida se pierde al recargar la página");
            StringAssert.Contains("width=\"960\" height=\"540\"", page);
            StringAssert.Contains("canvas.style.width = \"960px\"", page);
            StringAssert.Contains("canvas.style.height = \"540px\"", page);
            StringAssert.Contains("<title>Rescue Ranch</title>", page);
        }
    }
}
