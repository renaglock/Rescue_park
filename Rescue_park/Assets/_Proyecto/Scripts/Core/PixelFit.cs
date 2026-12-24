using System;

namespace RescueRanch.Core
{
    /// Cuánto se amplía el juego y cuánto parque se ve en una pantalla, sin bordes negros y sin deformar los píxeles. La escala
    /// es entera (la más grande que deja ver al menos 320×180 píxeles del juego) y lo que sobra se llena con más parque, como
    /// pide el GDD para las pantallas alargadas.
    public static class PixelFit
    {
        /// Ancho mínimo visible, en píxeles del juego: el de la resolución de referencia (320×180).
        public const int MinWidth = 320;
        /// Alto mínimo visible, en píxeles del juego.
        public const int MinHeight = 180;

        /// La escala entera y la resolución del juego para una pantalla de width × height píxeles. La resolución sale par: la
        /// Pixel Perfect Camera dibuja mal con una impar (el centro queda entre dos píxeles).
        /// zoomOut: cuántos pasos se aleja de esa escala, sin bajar de 1.
        public static (int zoom, int width, int height) For(int width, int height, int zoomOut = 0)
        {
            if (width < 1 || height < 1) throw new ArgumentOutOfRangeException(nameof(width), "La pantalla necesita al menos 1×1 píxeles");
            if (zoomOut < 0) throw new ArgumentOutOfRangeException(nameof(zoomOut));
            var zoom = Math.Max(1, Math.Min(height / MinHeight, width / MinWidth) - zoomOut);
            return (zoom, Math.Max(2, width / zoom / 2 * 2), Math.Max(2, height / zoom / 2 * 2));
        }
    }
}
