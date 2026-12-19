using System.Collections.Generic;
using System.Linq;
using RescueRanch.Sanctuary;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRanch.Playtest
{
    // Modo edición de la escena de prueba: pausa el reloj, mueve un cursor con el mouse o el mando,
    // muestra la vista previa verde o roja y coloca, quita y deshace con ParkEditor.
    public class EditModeController : MonoBehaviour
    {
        [SerializeField] private TestSceneController _scene;
        [SerializeField] private Camera _camera;
        [Tooltip("Objetos que se pueden elegir con Q y E (LB y RB en el mando)")]
        [SerializeField] private string[] _palette =
        {
            "Flores", "Arbusto", "Arbol", "RocaDecorativa", "CaminoDeTierra", "Estanque", "Comedero", "Bebedero",
            "TierraBlanda", "Tunel", "Banca", "Basurero", "RecintoPequeno"
        };
        [Tooltip("Segundos entre pasos del cursor al mantener el stick")]
        [SerializeField] private float _cursorRepeat = 0.15f;

        private InputActionMap _playerMap;
        private InputActionMap _editMap;
        private InputAction _build, _point, _cursor, _place, _remove, _undo, _previous, _next, _exit;
        private List<ItemDefinition> _items;
        private SpriteRenderer _preview;
        private Vector2 _lastPointer;
        private float _cursorTimer;
        private int _enteredFrame = -1;

        public bool IsEditing { get; private set; }
        public Vector2Int Cursor { get; private set; }
        public ItemDefinition Selected => _items[SelectedIndex];
        public int SelectedIndex { get; private set; }
        public EditError PreviewResult { get; private set; }
        public EditError LastResult { get; private set; }

        private void Start()
        {
            var controls = _scene.Controls;
            _playerMap = controls.FindActionMap("Jugador", true);
            _editMap = controls.FindActionMap("Edicion", true);
            _build = controls.FindAction("Jugador/Construir", true);
            _point = controls.FindAction("Edicion/Apuntar", true);
            _cursor = controls.FindAction("Edicion/Cursor", true);
            _place = controls.FindAction("Edicion/Colocar", true);
            _remove = controls.FindAction("Edicion/Quitar", true);
            _undo = controls.FindAction("Edicion/Deshacer", true);
            _previous = controls.FindAction("Edicion/CategoriaAnterior", true);
            _next = controls.FindAction("Edicion/CategoriaSiguiente", true);
            _exit = controls.FindAction("Edicion/Salir", true);

            var catalog = _scene.Catalog.ToDictionary(i => i.Id);
            _items = _palette.Where(catalog.ContainsKey).Select(id => catalog[id]).ToList();
            _preview = PixelSquare.Create("Vista previa", transform, Color.clear, 10);
            _preview.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!IsEditing)
            {
                if (_build.WasPressedThisFrame()) SetEditing(true);
                return;
            }

            // El botón que abrió el modo edición no cuenta como acción dentro de él (B sale e Y deshace).
            if (Time.frameCount == _enteredFrame) return;
            if (_exit.WasPressedThisFrame()) { SetEditing(false); return; }

            MoveCursor();
            if (_previous.WasPressedThisFrame()) SelectedIndex = (SelectedIndex + _items.Count - 1) % _items.Count;
            if (_next.WasPressedThisFrame()) SelectedIndex = (SelectedIndex + 1) % _items.Count;
            if (_place.WasPressedThisFrame()) LastResult = _scene.Editor.Place(Selected, Cursor.x, Cursor.y);
            if (_remove.WasPressedThisFrame()) LastResult = _scene.Editor.RemoveAt(Cursor.x, Cursor.y);
            if (_undo.WasPressedThisFrame()) _scene.Editor.Undo();
            UpdatePreview();
        }

        public void SetEditing(bool editing)
        {
            if (IsEditing == editing) return;
            IsEditing = editing;
            _scene.Clock.IsPaused = editing;
            _preview.gameObject.SetActive(editing);
            LastResult = EditError.None;
            if (editing)
            {
                _playerMap.Disable();
                _editMap.Enable();
                _enteredFrame = Time.frameCount;
                Cursor = _scene.CellAt(_camera.transform.position);
                _lastPointer = _point.ReadValue<Vector2>();
            }
            else
            {
                // Al salir, lo hecho queda firme: no se puede deshacer en la próxima sesión.
                _scene.Editor.ClearHistory();
                _editMap.Disable();
                _playerMap.Enable();
            }
        }

        private void MoveCursor()
        {
            // El mouse manda cuando se mueve; si no, el stick o la cruceta mueven de a una casilla.
            var pointer = _point.ReadValue<Vector2>();
            if (pointer != _lastPointer)
            {
                _lastPointer = pointer;
                var world = _camera.ScreenToWorldPoint(new Vector3(pointer.x, pointer.y, -_camera.transform.position.z));
                Cursor = _scene.CellAt(world);
            }

            var stick = _cursor.ReadValue<Vector2>();
            _cursorTimer -= Time.unscaledDeltaTime;
            if (stick.sqrMagnitude < 0.25f) { _cursorTimer = 0f; return; }
            if (_cursorTimer > 0f) return;
            _cursorTimer = _cursorRepeat;
            var step = new Vector2Int(Mathf.Abs(stick.x) > 0.5f ? (int)Mathf.Sign(stick.x) : 0, Mathf.Abs(stick.y) > 0.5f ? (int)Mathf.Sign(stick.y) : 0);
            Cursor = new Vector2Int(Mathf.Clamp(Cursor.x + step.x, 0, _scene.Grid.Width - 1), Mathf.Clamp(Cursor.y + step.y, 0, _scene.Grid.Height - 1));
        }

        // Verde solo si se puede colocar: usa la misma validación que Place.
        private void UpdatePreview()
        {
            PreviewResult = _scene.Editor.Preview(Selected, Cursor.x, Cursor.y);
            _preview.color = PreviewResult == EditError.None ? new Color(0.2f, 1f, 0.2f, 0.55f) : new Color(1f, 0.2f, 0.2f, 0.55f);
            ParkView.Fit(_preview.transform, Selected, Cursor.x, Cursor.y);
        }
    }
}
