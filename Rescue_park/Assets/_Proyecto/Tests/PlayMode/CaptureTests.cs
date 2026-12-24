using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace RescueRanch.Tests
{
    /// Capturas para revisar a ojo (categoría Capturas). Se corren solas con -testCategory Capturas, y quedan en
    /// Logs/capturas/<tarea>/.
    [Category("Capturas")]
    public class CaptureTests
    {
        /// Carga una escena por su ruta, sin ponerla en Build Settings.
        public static IEnumerator Load(string path)
        {
            UI.ControlHints.Current = UI.ControlScheme.Keyboard;
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Solo corre en el Editor");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Capture_HalfWhitePanelOverBlack_BlendsLikeTheScreen()
        {
            // Un panel blanco al 50 % sobre negro, mezclado en lineal como en la pantalla, da 0,5 lineal = 188 en sRGB.
            yield return null;
            var scene = SceneManager.CreateScene("Prueba de capturas");
            SceneManager.SetActiveScene(scene);
            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.orthographic = true;
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = ScriptableObject.CreateInstance<ThemeStyleSheet>();
            var document = new GameObject("UI").AddComponent<UIDocument>();
            document.panelSettings = settings;
            var panel = new VisualElement();
            panel.style.position = Position.Absolute;
            panel.style.left = panel.style.top = panel.style.right = panel.style.bottom = 0;
            panel.style.backgroundColor = new Color(1f, 1f, 1f, 0.5f);
            // Sin el tema del juego nada estira la raíz del documento: aquí se estira a mano.
            document.rootVisualElement.style.position = Position.Absolute;
            document.rootVisualElement.style.left = document.rootVisualElement.style.top = 0;
            document.rootVisualElement.style.right = document.rootVisualElement.style.bottom = 0;
            document.rootVisualElement.Add(panel);

            Texture2D shot = null;
            yield return Captures.Capture(64, 36, t => shot = t);
            var pixel = shot.GetPixel(32, 18);
            Object.Destroy(shot);
            Assert.AreEqual(188f, pixel.r * 255f, 4f, "Rojo");
            Assert.AreEqual(188f, pixel.b * 255f, 4f, "Azul");
            Assert.IsNull(settings.targetTexture, "El panel vuelve a dibujar en la pantalla");
            Object.Destroy(settings);
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        [UnityTest]
        public IEnumerator TestScene_Captured_InBothSizes()
        {
            yield return Load("Assets/_Proyecto/Escenas/PruebaDiaUno.unity");
            for (var i = 0; i < 10; i++) yield return null;
            yield return Captures.Take("prueba", "escena");
            foreach (var (size, width, height) in Captures.Sizes)
            {
                var file = Path.Combine(Captures.Folder("prueba"), $"escena_{size}.png");
                var image = new Texture2D(2, 2);
                Assert.IsTrue(image.LoadImage(File.ReadAllBytes(file)), file);
                Assert.AreEqual((width, height), (image.width, image.height));
                Object.Destroy(image);
            }
        }
    }
}
