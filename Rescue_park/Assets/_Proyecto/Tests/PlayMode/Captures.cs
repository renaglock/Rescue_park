using System.Collections;
using System.IO;
using UnityEngine;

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
        /// Cuadros que tarda una pantalla en acomodarse a su tamaño.
        public const int FramesToSettle = 4;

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

            // La pantalla vuelve a su tamaño y a sus controles antes de que la prueba siga.
            for (var i = 0; i < FramesToSettle; i++) yield return null;
        }

        /// Dibuja la escena actual a width × height y devuelve la imagen (quien la recibe la destruye).
        public static IEnumerator Capture(int width, int height, System.Action<Texture2D> done)
        {
            var camera = Camera.main;
            if (camera == null) throw new System.InvalidOperationException("Falta la Main Camera");
            var world = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var oldTarget = camera.targetTexture;
            var panels = new PanelSize(width, height);
            try
            {
                camera.targetTexture = world;
                for (var i = 0; i < FramesToSettle; i++) yield return null;

                var result = Read(world);
                foreach (var texture in panels.Textures)
                {
                    var ui = Read(texture);
                    Blend(result, ui);
                    Object.Destroy(ui);
                }

                result.Apply();
                done(result);
            }
            finally
            {
                // PanelSettings es un asset: se devuelve como estaba.
                camera.targetTexture = oldTarget;
                Object.Destroy(world);
                panels.Dispose();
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
    }
}
