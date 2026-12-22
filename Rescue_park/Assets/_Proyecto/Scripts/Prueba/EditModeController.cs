using System.Collections.Generic;
using System.Linq;
using RescueRanch.Sanctuary;
using RescueRanch.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRanch.Playtest
{
    /// Modo edición de la escena de prueba: pausa el reloj, mueve un cursor con el mouse o el mando,
    /// muestra la vista previa verde o roja y coloca, mueve, quita y deshace con ParkEditor.
    public class EditModeController : MonoBehaviour
    {
        [SerializeField] private TestSceneController _scene;
        [SerializeField] private Camera _camera;
        [SerializeField] private PlacementPreview _preview;
        [Tooltip("Objetos que se pueden elegir con Q y E (LB y RB en el mando)")]
        [SerializeField]
        private string[] _palette =
        {
            "Flores", "Arbusto", "Arbol", "RocaDecorativa", "CaminoDeTierra", "Estanque", "Comedero", "Bebedero",
            "TierraBlanda", "Tunel", "Banca", "Basurero", "RecintoPequeno"
        };
        [Tooltip("Segundos entre pasos del cursor al mantener el stick")]
        [SerializeField] private float _cursorRepeat = 0.15f;

        private InputActionMap _playerMap;
        private InputActionMap _editMap;
        private InputAction _build, _point, _cursor, _place, _remove, _undo, _previous, _next, _exit, _move;
        private List<ItemDefinition> _items;
        private Vector2 _lastPointer;
        private float _cursorTimer;
        private int _enteredFrame = -1;
        // Id del objeto que se está moviendo (0 = ninguno): M lo toma y M o clic lo suelta en el cursor.
        private int _carryingId;
        // La vista previa se recalcula solo si cambió algo: PreviewMove arma y desarma el grupo, y no va en cada cuadro.
        private (Vector2Int cursor, int carrying, int item, int version) _previewKey;
        private int _parkVersion;
        private bool _subscribed;

        public bool IsEditing { get; private set; }
        public Vector2Int Cursor { get; private set; }
        public ItemDefinition Selected => _items[SelectedIndex];
        public int SelectedIndex { get; private set; }
        public EditError PreviewResult { get; private set; }
        /// Se puede colocar, pero ahí no atendería a nadie: un servicio sin camino o un basurero lejos de ellos.
        public bool PreviewLacksPath { get; private set; }
        public EditError LastResult { get; private set; }
        /// Lo que se está moviendo, o null.
        public PlacedItem Carrying => _carryingId == 0 ? null : _scene.Grid.GetPlacement(_carryingId);

        // La partida vive en GameRoot más que esta escena: se suscribe mientras está activo (docs/calidad.md).
        private void OnEnable()
        {
            if (_items != null) Subscribe();
        }

        private void OnDisable()
        {
            if (!_subscribed) return;
            _subscribed = false;
            _scene.Editor.ItemPlaced -= OnParkChanged;
            _scene.Editor.ItemRemoved -= OnParkChanged;
            _scene.Editor.ItemMoved -= OnParkMoved;
            _scene.Wallet.CoinsChanged -= OnCoinsChanged;
        }

        private void Subscribe()
        {
            if (_subscribed) return;
            _subscribed = true;
            _scene.Editor.ItemPlaced += OnParkChanged;
            _scene.Editor.ItemRemoved += OnParkChanged;
            _scene.Editor.ItemMoved += OnParkMoved;
            _scene.Wallet.CoinsChanged += OnCoinsChanged;
        }

        private void OnParkChanged(PlacedItem _) => _parkVersion++;

        private void OnParkMoved(PlacedItem from, PlacedItem to) => _parkVersion++;

        private void OnCoinsChanged(int coins) => _parkVersion++;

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
            _move = controls.FindAction("Edicion/Mover", true);

            Subscribe();
            var catalog = _scene.Catalog.ToDictionary(i => i.Id);
            _items = _palette.Where(catalog.ContainsKey).Select(id => catalog[id]).ToList();
            _preview.Hide();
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
            if (_move.WasPressedThisFrame() && _carryingId == 0) _carryingId = _scene.Grid.GetPlacementAt(Cursor.x, Cursor.y)?.Id ?? 0;
            else if (_carryingId != 0 && (_move.WasPressedThisFrame() || _place.WasPressedThisFrame())) Drop();
            else if (_place.WasPressedThisFrame()) LastResult = _scene.Editor.Place(Selected, Cursor.x, Cursor.y);
            if (_remove.WasPressedThisFrame()) { _carryingId = 0; LastResult = _scene.Editor.RemoveAt(Cursor.x, Cursor.y); }
            if (_undo.WasPressedThisFrame()) { _carryingId = 0; _scene.Editor.Undo(); }
            UpdatePreview();
        }

        public void SetEditing(bool editing)
        {
            if (IsEditing == editing) return;
            IsEditing = editing;
            _scene.Clock.IsPaused = editing || _scene.SummaryOpen; // el panel del recuento también detiene el reloj
            if (_scene.Music != null) _scene.Music.SetEditing(editing);
            if (editing) _preview.Show(_scene.Grid);
            else _preview.Hide();
            // Ninguna versión del parque es −1: la vista previa se calcula siempre al entrar.
            _previewKey = (default, 0, 0, -1);
            LastResult = EditError.None;
            _carryingId = 0;
            if (editing)
            {
                _playerMap.Disable();
                _editMap.Enable();
                _enteredFrame = Time.frameCount;
                Cursor = TestSceneController.CellAt(_camera.transform.position);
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

        /// Elige un objeto de la paleta y lleva el cursor a esa casilla, como el mouse (lo usan las capturas).
        public void PointAt(string itemId, Vector2Int cell)
        {
            var index = _items.FindIndex(i => i.Id == itemId);
            if (index < 0) throw new System.ArgumentException($"{itemId} no está en la paleta del modo edición", nameof(itemId));
            SelectedIndex = index;
            Cursor = cell;
        }

        private void MoveCursor()
        {
            // El mouse manda cuando se mueve; si no, el stick o la cruceta mueven de a una casilla.
            var pointer = _point.ReadValue<Vector2>();
            if (pointer != _lastPointer)
            {
                _lastPointer = pointer;
                var world = _camera.ScreenToWorldPoint(new Vector3(pointer.x, pointer.y, -_camera.transform.position.z));
                Cursor = TestSceneController.CellAt(world);
            }

            var stick = _cursor.ReadValue<Vector2>();
            _cursorTimer -= Time.unscaledDeltaTime;
            if (stick.sqrMagnitude < 0.25f) { _cursorTimer = 0f; return; }
            if (_cursorTimer > 0f) return;
            _cursorTimer = _cursorRepeat;
            var step = new Vector2Int(Mathf.Abs(stick.x) > 0.5f ? (int)Mathf.Sign(stick.x) : 0, Mathf.Abs(stick.y) > 0.5f ? (int)Mathf.Sign(stick.y) : 0);
            Cursor = new Vector2Int(Mathf.Clamp(Cursor.x + step.x, 0, _scene.Grid.Width - 1), Mathf.Clamp(Cursor.y + step.y, 0, _scene.Grid.Height - 1));
        }

        private void Drop()
        {
            LastResult = _scene.Editor.Move(_carryingId, Cursor.x, Cursor.y);
            if (LastResult == EditError.None) _carryingId = 0;
        }

        // Verde solo si se puede: usa la misma validación que Place y Move.
        private void UpdatePreview()
        {
            var key = (Cursor, _carryingId, SelectedIndex, _parkVersion);
            if (key == _previewKey) return;
            _previewKey = key;
            var carrying = Carrying;
            var item = carrying?.Item ?? Selected;
            PreviewResult = carrying != null ? _scene.Editor.PreviewMove(carrying.Id, Cursor.x, Cursor.y) : _scene.Editor.Preview(item, Cursor.x, Cursor.y);
            PreviewLacksPath = PreviewResult == EditError.None && _scene.Editor.PreviewLacksPath(item, Cursor.x, Cursor.y, _scene.EconomySettings);
            var tone = PreviewResult != EditError.None ? PlacementPreview.Tone.Blocked
                : PreviewLacksPath ? PlacementPreview.Tone.Warning : PlacementPreview.Tone.Fits;
            _preview.Preview(_scene.Grid, new PlacedItem(_carryingId, item, Cursor.x, Cursor.y, 0), _scene.Clock.Season, tone);
        }
    }
}
