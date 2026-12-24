using RescueRanch.Animals;
using RescueRanch.UI;
using RescueRanch.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRanch.Game
{
    /// Abre la ficha de un animal al tocarlo, o con el botón de la ficha si está cerca, y desde ahí lo cuida o le cambia el nombre.
    /// Mientras se ve, el día espera.
    public sealed class AnimalInspector : MonoBehaviour
    {
        // Cuánto le puede errar el dedo al dibujo del animal, en casillas.
        private const float TouchMargin = 0.8f;

        [SerializeField] private SanctuaryController _scene;
        [SerializeField] private AnimalsView _animals;
        [SerializeField] private AnimalCardView _card;
        [SerializeField] private AnimalNaming _naming;
        [SerializeField] private HudView _hud;
        [SerializeField] private ArtLibrary _art;
        [SerializeField] private InputActionAsset _controls;

        private InputAction _open, _close, _care;
        private AnimalState _animal;

        /// Si se ve la ficha o la ventana del nombre.
        public bool IsOpen => _animal != null;

        private void Awake()
        {
            _open = _controls.FindAction("Jugador/Ficha", true);
            _close = _controls.FindAction("Historia/Saltar", true);
            _care = _controls.FindAction("Historia/Cuidar", true);
        }

        private void OnEnable()
        {
            _card.CareRequested += Care;
            _card.RenameRequested += Rename;
            _card.Closed += Close;
        }

        private void OnDisable()
        {
            _card.CareRequested -= Care;
            _card.RenameRequested -= Rename;
            _card.Closed -= Close;
        }

        /// Si esta vez se abrió la ficha: tocó a un animal, o apretó su botón cerca de near (null si no hay ninguno).
        public bool TryOpen(AnimalState near)
        {
            var animal = _open.WasPressedThisFrame() ? near : Touched();
            if (animal == null) return false;
            Open(animal);
            return true;
        }

        /// Abre la ficha de ese animal.
        public void Open(AnimalState animal)
        {
            _animal = animal;
            _controls.FindActionMap("Jugador", true).Disable();
            _controls.FindActionMap("Historia", true).Enable();
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen || _naming.IsOpen) return;
            _animal = null;
            _card.Hide();
            _controls.FindActionMap("Historia", true).Disable();
            _controls.FindActionMap("Jugador", true).Enable();
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (_close.WasPressedThisFrame())
            {
                // Un solo paso atrás por vez: del nombre a la ficha, y de la ficha al parque.
                if (_naming.IsOpen) _naming.Close();
                else Close();
            }
            else if (_care.WasPressedThisFrame() && !_naming.IsOpen) Care();
        }

        private AnimalState Touched()
        {
            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame) return null;
            var screen = pointer.position.ReadValue();
            var camera = Camera.main;
            return camera == null || _hud.Covers(screen) ? null : _animals.Touched(camera.ScreenToWorldPoint(screen), TouchMargin);
        }

        private void Care()
        {
            if (!IsOpen) return;
            var kind = _scene.CareFor(_animal);
            // En la clínica ya no se ve: la ficha se cierra y queda el aviso.
            if (kind == CareKind.NeedsClinic) Close();
            else Refresh();
        }

        // La ficha se esconde mientras tanto, para que el mando no llegue a sus botones.
        private void Rename()
        {
            if (!IsOpen) return;
            _card.Hide();
            _naming.Open(_animal, _scene.Session, false, () =>
            {
                // Al cerrar la ventana vuelve la ficha, no el jugador.
                _controls.FindActionMap("Jugador", true).Disable();
                Refresh();
            });
        }

        private void Refresh() => _card.Show(AnimalCardModel.From(_animal, _scene.Session), AnimalSheets.Portrait(_art, _animal, _scene.Session.Content.Species(_animal.speciesId)));
    }
}
