using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.Tests
{
    /// Guarda capturas PNG de lo que se ve, para revisarlas con los ojos (docs/tandas/reglas.md). Funciona en modo batch: la
    /// cámara se dibuja en un RenderTexture, cada panel de UI Toolkit en otro (PanelSettings.targetTexture), y se juntan.
    /// Deja <nombre>_pc.png (1280×720), <nombre>_movil.png (844×390, el tamaño de las maquetas) y dos vistas ampliadas a ×4 del
    /// centro (160×90): <nombre>_zoom.png de la de PC y <nombre>_zoom_movil.png. Van en Logs/capturas/<tarea>/.
    public static class Captures
    {
        /// Los tamaños de pantalla de las maquetas.
        public static readonly (string name, int width, int height)[] Sizes = { ("pc", 1280, 720), ("movil", 844, 390) };

        private const int ZoomWidth = 160;
        private const int ZoomHeight = 90;
        private const int ZoomScale = 4;
        private const int FramesToSettle = 4;

        /// La carpeta de una tarea: Rescue_park/Logs/capturas/<tarea>.
        public static string Folder(string task) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "capturas", task));

        /// Toma la captura en los dos tamaños y sus vistas ampliadas.
        public static IEnumerator Take(string task, string name)
        {
            Directory.CreateDirectory(Folder(task));
            foreach (var (size, width, height) in Sizes)
            {
                Texture2D shot = null;
                yield return Capture(width, height, t => shot = t);
                File.WriteAllBytes(Path.Combine(Folder(task), $"{name}_{size}.png"), shot.EncodeToPNG());
                var zoom = Zoom(shot);
                File.WriteAllBytes(Path.Combine(Folder(task), size == "pc" ? $"{name}_zoom.png" : $"{name}_zoom_{size}.png"), zoom.EncodeToPNG());
                Object.Destroy(zoom);
                Object.Destroy(shot);
            }
        }

        /// Dibuja la escena actual a width × height y devuelve la imagen (quien la recibe la destruye).
        public static IEnumerator Capture(int width, int height, System.Action<Texture2D> done)
        {
            var camera = Camera.main;
            if (camera == null) throw new System.InvalidOperationException("Falta la Main Camera");
            var world = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var oldTarget = camera.targetTexture;
            var panels = new List<PanelTarget>();
            try
            {
                camera.targetTexture = world;
                foreach (var document in Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
                {
                    var settings = document.panelSettings;
                    if (settings == null || panels.Exists(p => p.Settings == settings)) continue;
                    panels.Add(new PanelTarget(settings, new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)));
                }

                panels.Sort((a, b) => a.Settings.sortingOrder.CompareTo(b.Settings.sortingOrder));
                for (var i = 0; i < FramesToSettle; i++) yield return null;

                var result = Read(world);
                foreach (var panel in panels)
                {
                    var ui = Read(panel.Texture);
                    Blend(result, ui);
                    Object.Destroy(ui);
                }

                result.Apply();
                done(result);
            }
            finally
            {
                // PanelSettings es un asset: se devuelve como estaba aunque la prueba se corte a la mitad.
                camera.targetTexture = oldTarget;
                Object.Destroy(world);
                foreach (var panel in panels) panel.Restore();
            }
        }

        private static Texture2D Read(RenderTexture rt)
        {
            var active = RenderTexture.active;
            RenderTexture.active = rt;
            var texture = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            texture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            texture.Apply();
            RenderTexture.active = active;
            return texture;
        }

        // UI Toolkit deja su RenderTexture con alfa premultiplicado. El proyecto mezcla en espacio lineal y los bytes del RT
        // están en sRGB: se pasan a lineal, se mezclan como lo haría la GPU sobre la pantalla y se vuelven a sRGB.
        // La mezcla se hace con decimales en lineal (ver CaptureTests): SetPixels32 redondearía cada canal a 8 bits antes de tiempo.
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "UNT0017:SetPixels invocation is slow", Justification = "Mezcla en lineal con decimales")]
        private static void Blend(Texture2D under, Texture2D over)
        {
            var bottom = under.GetPixels();
            var top = over.GetPixels();
            for (var i = 0; i < bottom.Length; i++)
            {
                var a = top[i].a;
                if (a <= 0f) continue;
                var keep = 1f - a;
                bottom[i] = new Color(
                    Mix(top[i].r, bottom[i].r, keep),
                    Mix(top[i].g, bottom[i].g, keep),
                    Mix(top[i].b, bottom[i].b, keep),
                    1f);
            }

            under.SetPixels(bottom);
        }

        private static float Mix(float top, float bottom, float keep) =>
            Mathf.LinearToGammaSpace(Mathf.Clamp01(Mathf.GammaToLinearSpace(top) + Mathf.GammaToLinearSpace(bottom) * keep));

        private static Texture2D Zoom(Texture2D source)
        {
            var x0 = (source.width - ZoomWidth) / 2;
            var y0 = (source.height - ZoomHeight) / 2;
            var zoom = new Texture2D(ZoomWidth * ZoomScale, ZoomHeight * ZoomScale, TextureFormat.RGBA32, false);
            var pixels = new Color32[zoom.width * zoom.height];
            var src = source.GetPixels32();
            for (var y = 0; y < zoom.height; y++)
                for (var x = 0; x < zoom.width; x++)
                    pixels[y * zoom.width + x] = src[(y0 + y / ZoomScale) * source.width + x0 + x / ZoomScale];
            zoom.SetPixels32(pixels);
            zoom.Apply();
            return zoom;
        }

        // Un panel dibujado en su propio RenderTexture, limpio en cada cuadro, con lo que hay que devolverle después.
        private sealed class PanelTarget
        {
            private readonly RenderTexture _oldTarget;
            private readonly bool _oldClear;
            private readonly Color _oldClearColor;

            public PanelTarget(PanelSettings settings, RenderTexture texture)
            {
                Settings = settings;
                Texture = texture;
                _oldTarget = settings.targetTexture;
                _oldClear = settings.clearColor;
                _oldClearColor = settings.colorClearValue;
                settings.targetTexture = texture;
                settings.clearColor = true;
                settings.colorClearValue = Color.clear;
            }

            public PanelSettings Settings { get; }
            public RenderTexture Texture { get; }

            public void Restore()
            {
                Settings.targetTexture = _oldTarget;
                Settings.clearColor = _oldClear;
                Settings.colorClearValue = _oldClearColor;
                Object.Destroy(Texture);
            }
        }
    }
}
