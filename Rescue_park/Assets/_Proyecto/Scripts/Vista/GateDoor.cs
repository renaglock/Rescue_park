using UnityEngine;

namespace RescueRanch.View
{
    /// La puerta de un recinto: se abre cuando el jugador está al lado y se cierra al alejarse. Solo cambia el dibujo; por dónde se
    /// pasa lo decide ParkWalk.
    public sealed class GateDoor : MonoBehaviour
    {
        private const float OpensAt = 1.1f;

        private SpriteRenderer _renderer;
        private Sprite _closed, _opened;
        private Vector2 _center;
        private Transform _walker;

        /// Si ahora se ve abierta.
        public bool IsOpen => _renderer.sprite == _opened;

        /// Conecta sus dos dibujos y el centro de la puerta en el mundo.
        public void Set(SpriteRenderer renderer, Sprite opened, Vector2 center) =>
            (_renderer, _closed, _opened, _center) = (renderer, renderer.sprite, opened, center);

        /// A quién le abre; sin nadie (la vista previa) queda cerrada.
        public void Watch(Transform walker) => _walker = walker;

        private void Update()
        {
            if (_walker == null) return;
            var sprite = Vector2.Distance(_walker.position, _center) <= OpensAt ? _opened : _closed;
            if (_renderer.sprite != sprite) _renderer.sprite = sprite;
        }
    }
}
