using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRanch.Playtest
{
    /// Camina en 8 direcciones con la acción Jugador/Mover, sin salir del terreno abierto del nivel.
    public class PlayerMover : MonoBehaviour
    {
        [SerializeField] private TestSceneController _scene;
        [SerializeField] private RescueRanch.View.FeelSettings _feel;

        private InputAction _move;

        private void Start() => _move = _scene.Controls.FindAction("Jugador/Mover", true);

        private void Update()
        {
            // El mapa Jugador se apaga en el modo edición, y entonces Mover lee cero.
            var input = Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f);
            var p = transform.position + (Vector3)(input * (_feel.walkSpeed * Time.deltaTime));
            p.x = Mathf.Clamp(p.x, 0.5f, _scene.Grid.OpenWidth - 0.5f);
            p.y = Mathf.Clamp(p.y, 0.5f, _scene.Grid.OpenHeight - 0.5f);
            transform.position = p;
        }
    }
}
