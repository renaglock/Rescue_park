using System.Collections.Generic;
using UnityEngine;

namespace RescueRanch.Playtest
{
    /// Dibuja a los visitantes con cuadrados: azul si caminan, amarillo si miran, gris si se van. Reusa los cuadrados.
    public class VisitorView : MonoBehaviour
    {
        private static readonly Color Walking = new Color32(90, 140, 230, 255);
        private static readonly Color Looking = new Color32(240, 210, 80, 255);
        private static readonly Color Leaving = new Color32(150, 150, 160, 255);

        [SerializeField] private TestSceneController _scene;

        private readonly List<SpriteRenderer> _pool = new List<SpriteRenderer>();
        private Transform _root;

        /// Cuántos cuadrados se ven ahora.
        public int ActiveCount { get; private set; }

        private void Awake()
        {
            _root = new GameObject("Visitantes").transform;
            _root.SetParent(transform, false);
        }

        private void LateUpdate()
        {
            var visitors = _scene.Crowd.Visitors;
            while (_pool.Count < visitors.Count)
            {
                var square = PixelSquare.Create("Visitante", _root, Walking, ParkView.VisitorOrder);
                square.transform.localScale = new Vector3(0.5f, 0.75f, 1f);
                _pool.Add(square);
            }

            for (var i = 0; i < _pool.Count; i++)
            {
                var active = i < visitors.Count;
                if (_pool[i].gameObject.activeSelf != active) _pool[i].gameObject.SetActive(active);
                if (!active) continue;
                var visitor = visitors[i];
                _pool[i].transform.localPosition = TestSceneController.CellCenter(0, 0) + (Vector3)visitor.Position;
                _pool[i].color = visitor.IsLeaving ? Leaving : visitor.IsLooking ? Looking : Walking;
            }

            ActiveCount = visitors.Count;
        }
    }
}
