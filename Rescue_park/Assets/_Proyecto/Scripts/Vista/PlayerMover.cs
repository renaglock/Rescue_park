using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRanch.View
{
    /// Camina en 8 direcciones con la acción Jugador/Mover. Hasta dónde llega lo decide la escena (Limit).
    public sealed class PlayerMover : MonoBehaviour
    {
        [SerializeField] private InputActionAsset _controls;
        [SerializeField] private FeelSettings _feel;

        private InputAction _move;

        /// De dónde a dónde quiere ir, y a dónde llega: las cercas y lo construido en el parque, los árboles en el bosque.
        public System.Func<Vector2, Vector2, Vector2> Limit { get; set; }

        private void Start() => _move = _controls.FindAction("Jugador/Mover", true);

        private void Update()
        {
            // El mapa Jugador se apaga en el modo edición, y entonces Mover lee cero.
            var input = Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f);
            Vector2 from = transform.position;
            var to = from + input * (_feel.walkSpeed * Time.deltaTime);
            transform.position = Limit != null ? Limit(from, to) : to;
        }
    }
}
