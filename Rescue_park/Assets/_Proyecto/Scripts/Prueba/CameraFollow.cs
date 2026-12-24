using UnityEngine;

namespace RescueRanch.Playtest
{
    /// Sigue al personaje sin Cinemachine. Redondea a 1 px (1/16 de casilla) para no romper la Pixel Perfect Camera.
    public class CameraFollow : MonoBehaviour
    {
        private const float PixelsPerUnit = 16f;

        [SerializeField] private Transform _target;
        [Tooltip("De aquí sale qué tan rápido alcanza al personaje (cameraSmooth)")]
        [SerializeField] private RescueRanch.View.FeelSettings _feel;

        /// El punto que mira en vez del personaje (el modo edición recorre el parque); null = el personaje.
        public Vector2? Focus { get; set; }

        private Vector3 _velocity;
        private Vector3 _position;

        // Parte ya sobre el personaje: al volver del bosque no cruza el parque para alcanzarlo.
        private void Start() => _position = _target != null ? new Vector3(_target.position.x, _target.position.y, transform.position.z) : transform.position;

        private void LateUpdate()
        {
            if (_target == null) return;
            var center = Focus ?? (Vector2)_target.position;
            var goal = new Vector3(center.x, center.y, transform.position.z);
            // La posición sin redondear se guarda aparte; si se redondeara la misma, la cámara se trabaría en pasos chicos.
            var smooth = _feel != null ? _feel.cameraSmooth : 0f;
            _position = smooth > 0f ? Vector3.SmoothDamp(_position, goal, ref _velocity, smooth) : goal;
            transform.position = new Vector3(Snap(_position.x), Snap(_position.y), goal.z);
        }

        private static float Snap(float v) => Mathf.Round(v * PixelsPerUnit) / PixelsPerUnit;
    }
}
