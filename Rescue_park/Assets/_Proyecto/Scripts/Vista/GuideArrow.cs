using UnityEngine;

namespace RescueRanch.View
{
    /// La flecha del primer día: flota sobre lo que toca hacer, y si está fuera de la pantalla se queda en el borde apuntando hacia allá.
    public sealed class GuideArrow : MonoBehaviour
    {
        private const float Hover = 1.5f;
        private const float Side = 1.5f;
        // Arriba están las tarjetas del HUD.
        private const float Top = 2.5f;

        [SerializeField] private ArtLibrary _art;
        [SerializeField] private FeelSettings _feel;

        private SpriteRenderer _arrow;

        /// A dónde apunta; null la esconde.
        public Vector2? Target { get; set; }

        private void Awake()
        {
            _arrow = gameObject.AddComponent<SpriteRenderer>();
            _arrow.sprite = _art.Get("efectos/flecha", "flecha");
            _arrow.sortingOrder = SpriteSort.Overlay;
            _arrow.enabled = false;
        }

        private void LateUpdate()
        {
            var view = Camera.main;
            _arrow.enabled = Target.HasValue && view != null;
            if (!_arrow.enabled) return;
            Vector2 low = view.ViewportToWorldPoint(Vector3.zero), high = view.ViewportToWorldPoint(Vector3.one);
            var at = Place(new Rect(low, high - low), Target.Value, out var turns);
            // Sube y baja en píxeles enteros.
            var bob = Mathf.Round(Mathf.Sin(Time.time * _feel.arrowSpeed) * _feel.arrowBob * 16f) / 16f;
            transform.SetPositionAndRotation(at + (turns % 2 == 0 ? Vector2.up : Vector2.right) * bob, Quaternion.Euler(0f, 0f, turns * 90f));
        }

        /// Dónde va la flecha para mostrar ese punto y hacia dónde mira: 0 abajo, 1 derecha, 2 arriba, 3 izquierda.
        public static Vector2 Place(Rect view, Vector2 target, out int turns)
        {
            var at = new Vector2(Mathf.Clamp(target.x, view.xMin + Side, view.xMax - Side), Mathf.Clamp(target.y, view.yMin + Side, view.yMax - Top));
            var away = target - at;
            turns = 0;
            if (Mathf.Abs(away.x) > Mathf.Abs(away.y)) turns = away.x > 0f ? 1 : 3;
            else if (away.y > 0f) turns = 2;
            if (turns == 0 && target.y >= view.yMin) at.y = Mathf.Min(target.y + Hover, view.yMax - Top);
            return at;
        }
    }
}
