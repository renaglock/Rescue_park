using UnityEngine;

namespace RescueRanch.UI
{
    /// PC o móvil: las maquetas de PC miden 1280×720 y las del móvil 844×390. Una pantalla más alargada que 1,9:1 (o un
    /// teléfono) usa la del móvil, con botones de al menos 48 dp.
    public static class ScreenLayout
    {
        public const float MobileAspect = 1.9f;
        public static readonly Vector2Int PcReference = new Vector2Int(1280, 720);
        public static readonly Vector2Int MobileReference = new Vector2Int(844, 390);

        public static bool IsMobile(int width, int height, bool mobilePlatform) => mobilePlatform || (height > 0 && width / (float)height > MobileAspect);

        public static Vector2Int Reference(bool mobile) => mobile ? MobileReference : PcReference;
    }
}
