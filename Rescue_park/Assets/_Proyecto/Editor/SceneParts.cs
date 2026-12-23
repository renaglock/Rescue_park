using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RescueRanch.EditorTools
{
    /// Las piezas que comparten todas las escenas con pixel art: la luz y la cámara.
    public static class SceneParts
    {
        /// La luz pareja que necesitan los sprites para verse.
        public static Light2D GlobalLight()
        {
            var light = new GameObject("Luz global").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            return light;
        }

        /// La Main Camera del juego, con la Pixel Perfect Camera.
        public static Camera PixelCamera(Vector3 position)
        {
            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraGo.transform.position = new Vector3(position.x, position.y, -10f);
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 180f / 16f / 2f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(40, 44, 52, 255);
            cameraGo.AddComponent<UniversalAdditionalCameraData>();
            // Los mismos valores que la Main Camera de SampleScene (CLAUDE.md: no se cambian).
            var pixelPerfect = cameraGo.AddComponent<PixelPerfectCamera>();
            pixelPerfect.assetsPPU = 16;
            pixelPerfect.refResolutionX = 320;
            pixelPerfect.refResolutionY = 180;
            pixelPerfect.cropFrame = PixelPerfectCamera.CropFrame.Letterbox;
            pixelPerfect.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            // Muestra más parque en las pantallas alargadas en vez de franjas (PixelFit).
            cameraGo.AddComponent<RescueRanch.View.PixelPerfectFit>();
            return camera;
        }
    }
}
