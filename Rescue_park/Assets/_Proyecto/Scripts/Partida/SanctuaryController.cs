using RescueRanch.Animals;
using RescueRanch.Sanctuary;
using RescueRanch.UI;
using RescueRanch.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRanch.Game
{
    /// Conecta la partida (SanctuarySession) con la escena del santuario: avanza el reloj, hace lo que pide el botón de interactuar
    /// y abre el recuento. La partida viene de GameRoot; al abrir la escena sola en el Editor, de SessionSource o del día 1.
    [DefaultExecutionOrder(-100)]
    public sealed class SanctuaryController : MonoBehaviour
    {
        [SerializeField] private InputActionAsset _controls;
        [SerializeField] private GameContentAssets _content;
        [SerializeField] private Transform _player;
        [SerializeField] private Transform _bed;
        [Tooltip("Arbusto de bayas: con E se recoge una del bosque")]
        [SerializeField] private Transform _berryBush;
        [SerializeField] private ParkGroundView _ground;
        [SerializeField] private ParkObjectsView _objects;
        [SerializeField] private AnimalsView _animals;
        [SerializeField] private VisitorCrowdView _visitors;
        [SerializeField] private HudView _hud;
        [SerializeField] private SummaryView _summary;
        [SerializeField] private DayLightView _dayLight;
        [SerializeField] private ForestGate _gate;
        [SerializeField] private RosaGuide _rosa;
        [SerializeField] private YardView _yard;
        [Tooltip("La reja del prólogo")]
        [SerializeField] private Transform _oldGate;
        [SerializeField] private AnimalInspector _inspector;
        [SerializeField] private Audio.SoundPlayer _sounds;
        [SerializeField] private Audio.Ambience _ambience;
        [Tooltip("Solo en la escena de prueba; en el juego la música viene de Boot")]
        [SerializeField] private GameMusic _music;
        [Tooltip("Solo en la escena de prueba: con qué partida empieza en vez del día 1")]
        [SerializeField] private SessionSource _source;
        [Tooltip("A balancear: cuánto sube una barra con cada interacción")]
        [SerializeField] private float _careAmount = 40f;
        [SerializeField] private float _interactDistance = 1.5f;

        private InputAction _interact, _pause;
        private ParkWalk _walk;
        private int _coins;
        // Lo que dice el letrero, para no volver a armar el texto en cada cuadro.
        private (SanctuaryAction action, string name, AnimalNeed need, bool ready) _prompt;

        /// La partida: todos los sistemas y lo que hace el jugador.
        public SanctuarySession Session { get; private set; }
        /// La salida al bosque y la caja de transporte.
        public ForestGate Gate => _gate;
        /// Por dónde se camina: lo construido y lo del patio no se atraviesan.
        public ParkWalk Walk => _walk;
        public InputActionAsset Controls => _controls;
        /// Los objetos del catálogo como datos: categoría, nivel y si se pintan por casilla.
        public ItemCatalog Catalog => _content.Catalog;
        /// La música de Boot o la de la escena de prueba; null si se abrió Santuario directo en el Editor.
        public GameMusic Music => GameRoot.Instance != null ? GameRoot.Instance.Music : _music;
        /// Lo último que pasó al interactuar (texto de depuración).
        public string LastCare { get; private set; } = "";
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// Multiplica el paso del reloj; solo lo cambia el panel de depuración (1 = un día en 15 minutos).
        public float TimeScale { get; set; } = 1f;
#else
        private const float TimeScale = 1f;
#endif

        private void Awake()
        {
            if (_controls == null || _player == null || _animals == null || _bed == null || _berryBush == null || _ground == null || _objects == null || _visitors == null
                || _hud == null || _summary == null || _dayLight == null || _gate == null || _inspector == null || _rosa == null || _yard == null || _oldGate == null || _ambience == null)
                throw new System.InvalidOperationException("Faltan referencias: vuelve a armar la escena con Rescue Ranch > Armar escenas del juego");
            var root = GameRoot.Instance;
            Session = root != null && root.Session != null ? root.Session : NewSession();
            // En el juego el que escucha está en GameRoot, para que la música no se corte al cambiar de escena.
            if (root == null) gameObject.AddComponent<AudioListener>();
            _dayLight.Clock = Session.Clock;
            _walk = new ParkWalk(Session.Grid);
            _yard.BasesChanged += _walk.SetObstacles;
            _player.GetComponent<PlayerMover>().Limit = (from, to) => _walk.Slide(from, to, Session.Clock.Season == Core.Season.Winter);
            if (root != null && root.ReturnedFromField) _player.position = _gate.ArrivalPoint;
            _ground.Bind(Session);
            _objects.Bind(Session, _player);
            _animals.Bind(Session);
            _visitors.Bind(Session);
            _yard.Bind(Session);
            _ambience.Bind(Session.Clock, (x, y) => Session.Grid.IsInside(x, y) && Session.Grid.GetCell(x, y).Content == CellContent.Water);
            _player.GetComponent<SnowTrail>().IsSnow = IsSnow;
            _interact = _controls.FindAction("Jugador/Interactuar", true);
            _pause = _controls.FindAction("Jugador/Pausa", true);
        }

        /// Si la ficha de un animal está abierta: nadie habla encima.
        public bool IsCardOpen => _inspector.IsOpen;

        // Los caminos se barren y en el hielo no quedan huellas.
        private bool IsSnow(Vector2 point)
        {
            var cell = Core.Cells.At(point);
            if (Session.Clock.Season != Core.Season.Winter || ParkGroundView.IsPath(Session.Grid, cell.x, cell.y)) return false;
            return !Session.Grid.IsInside(cell.x, cell.y) || Session.Grid.GetCell(cell.x, cell.y).Content != CellContent.Water;
        }

        private SanctuarySession NewSession()
        {
            var content = _content.Build();
            return _source != null ? _source.Create(content) : SanctuarySession.NewGame(content, new NewGameOptions());
        }

        // La UI se conecta en Start: los UIDocument arman su árbol en su OnEnable, después del Awake de este controlador.
        private void Start()
        {
            _hud.Bind(Session);
            _hud.MenuRequested += BackToMenu;
            _summary.Closed += Session.CloseSummary;
            if (Music != null) Music.Enter(Session, Audio.MusicPlace.Park);
        }

        private void OnEnable()
        {
            _controls.FindActionMap("Jugador", true).Enable();
            _coins = Session.Wallet.Coins;
            Session.Wallet.CoinsChanged += OnCoinsChanged;
            if (GameRoot.Instance != null) GameRoot.Instance.Leaving += _ambience.Leave;
        }

        private void OnDisable()
        {
            _controls.Disable();
            Session.Wallet.CoinsChanged -= OnCoinsChanged;
            if (GameRoot.Instance != null) GameRoot.Instance.Leaving -= _ambience.Leave;
        }

        private void Update()
        {
            // Mientras alguien habla o se lee una ficha, el día espera.
            if (_gate.IsTalking || _inspector.IsOpen) return;
            Session.Tick(Time.deltaTime * TimeScale);
            var action = Nearby(out var animal, out var enclosureId);
            if (CanWalk && _inspector.TryOpen(animal)) return;
            if (_interact.WasPressedThisFrame()) Interact(action, animal, enclosureId);
            ShowPrompt(action, animal, enclosureId);
            // Escape o Start: la acción Pausa es del mapa Jugador, que se apaga en el modo edición (ahí Escape sale de editar).
            if (_pause.WasPressedThisFrame()) BackToMenu();
            // El recuento se abre al despertar y se cierra con su botón o con E.
            if (!_hud.IsBound || Session.SummaryOpen == _summary.IsOpen) return;
            if (Session.SummaryOpen) _summary.Show(SummaryModel.From(Session.LastDay, Session));
            else _summary.Hide();
            _hud.SetVisible(!Session.SummaryOpen);
        }

        /// Un aviso arriba por unos segundos.
        public void ShowNotice(string text) => _hud.ShowNotice(text);

        /// Muestra u oculta el HUD de a pie (el modo edición tiene su propio panel).
        public void SetHudVisible(bool visible)
        {
            if (_hud.IsBound) _hud.SetVisible(visible);
        }

        // Suena la moneda cuando entra plata (no cuando se gasta, ni la que vuelve al quitar algo en el modo edición: eso ya suena).
        private void OnCoinsChanged(int coins)
        {
            if (coins > _coins && !Session.Clock.IsPaused) Play(Audio.Sfx.Coin);
            _coins = coins;
        }

        /// Cuida al animal y muestra su reacción: comida da un corazón, juego una nota y agua una gota. Al enfermo lo lleva a la clínica.
        public CareKind CareFor(AnimalState animal)
        {
            var kind = Session.Care.Give(animal, _careAmount);
            var view = _animals.ViewOf(animal);
            if (kind == CareKind.NeedsClinic && Session.Care.ToClinic(animal)) _hud.ShowNotice(Texts.Get("aviso_clinica"));
            else if (view != null && kind == CareKind.Food) view.React("corazon", true);
            else if (view != null && kind == CareKind.Play) view.React("nota", false);
            else if (view != null && kind == CareKind.Water) view.React("gota", false);
            else if (kind == CareKind.Clean) Play(Audio.Sfx.Pop);
            LastCare = $"{animal.name}: {kind}";
            return kind;
        }

        /// Duerme hasta la mañana desde las 20:00 (decisiones.md, 17); antes, la cama se niega.
        public SleepResult Sleep()
        {
            var result = Session.TrySleep();
            if (result == SleepResult.TooEarly)
            {
                _hud.ShowTooEarly();
                Play(Audio.Sfx.Error);
            }

            if (result == SleepResult.Slept && GameRoot.Instance != null && !GameRoot.Instance.Save()) _hud.ShowNotice(Texts.Get("aviso_no_guardo"));
            LastCare = $"Cama: {result}";
            return result;
        }

        /// Guarda y vuelve al menú; si no se pudo guardar, avisa y se queda. Sin Boot (escena de prueba) no hace nada.
        public void BackToMenu()
        {
            if (GameRoot.Instance != null && !Session.SummaryOpen && !GameRoot.Instance.BackToMenu()) _hud.ShowNotice(Texts.Get("aviso_no_guardo"));
        }

        /// El recién llegado saluda desde su recinto: un corazón y su voz.
        public void Greet(AnimalState animal)
        {
            var view = _animals.ViewOf(animal);
            if (view != null) view.React("corazon", false);
        }

        private void Play(Audio.Sfx sound)
        {
            if (_sounds != null) _sounds.Play(sound);
        }

        // Suena si resultó o si no había nada.
        private bool Answer(bool worked)
        {
            Play(worked ? Audio.Sfx.Pop : Audio.Sfx.Error);
            return worked;
        }

        private void PickUpLitter()
        {
            if (Session.Litter.Nearest(_player.position, out _) is not { } cell || !Session.Litter.PickUp(cell)) return;
            Play(Audio.Sfx.Pop);
            LastCare = $"Basura: quedan {Session.Litter.Count}";
        }

        // En el modo edición y con el recuento abierto no se camina: ahí no se toca a los animales.
        private bool CanWalk => !Session.SummaryOpen && !Session.Clock.IsPaused;

        // Lo que haría el botón de interactuar donde está el jugador.
        private SanctuaryAction Nearby(out AnimalState animal, out int enclosureId)
        {
            Vector2 player = _player.position;
            animal = _animals.Nearest(player, _interactDistance, true);
            enclosureId = Session.Grid.EnclosureAt(player);
            Session.Litter.Nearest(player, out var litter);
            return SanctuaryActions.Choose(_interactDistance, new Surroundings
            {
                Bed = Vector2.Distance(player, _bed.position),
                Bush = Vector2.Distance(player, _berryBush.position),
                Animal = animal != null ? 0f : float.PositiveInfinity,
                AnimalNeeds = animal != null && Session.Care.NeedOf(animal) != AnimalNeed.None,
                Litter = litter,
                EnclosureId = enclosureId,
                Box = _gate.DistanceToBox(player),
                Sign = _gate.DistanceToSign(player),
                Rosa = _rosa.DistanceTo(player),
                OldGate = Vector2.Distance(player, _oldGate.position)
            });
        }

        private void ShowPrompt(SanctuaryAction action, AnimalState animal, int enclosureId)
        {
            if (!_hud.IsBound) return;
            var name = action == SanctuaryAction.Care ? animal.name : action == SanctuaryAction.Box ? Session.Rescues.Boxed.name : null;
            var need = action == SanctuaryAction.Care ? Session.Care.NeedOf(animal) : AnimalNeed.None;
            var ready = action == SanctuaryAction.Sleep ? Session.CanSleepNow
                : action == SanctuaryAction.Gather ? Session.Forage.Forest.Available(Inventory.Forage.Berry) > 0
                : action != SanctuaryAction.Shovel || Session.Cleaning.PoopsIn(enclosureId) > 0;
            if (_prompt == (action, name, need, ready)) return;
            _prompt = (action, name, need, ready);
            var key = SanctuaryActions.PromptKey(action, need, ready);
            _hud.SetPrompt(key ?? "", name);
        }

        private void Interact(SanctuaryAction action, AnimalState animal, int enclosureId)
        {
            if (Session.SummaryOpen)
            {
                Session.CloseSummary();
                return;
            }

            switch (action)
            {
                case SanctuaryAction.Sleep: Sleep(); break;
                case SanctuaryAction.Gather:
                    LastCare = Answer(Session.Forage.Forest.Gather(Inventory.Forage.Berry, Session.Forage.Backpack)) ? "Baya" : "No quedan bayas hasta mañana";
                    break;
                case SanctuaryAction.Care: CareFor(animal); break;
                case SanctuaryAction.Shovel: LastCare = Answer(Session.Cleaning.Shovel(enclosureId)) ? "Pala" : "No hay nada que limpiar"; break;
                case SanctuaryAction.Litter: PickUpLitter(); break;
                case SanctuaryAction.Box: _gate.House(); break;
                case SanctuaryAction.Forest:
                    Play(Audio.Sfx.Click);
                    _gate.Leave();
                    break;
                case SanctuaryAction.Rosa: _rosa.Talk(); break;
                case SanctuaryAction.OldGate: ShowNotice(Texts.Get("reja_vieja")); break;
            }
        }
    }
}
