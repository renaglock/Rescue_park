using UnityEngine;

namespace RescueRanch.View
{
    /// El orden de dibujo: el suelo abajo, después las sombras, y encima los objetos, animales y personas ordenados por su Y
    /// (lo de más abajo en la pantalla tapa a lo de más arriba).
    public static class SpriteSort
    {
        public const int Ground = -30000;
        public const int Shadow = -20000;
        /// Lo que va sobre todo: la vista previa del modo edición y los íconos.
        public const int Overlay = 30000;
        /// Transparencia de las sombras (semilla/LEEME.md).
        public const float ShadowAlpha = 0.35f;

        /// El orden de algo que toca el suelo en la altura y (en casillas): un paso por píxel.
        public static int ForY(float y) => -Mathf.RoundToInt(y * 16f);

        /// Agrega una sombra ovalada bajo un sprite con el pivote abajo al centro.
        public static SpriteRenderer AddShadow(Transform parent, ArtLibrary art, bool large)
        {
            var go = new GameObject("Sombra");
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = art.Get(large ? "efectos/sombra_grande" : "efectos/sombra_chica", large ? "sombra_grande" : "sombra_chica");
            renderer.color = new Color(1f, 1f, 1f, ShadowAlpha);
            renderer.sortingOrder = Shadow;
            return renderer;
        }
    }
}
