using System.Collections.Generic;
using UnityEngine;

namespace RescueRanch.View
{
    /// El pasto que va debajo de todo: una textura grande que se repite sin costura. Encima, un Tilemap pinta solo caminos, agua y
    /// suelo gastado, con el borde transparente.
    public sealed class GrassCarpet : MonoBehaviour
    {
        private readonly List<SpriteRenderer> _pieces = new List<SpriteRenderer>();
        private RectInt _area;

        /// Cubre al menos esa área, en casillas, con el pasto de esa estación.
        public void Lay(Sprite grass, RectInt area)
        {
            if (grass == null) throw new System.ArgumentNullException(nameof(grass));
            if (!_area.Equals(area)) Rebuild(area, Mathf.RoundToInt(grass.bounds.size.x));
            foreach (var piece in _pieces) piece.sprite = grass;
        }

        private void Rebuild(RectInt area, int size)
        {
            _area = area;
            foreach (var piece in _pieces) Destroy(piece.gameObject);
            _pieces.Clear();
            for (var x = area.xMin; x < area.xMax; x += size)
                for (var y = area.yMin; y < area.yMax; y += size)
                {
                    var piece = new GameObject("Pasto").AddComponent<SpriteRenderer>();
                    piece.transform.SetParent(transform, false);
                    piece.transform.localPosition = new Vector3(x + size / 2f, y + size / 2f);
                    piece.sortingOrder = SpriteSort.Grass;
                    _pieces.Add(piece);
                }
        }
    }
}
