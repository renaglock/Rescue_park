using UnityEngine;

namespace RescueRanch.Core
{
    /// De la grilla al mundo y al revés: 1 casilla = 1 unidad = 16 px.
    public static class Cells
    {
        /// Medio ancho de los pies: el personaje no se mete de lado en un árbol ni en una cerca.
        public const float FootHalfWidth = 0.25f;

        /// La casilla que contiene ese punto del mundo.
        public static Vector2Int At(Vector2 world) => new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));

        /// El centro de la casilla en el mundo.
        public static Vector2 Center(int x, int y) => new Vector2(x + 0.5f, y + 0.5f);
    }
}
