using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Game;
using RescueRanch.Sanctuary;
using RescueRanch.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRanch.Playtest
{
    /// El modo edición: pausa el reloj, mueve un cursor con el mouse o el mando, recorre el parque con la cámara, muestra la vista
    /// previa y coloca, pinta, mueve, quita y deshace con ParkEditor. El panel del catálogo lo conecta EditPanel.
    public class EditModeController : MonoBehaviour
    {
        [SerializeField] private TestSceneController _scene;
        [SerializeField] private Camera _camera;
        [SerializeField] private PlacementPreview _preview;
        [SerializeField] private CameraFollow _follow;
        [SerializeField] private PixelPerfectFit _fit;
        [Tooltip("Segundos entre pasos del cursor al mantener el stick")]
        [SerializeField] private float _cursorRepeat = 0.15f;

        [Tooltip("Casillas por segundo al recorrer el parque")]
        [SerializeField] private float _panSpeed = 14f;

        private const int MaxZoomOut = 2;

        private InputActionMap _playerMap;
        private InputActionMap _editMap;
        private InputAction _build, _point, _cursor, _place, _remove, _undo, _previous, _next, _exit, _move, _pan, _zoom;
        private List<ItemDefinition> _items;
        // Los que se pintan casilla por casilla al mantener apretado: caminos, agua, setos y cercas.
        private HashSet<string> _painted;
        private Vector2 _lastPointer;
        private bool _usingMouse;
        private bool _overUi;
        // El trazo empezó colocando en el parque: ni al soltar algo que se movía ni al salir del panel apretando.
        private bool _painting;
        private float _cursorTimer;
        private int _enteredFrame = -1;
        // Id del objeto que se está moviendo (0 = ninguno): M lo toma y M o clic lo suelta en el cursor.
        private int _carryingId;
        // La vista previa se recalcula solo si cambió algo: PreviewMove arma y desarma el grupo, y no va en cada cuadro.
        private (Vector2Int cursor, int carrying, int item, int version) _previewKey;
        private int _parkVersion;
        private bool _subscribed;

        /// Si el puntero está sobre un panel: ahí el clic no coloca ni quita. Lo conecta EditPanel.
        public Func<Vector2, bool> PointerOverUi { get; set; }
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
            _pan = controls.FindAction("Edicion/Paneo", true);
            _zoom = controls.FindAction("Edicion/Zoom", true);

            Subscribe();
            _items = _scene.Catalog.ForSale.Select(i => i.Definition).ToList();
            _painted = new HashSet<string>(_scene.Catalog.ForSale.Where(i => i.PaintedPerCell).Select(i => i.Id));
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

            var pointer = _point.ReadValue<Vector2>();
            if (pointer != _lastPointer) _usingMouse = true;
            _lastPointer = pointer;
            _overUi = _usingMouse && PointerOverUi != null && PointerOverUi(pointer);
            _painting &= _place.IsPressed();
            MoveCamera();
            MoveCursor();
            if (_previous.WasPressedThisFrame()) SelectNext(-1);
            if (_next.WasPressedThisFrame()) SelectNext(1);
            if (_undo.WasPressedThisFrame()) Undo();
            if (!_overUi) ActOnCursor();
            UpdatePreview();
        }

        private void ActOnCursor()
        {
            if (_move.WasPressedThisFrame() && _carryingId == 0) _carryingId = _scene.Grid.GetPlacementAt(Cursor.x, Cursor.y)?.Id ?? 0;
            else if (_carryingId != 0 && (_move.WasPressedThisFrame() || _place.WasPressedThisFrame())) Drop();
            else if (_place.WasPressedThisFrame()) Place();
            else if (_painting && _painted.Contains(Selected.Id) && _scene.Editor.Preview(Selected, Cursor.x, Cursor.y) == EditError.None) Place();
            if (_remove.WasPressedThisFrame()) { _carryingId = 0; LastResult = _scene.Editor.RemoveAt(Cursor.x, Cursor.y); }
        }

        private void Place()
        {
            LastResult = _scene.Editor.Place(Selected, Cursor.x, Cursor.y);
            _painting = true;
        }

        /// Deshace lo último y suelta lo que se estaba moviendo.
        public void Undo()
        {
            _carryingId = 0;
            LastResult = EditError.None;
            _scene.Editor.Undo();
        }

        /// Si el nivel y las misiones ya abrieron el objeto.
        public bool IsUnlocked(ItemDefinition item) => _scene.Level.IsItemUnlocked(item) && _scene.Missions.IsItemUnlocked(item.Id);

        // El siguiente objeto abierto del catálogo, en orden y dando la vuelta.
        private void SelectNext(int step)
        {
            _carryingId = 0;
            LastResult = EditError.None;
            for (var i = 1; i <= _items.Count; i++)
            {
                var index = (SelectedIndex + step * i + _items.Count * i) % _items.Count;
                if (!IsUnlocked(_items[index])) continue;
                SelectedIndex = index;
                return;
            }
        }

        // Recorre el terreno abierto y se aleja con la rueda. El tiempo está detenido, así que se mide sin escala.
        private void MoveCamera()
        {
            var pan = Vector2.ClampMagnitude(_pan.ReadValue<Vector2>(), 1f) * (_panSpeed * Time.unscaledDeltaTime);
            var center = (_follow.Focus ?? Vector2.zero) + pan;
            _follow.Focus = new Vector2(Mathf.Clamp(center.x, 0f, _scene.Grid.OpenWidth), Mathf.Clamp(center.y, 0f, _scene.Grid.OpenHeight));
            if (!_zoom.WasPressedThisFrame() || _overUi) return;
            _fit.ZoomOut = Mathf.Clamp(_fit.ZoomOut - (int)Mathf.Sign(_zoom.ReadValue<float>()), 0, MaxZoomOut);
        }

        public void SetEditing(bool editing)
        {
            // El recuento también detiene el reloj, y al cerrarse lo soltaría con el modo edición abierto.
            // Camino al bosque tampoco se abre: la partida seguiría allá con el reloj detenido.
            if (IsEditing == editing || (editing && (_scene.SummaryOpen || (GameRoot.Instance != null && GameRoot.Instance.IsLoading)))) return;
            IsEditing = editing;
            _scene.Clock.IsPaused = editing;
            if (_scene.Music != null) _scene.Music.SetEditing(editing);
            _scene.SetHudVisible(!editing);
            _follow.Focus = editing ? _camera.transform.position : (Vector2?)null;
            _fit.ZoomOut = 0;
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

        /// Elige un objeto del catálogo.
        public void Select(string itemId)
        {
            var index = _items.FindIndex(i => i.Id == itemId);
            if (index < 0) throw new ArgumentException($"{itemId} no se vende en el catálogo", nameof(itemId));
            SelectedIndex = index;
            _carryingId = 0;
            LastResult = EditError.None;
        }

        /// Elige un objeto y lleva el cursor a esa casilla, como el mouse (lo usan las capturas).
        public void PointAt(string itemId, Vector2Int cell)
        {
            Select(itemId);
            _usingMouse = false;
            Cursor = cell;
        }

        private void MoveCursor()
        {
            // El mouse manda cuando se mueve; si no, el stick o la cruceta mueven de a una casilla.
            var before = Cursor;
            // También con el mouse quieto: la cámara puede estar recorriendo el parque. Sobre el panel, el cursor se queda.
            if (_usingMouse && !_overUi)
            {
                var world = _camera.ScreenToWorldPoint(new Vector3(_lastPointer.x, _lastPointer.y, -_camera.transform.position.z));
                Cursor = TestSceneController.CellAt(world);
            }

            MoveCursorWithStick();
            // El motivo del último rechazo se lee hasta que el cursor cambia de casilla.
            if (Cursor != before) LastResult = EditError.None;
        }

        private void MoveCursorWithStick()
        {
            var stick = _cursor.ReadValue<Vector2>();
            _cursorTimer -= Time.unscaledDeltaTime;
            if (stick.sqrMagnitude < 0.25f) { _cursorTimer = 0f; return; }
            _usingMouse = false;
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
