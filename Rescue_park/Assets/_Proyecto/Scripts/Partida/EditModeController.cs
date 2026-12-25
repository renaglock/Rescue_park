using System;
using System.Collections.Generic;
using RescueRanch.Core;
using RescueRanch.Sanctuary;
using RescueRanch.UI;
using RescueRanch.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRanch.Game
{
    /// El modo edición: pausa el reloj, recorre el parque con la cámara y le pasa el mouse o el mando a EditTool, que decide. El
    /// panel del catálogo lo conecta EditPanel.
    public sealed class EditModeController : MonoBehaviour
    {
        private const int MaxZoomOut = 2;
        // Lo que se apunta queda un poco arriba del dedo, para que se vea (GDD, "Táctil preciso"). En casillas.
        private const float AboveFinger = 1.5f;

        [SerializeField] private SanctuaryController _scene;
        [SerializeField] private Camera _camera;
        [SerializeField] private PlacementPreview _preview;
        [SerializeField] private CameraFollow _follow;
        [SerializeField] private PixelPerfectFit _fit;
        [SerializeField] private Audio.SoundPlayer _sounds;
        [Tooltip("Segundos entre pasos del cursor al mantener el stick")]
        [SerializeField] private float _cursorRepeat = 0.15f;
        [Tooltip("Casillas por segundo al recorrer el parque")]
        [SerializeField] private float _panSpeed = 14f;

        private InputActionMap _playerMap, _editMap;
        private InputAction _build, _point, _cursor, _place, _remove, _undo, _previous, _next, _exit, _move, _pan, _zoom;
        private readonly EditFingers _fingers = new EditFingers();
        private readonly List<(int id, Vector2 position)> _touches = new List<(int, Vector2)>();
        private Vector2 _lastPointer;
        private bool _usingMouse, _overUi, _subscribed;
        private float _cursorTimer;
        private int _enteredFrame = -1;

        /// Lo que tiene en la mano: cursor, objeto y si cabe.
        public EditTool Tool { get; private set; }
        /// Si el puntero está sobre un panel: ahí el clic no coloca ni quita. Lo conecta EditPanel.
        public Func<Vector2, bool> PointerOverUi { get; set; }
        public bool IsEditing { get; private set; }

        private SanctuarySession Session => _scene.Session;

        // La partida vive en GameRoot más que esta escena: se suscribe mientras está activo (docs/calidad.md).
        private void OnEnable()
        {
            if (Tool != null) Subscribe();
        }

        private void OnDisable()
        {
            if (!_subscribed) return;
            _subscribed = false;
            Session.Editor.ItemPlaced -= OnParkChanged;
            Session.Editor.ItemRemoved -= OnParkChanged;
            Session.Editor.ItemMoved -= OnParkMoved;
            Session.Wallet.CoinsChanged -= OnCoinsChanged;
        }

        private void Subscribe()
        {
            if (_subscribed) return;
            _subscribed = true;
            Session.Editor.ItemPlaced += OnParkChanged;
            Session.Editor.ItemRemoved += OnParkChanged;
            Session.Editor.ItemMoved += OnParkMoved;
            Session.Wallet.CoinsChanged += OnCoinsChanged;
        }

        private void PlayFeedback(EditFeedback feedback) =>
            _sounds.Play(feedback switch
            {
                EditFeedback.Placed => Audio.Sfx.Pop,
                EditFeedback.Taken => Audio.Sfx.Click,
                EditFeedback.Removed => Audio.Sfx.Remove,
                EditFeedback.Undone => Audio.Sfx.Undo,
                _ => Audio.Sfx.Error
            });

        private void OnParkChanged(PlacedItem _) => Tool.ParkChanged();

        private void OnParkMoved(PlacedItem from, PlacedItem to) => Tool.ParkChanged();

        private void OnCoinsChanged(int coins) => Tool.ParkChanged();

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
            Tool = new EditTool(Session, _scene.Catalog.ForSale);
            Tool.Happened += PlayFeedback;
            Subscribe();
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
            if (_exit.WasPressedThisFrame())
            {
                SetEditing(false);
                return;
            }

            var pointer = _point.ReadValue<Vector2>();
            if (pointer != _lastPointer) _usingMouse = true;
            _lastPointer = pointer;
            ReadFingers();
            _overUi = _usingMouse && PointerOverUi != null && PointerOverUi(pointer);
            if (!_place.IsPressed()) Tool.Release();
            MoveCamera();
            MoveCursor();
            if (_previous.WasPressedThisFrame()) Tool.SelectNext(-1);
            if (_next.WasPressedThisFrame()) Tool.SelectNext(1);
            if (_undo.WasPressedThisFrame()) Tool.Undo();
            if (!_overUi) ActOnCursor();
            UpdatePreview();
        }

        // Un dedo lleva el cursor y dos mueven la cámara. Colocar, mover y quitar son botones: nada se cobra por arrastrar.
        private void ReadFingers()
        {
            if (Touchscreen.current == null) return;
            _touches.Clear();
            foreach (var touch in Touchscreen.current.touches)
                if (touch.isInProgress) _touches.Add((touch.touchId.ReadValue(), touch.position.ReadValue()));
            _fingers.Read(_touches, PointerOverUi);
            if (ControlHints.Current == ControlScheme.Touch) _usingMouse = false;
            if (_fingers.Point is { } point) Tool.MoveTo(Cells.At(WorldAt(point) + Vector2.up * AboveFinger));
            _follow.Focus -= WorldAt(_fingers.Pan) - WorldAt(Vector2.zero);
            _fit.ZoomOut = Mathf.Clamp(_fit.ZoomOut + _fingers.ZoomOut, 0, MaxZoomOut);
        }

        private Vector2 WorldAt(Vector2 screen) => _camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_camera.transform.position.z));

        private void ActOnCursor()
        {
            // El navegador del teléfono repite cada toque como un clic: con el dedo solo se coloca con su botón.
            if (ControlHints.Current == ControlScheme.Touch && Mouse.current != null && Mouse.current.leftButton.isPressed) return;
            if (_move.WasPressedThisFrame()) Tool.TakeOrDrop();
            else if (_place.WasPressedThisFrame()) Tool.Press();
            else if (_place.IsPressed()) Tool.Hold();
            if (_remove.WasPressedThisFrame()) Tool.Remove();
        }

        // Recorre el terreno abierto y se aleja con la rueda. El tiempo está detenido, así que se mide sin escala.
        private void MoveCamera()
        {
            var pan = Vector2.ClampMagnitude(_pan.ReadValue<Vector2>(), 1f) * (_panSpeed * Time.unscaledDeltaTime);
            var center = (_follow.Focus ?? Vector2.zero) + pan;
            _follow.Focus = new Vector2(Mathf.Clamp(center.x, 0f, Session.Grid.OpenWidth), Mathf.Clamp(center.y, 0f, Session.Grid.OpenHeight));
            if (!_zoom.WasPressedThisFrame() || _overUi) return;
            _fit.ZoomOut = Mathf.Clamp(_fit.ZoomOut - (int)Mathf.Sign(_zoom.ReadValue<float>()), 0, MaxZoomOut);
        }

        /// Entra al modo edición o sale de él.
        public void SetEditing(bool editing)
        {
            // El recuento también detiene el reloj, y al cerrarse lo soltaría con el modo edición abierto.
            // Camino al bosque tampoco se abre: la partida seguiría allá con el reloj detenido.
            if (IsEditing == editing || (editing && (Session.SummaryOpen || (GameRoot.Instance != null && GameRoot.Instance.IsLoading)))) return;
            IsEditing = editing;
            Session.Clock.IsPaused = editing;
            if (_scene.Music != null) _scene.Music.SetEditing(editing);
            _scene.SetHudVisible(!editing);
            _follow.Focus = editing ? _camera.transform.position : (Vector2?)null;
            _fit.ZoomOut = 0;
            if (editing)
            {
                _preview.Show(Session.Grid);
                Tool.Begin(Cells.At(_camera.transform.position));
                _playerMap.Disable();
                _editMap.Enable();
                _enteredFrame = Time.frameCount;
                _lastPointer = _point.ReadValue<Vector2>();
            }
            else
            {
                _preview.Hide();
                Tool.End();
                _editMap.Disable();
                _playerMap.Enable();
            }
        }

        /// Elige un objeto y lleva el cursor a esa casilla, como el mouse (lo usan las capturas).
        public void PointAt(string itemId, Vector2Int cell)
        {
            Tool.Select(itemId);
            _usingMouse = false;
            Tool.MoveTo(cell);
        }

        // El mouse manda cuando se mueve; si no, el stick o la cruceta mueven de a una casilla.
        private void MoveCursor()
        {
            // También con el mouse quieto: la cámara puede estar recorriendo el parque. Sobre el panel, el cursor se queda.
            if (_usingMouse && !_overUi)
                Tool.MoveTo(Cells.At(WorldAt(_lastPointer)));
            var stick = _cursor.ReadValue<Vector2>();
            _cursorTimer -= Time.unscaledDeltaTime;
            if (stick.sqrMagnitude < 0.25f)
            {
                _cursorTimer = 0f;
                return;
            }

            _usingMouse = false;
            if (_cursorTimer > 0f) return;
            _cursorTimer = _cursorRepeat;
            Tool.Step(new Vector2Int(Mathf.Abs(stick.x) > 0.5f ? (int)Mathf.Sign(stick.x) : 0, Mathf.Abs(stick.y) > 0.5f ? (int)Mathf.Sign(stick.y) : 0));
        }

        private void UpdatePreview()
        {
            if (!Tool.RefreshPreview()) return;
            var tone = Tool.PreviewResult != EditError.None ? PlacementPreview.Tone.Blocked
                : Tool.PreviewLacksPath ? PlacementPreview.Tone.Warning : PlacementPreview.Tone.Fits;
            _preview.Preview(Session.Grid, new PlacedItem(Tool.Carrying?.Id ?? 0, Tool.InHand, Tool.Cursor.x, Tool.Cursor.y, 0), Session.Clock.Season, tone);
        }
    }
}
