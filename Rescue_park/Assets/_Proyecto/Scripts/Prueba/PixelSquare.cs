using UnityEngine;

namespace RescueRanch.Playtest
{
    /// Un cuadrado blanco de 16×16 px generado por código, para dibujar la escena de prueba sin arte.
    // Se tiñe con SpriteRenderer.color.
    public static class PixelSquare
    {
        // Caché perezosa del cuadrado de depuración: se crea la primera vez, y otra vez solo si Unity la destruyó (permitida en
        // ArchitectureTests).
        private static Sprite _sprite;

        public static Sprite Sprite
        {
            get
            {
                if (_sprite != null) return _sprite;
                var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[16 * 16];
                for (var i = 0; i < pixels.Length; i++)
                {
                    // Borde de 1 px un poco más oscuro, para que se vean las casillas.
                    int x = i % 16, y = i / 16;
                    var edge = x == 0 || y == 0 || x == 15 || y == 15;
                    pixels[i] = edge ? new Color32(215, 215, 215, 255) : new Color32(255, 255, 255, 255);
                }

                texture.SetPixels32(pixels);
                texture.Apply();
                _sprite = Sprite.Create(texture, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
                return _sprite;
            }
        }

        // Crea un hijo con un SpriteRenderer de 1 casilla, del color y el orden pedidos.
        public static SpriteRenderer Create(string name, Transform parent, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}
