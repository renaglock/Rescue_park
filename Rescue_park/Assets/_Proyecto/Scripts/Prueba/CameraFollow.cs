using UnityEngine;

namespace RescueRanch.Playtest
{
    /// Sigue al personaje sin Cinemachine. Redondea a 1 px (1/16 de casilla) para no romper la Pixel Perfect Camera.
    public class CameraFollow : MonoBehaviour
    {
        private const float PixelsPerUnit = 16f;

        [SerializeField] private Transform _target;
        [Tooltip("Qué tan rápido alcanza al personaje; 0 = pegada")]
        [SerializeField] private float _smoothTime = 0.12f;

        private Vector3 _velocity;
        private Vector3 _position;

        private void Start() => _position = transform.position;

        private void LateUpdate()
        {
            if (_target == null) return;
            var goal = new Vector3(_target.position.x, _target.position.y, transform.position.z);
            // La posición sin redondear se guarda aparte; si se redondeara la misma, la cámara se trabaría en pasos chicos.
            _position = _smoothTime > 0f ? Vector3.SmoothDamp(_position, goal, ref _velocity, _smoothTime) : goal;
            transform.position = new Vector3(Snap(_position.x), Snap(_position.y), goal.z);
        }

        private static float Snap(float v) => Mathf.Round(v * PixelsPerUnit) / PixelsPerUnit;
    }
}
