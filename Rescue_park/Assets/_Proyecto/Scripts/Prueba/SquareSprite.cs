using UnityEngine;

namespace RescueRanch.Playtest
{
    /// Pone el cuadrado generado por código en el SpriteRenderer, con su color (personaje y conejo de la escena de prueba).
    [RequireComponent(typeof(SpriteRenderer))]
    public class SquareSprite : MonoBehaviour
    {
        [SerializeField] private Color _color = Color.white;

        private void Awake()
        {
            var renderer = GetComponent<SpriteRenderer>();
            renderer.sprite = PixelSquare.Sprite;
            renderer.color = _color;
        }
    }
}
