using RescueRanch.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RescueRanch.View
{
    /// Ajusta la resolución de referencia de la Pixel Perfect Camera al tamaño de la pantalla (PixelFit), para mostrar más
    /// parque en vez de franjas negras en las pantallas alargadas (GDD, "Guía de pixel art"). Los 16 PPU no cambian.
    [RequireComponent(typeof(Camera), typeof(PixelPerfectCamera))]
    public sealed class PixelPerfectFit : MonoBehaviour
    {
        private Camera _camera;
        private PixelPerfectCamera _pixelPerfect;
        private int _lastWidth;
        private int _lastHeight;
        private int _lastZoomOut;

        /// Cuántos pasos de escala entera se aleja la cámara (0 = la del juego). Lo usa el modo edición para ver más parque.
        public int ZoomOut { get; set; }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _pixelPerfect = GetComponent<PixelPerfectCamera>();
        }

        // Antes de que la Pixel Perfect Camera calcule el cuadro; solo cambia algo si cambió el tamaño (o el render target).
        // Se mide el destino y no camera.pixelRect, que la Pixel Perfect Camera ya recortó con el tamaño anterior.
        private void Update()
        {
            var target = _camera.targetTexture;
            var width = target != null ? target.width : Screen.width;
            var height = target != null ? target.height : Screen.height;
            // Con la ventana minimizada o la Game view oculta el tamaño puede ser 0: se espera a tener uno.
            if (width < 1 || height < 1 || (width == _lastWidth && height == _lastHeight && ZoomOut == _lastZoomOut)) return;
            _lastWidth = width;
            _lastHeight = height;
            _lastZoomOut = ZoomOut;
            var (_, refWidth, refHeight) = PixelFit.For(width, height, ZoomOut);
            _pixelPerfect.refResolutionX = refWidth;
            _pixelPerfect.refResolutionY = refHeight;
        }
    }
}
