using UnityEngine;

namespace RescueRanch.View
{
    /// El orden de dibujo: el suelo abajo, después las sombras, y encima los objetos, animales y personas ordenados por su Y
    /// (lo de más abajo en la pantalla tapa a lo de más arriba).
    public static class SpriteSort
    {
        public const int Grass = -30001;
        public const int Ground = -30000;
        /// El sendero y la laguna, sobre el suelo sombrío del bosque.
        public const int Trail = -29500;
        /// Lo que va pegado al suelo y se pisa: el puente y la rejilla del modo edición.
        public const int OnGround = -29000;
        /// Las huellas en la nieve.
        public const int Footprints = -28000;
        public const int Shadow = -20000;
        /// Lo que va sobre todo: la vista previa del modo edición y los íconos.
        public const int Overlay = 30000;
        /// Cuánto asoma la sombra propia de un objeto bajo su base, en píxeles (HANG en herramientas/arte/dibujar/suelo.py).
        public const int ShadowHang = 3;
        // La luz viene de arriba a la izquierda: la sombra ovalada se corre a la derecha, 1 píxel la chica y 2 la grande.
        internal const float Pixel = 1f / 16f;
        /// Transparencia de las sombras (semilla/LEEME.md).
        public const float ShadowAlpha = 0.35f;

        /// El orden de algo que toca el suelo en la altura y (en casillas): un paso por píxel.
        public static int ForY(float y) => -Mathf.RoundToInt(y * 16f);

        /// Agrega una sombra ovalada bajo un sprite con el pivote abajo al centro.
        public static SpriteRenderer AddShadow(Transform parent, ArtLibrary art, bool large) =>
            AddShadow(parent, art.Get(large ? "efectos/sombra_grande" : "efectos/sombra_chica", large ? "sombra_grande" : "sombra_chica"),
                new Vector3(large ? 2f * Pixel : Pixel, 0f));

        /// Agrega una sombra con su propio dibujo (la de los edificios y de las bases rectas).
        public static SpriteRenderer AddShadow(Transform parent, Sprite sprite) => AddShadow(parent, sprite, Vector3.down * (ShadowHang * Pixel));

        private static SpriteRenderer AddShadow(Transform parent, Sprite sprite, Vector3 offset)
        {
            var go = new GameObject("Sombra");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color(1f, 1f, 1f, ShadowAlpha);
            renderer.sortingOrder = Shadow;
            return renderer;
        }
    }
}
