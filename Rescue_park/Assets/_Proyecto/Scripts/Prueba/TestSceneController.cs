using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Game;
using RescueRanch.Inventory;
using RescueRanch.Missions;
using RescueRanch.Neighbors;
using RescueRanch.Sanctuary;
using RescueRanch.UI;
using RescueRanch.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRanch.Playtest
{
    /// Conecta la partida (SanctuarySession) con la escena: avanza el reloj, el cuidado de los animales, la cama y la UI. En la
    /// escena Santuario la partida viene de GameRoot; en las escenas de prueba, o al abrir Santuario sin pasar por Boot, arma
    /// una: el parque de muestra o el día 1. Lo arman Rescue Ranch > Armar escena de prueba y Armar escenas del juego.
    [DefaultExecutionOrder(-100)]
    public class TestSceneController : MonoBehaviour
    {
        [SerializeField] private InputActionAsset _controls;
        [SerializeField] private GameContentAssets _content;
        [SerializeField] private Transform _player;
        [SerializeField] private Transform _bed;
        [Tooltip("Arbusto de bayas: con E se recoge una del bosque (los mapas de afuera llegan con el arte)")]
        [SerializeField] private Transform _berryBush;
        [SerializeField] private ParkGroundView _ground;
        [SerializeField] private ParkObjectsView _objects;
        [SerializeField] private AnimalsView _animals;
        [SerializeField] private VisitorCrowdView _visitors;
        [SerializeField] private HudView _hud;
        [SerializeField] private SummaryView _summary;
        [SerializeField] private DayLightView _dayLight;
        [SerializeField] private ForestGate _gate;
        [SerializeField] private RescueRanch.Audio.SoundPlayer _sounds;
        [Tooltip("Solo en la escena de prueba; en el juego la música viene de Boot")]
        [SerializeField] private GameMusic _music;
        [Tooltip("Empieza en el parque de muestra (SampleParkData) en vez del día 1")]
        [SerializeField] private bool _samplePark;
        [Tooltip("A balancear: cuánto sube una barra con cada interacción")]
        [SerializeField] private float _careAmount = 40f;
        [SerializeField] private float _interactDistance = 1.5f;

        private InputAction _interact;
        private InputAction _pause;
        private int _coins;

        /// La salida al bosque y la caja de transporte.
        public ForestGate Gate => _gate;
        /// La partida: todos los sistemas y lo que hace el jugador.
        public SanctuarySession Session { get; private set; }
        public InputActionAsset Controls => _controls;
        public EconomySettings EconomySettings => _content.Economy;
        public ParkGrid Grid => Session.Grid;
        public Wallet Wallet => Session.Wallet;
        public GameClock Clock => Session.Clock;
        public ParkEditor Editor => Session.Editor;
        public CleaningSystem Cleaning => Session.Cleaning;
        public AnimalSettings Settings => _content.Animals;
        public LevelProgress Level => Session.Level;
        /// La mochila y lo que hay para recolectar en el bosque y la selva.
        public ForageSystem Forage => Session.Forage;
        /// Las misiones de historia; la 1 ya está hecha (Copito llegó con ella).
        public MissionSystem Missions => Session.Missions;
        /// Rosa, Ana y Tito; la amistad todavía no se juega en la escena.
        public NeighborSystem Neighbors => Session.Neighbors;
        /// Los regalos de amistad sin colocar; llegan con el cuarto corazón.
        public GiftInventory Gifts => Session.Gifts;
        public DayCycle Days => Session.Days;
        /// La música de Boot o la de la escena de prueba; null si se abrió Santuario directo en el Editor.
        public GameMusic Music => GameRoot.Instance != null ? GameRoot.Instance.Music : _music;
        /// El recuento del último día cerrado; null hasta la primera medianoche.
        public DaySummary LastDay => Session.LastDay;
        /// Atractivo del parque, recalculado cada hora y cuando cambia el parque.
        public float Attractiveness => Today.Attractiveness;
        /// Lo que se espera de hoy con el parque de ahora: atractivo, visitantes (fijos desde que abre) y satisfacción.
        public DaySummary Today => Session.Today;
        /// Los visitantes caminando por el parque.
        public VisitorCrowd Crowd => Session.Crowd;
        /// Copito, el primero en llegar; null mientras espera en el bosque.
        public AnimalState Rabbit => Session.Animals.Count > 0 ? Session.Animals[0] : null;
        /// Id del recinto del conejo.
        public int RabbitEnclosureId => Rabbit.enclosureId;
        /// Los objetos del catálogo como datos: categoría, nivel y si se pintan por casilla.
        public ItemCatalog Catalog => _content.Catalog;
        /// Si es el parque de muestra y no una partida de verdad.
        public bool IsSamplePark => _samplePark;
        /// Lo último que pasó al interactuar (texto de depuración).
        public string LastCare { get; private set; } = "";
        /// Si se ve el panel del recuento (al despertar, hasta interactuar de nuevo). Con el panel abierto el reloj se detiene.
        public bool SummaryOpen => Session.SummaryOpen;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// Multiplica el paso del reloj; solo lo cambia el panel de depuración (1 = un día en 15 minutos).
        public float TimeScale { get; set; } = 1f;
#else
        private const float TimeScale = 1f;
#endif

        private void Awake()
        {
            if (_controls == null || _player == null || _animals == null || _bed == null || _berryBush == null || _ground == null || _objects == null || _visitors == null
                || _hud == null || _summary == null || _dayLight == null || _gate == null)
                throw new System.InvalidOperationException("Faltan referencias: vuelve a armar la escena con Rescue Ranch > Armar escena de prueba");
            var root = GameRoot.Instance;
            Session = root != null && root.Session != null ? root.Session : NewSession();
            // En el juego el que escucha está en GameRoot, para que la música no se corte al cambiar de escena.
            if (root == null) gameObject.AddComponent<AudioListener>();
            _dayLight.Clock = Session.Clock;
            _player.GetComponent<PlayerMover>().Limit = InsideTheOpenLand;
            if (root != null && root.ReturnedFromField) _player.position = _gate.ArrivalPoint;
            _ground.Bind(Session);
            _objects.Bind(Session);
            _animals.Bind(Session);
            _visitors.Bind(Session.Crowd);
            _interact = _controls.FindAction("Jugador/Interactuar", true);
            _pause = _controls.FindAction("Jugador/Pausa", true);
        }

        private SanctuarySession NewSession()
        {
            var content = _content.Build();
            return _samplePark ? SanctuarySession.Load(content, SampleParkData.Build(content)) : SanctuarySession.NewGame(content, new NewGameOptions());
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
            _coins = Wallet.Coins;
            Wallet.CoinsChanged += OnCoinsChanged;
        }

        private void OnDisable()
        {
            _controls.Disable();
            Wallet.CoinsChanged -= OnCoinsChanged;
        }

        private void Update()
        {
            // Mientras alguien habla, el día espera.
            if (_gate.IsTalking) return;
            Session.Tick(Time.deltaTime * TimeScale);
            if (_interact.WasPressedThisFrame()) Interact();
            // Escape o Start: la acción Pausa es del mapa Jugador, que se apaga en el modo edición (ahí Escape sale de editar).
            if (_pause.WasPressedThisFrame()) BackToMenu();
            // El recuento se abre al despertar y se cierra con su botón o con E.
            if (_hud.IsBound && Session.SummaryOpen != _summary.IsOpen)
            {
                if (Session.SummaryOpen) _summary.Show(SummaryModel.From(Session.LastDay, Session));
                else _summary.Hide();
                _hud.SetVisible(!Session.SummaryOpen);
            }
        }

        private Vector2 InsideTheOpenLand(Vector2 from, Vector2 to) =>
            new Vector2(Mathf.Clamp(to.x, 0.5f, Grid.OpenWidth - 0.5f), Mathf.Clamp(to.y, 0.5f, Grid.OpenHeight - 0.5f));

        /// Un aviso arriba por unos segundos.
        public void ShowNotice(string text) => _hud.ShowNotice(text);

        /// El objeto del catálogo con ese id; falla si no existe.
        public ItemDefinition FindItem(string id) => Session.Content.Item(id);

        /// El centro de la casilla en coordenadas del mundo (1 casilla = 1 unidad = 16 px).
        public static Vector3 CellCenter(int x, int y) => new Vector3(x + 0.5f, y + 0.5f, 0f);

        /// La casilla que contiene ese punto del mundo.
        public static Vector2Int CellAt(Vector3 world) => new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));

        public float RabbitHappiness => Session.Happiness(Rabbit);

        public Mood RabbitMood => Session.MoodOf(Rabbit);

        /// Muestra u oculta el HUD de a pie (el modo edición tiene su propio panel).
        public void SetHudVisible(bool visible)
        {
            if (_hud.IsBound) _hud.SetVisible(visible);
        }

        // Suena la moneda cuando entra plata (no cuando se gasta).
        private void OnCoinsChanged(int coins)
        {
            if (coins > _coins && _sounds != null) _sounds.Play(RescueRanch.Audio.Sfx.Coin);
            _coins = coins;
        }

        /// Cuida a Copito (ver CareFor).
        public CareKind CareForRabbit() => CareFor(Rabbit);

        /// Cuida al animal y muestra su reacción: comida da un corazón, juego una nota y agua una gota. Al enfermo lo lleva a la clínica.
        public CareKind CareFor(AnimalState animal)
        {
            var kind = Session.Care(animal, _careAmount);
            var view = _animals.ViewOf(animal);
            if (kind == CareKind.NeedsClinic && Session.SendToClinic(animal)) _hud.ShowNotice(Texts.Get("aviso_clinica"));
            else if (view != null && kind == CareKind.Food) view.React("corazon", true);
            else if (view != null && kind == CareKind.Play) view.React("nota", false);
            else if (view != null && kind == CareKind.Water) view.React("gota", false);
            LastCare = $"{animal.name}: {kind}";
            return kind;
        }

        /// Duerme hasta la mañana desde las 20:00 (decisiones.md, 17); antes, la cama se niega.
        public SleepResult Sleep()
        {
            var result = Session.TrySleep();
            if (result == SleepResult.TooEarly) _hud.ShowTooEarly();
            if (result == SleepResult.Slept && GameRoot.Instance != null && !GameRoot.Instance.Save()) _hud.ShowNotice(Texts.Get("aviso_no_guardo"));
            LastCare = $"Cama: {result}";
            return result;
        }

        /// Guarda y vuelve al menú; si no se pudo guardar, avisa y se queda. Sin Boot (escena de prueba) no hace nada.
        public void BackToMenu()
        {
            if (GameRoot.Instance != null && !Session.SummaryOpen && !GameRoot.Instance.BackToMenu()) _hud.ShowNotice(Texts.Get("aviso_no_guardo"));
        }

        // Con el panel abierto, cierra el panel. Junto a la cama: duerme. Junto a un animal: llena su barra más baja
        // (comida, agua o juego) o lo lleva a la clínica. Dentro del recinto, lejos de ellos: la pala.
        private void Interact()
        {
            if (SummaryOpen)
            {
                Session.CloseSummary();
                return;
            }

            if (Vector2.Distance(_player.position, _bed.position) <= _interactDistance)
            {
                Sleep();
                return;
            }

            if (Vector2.Distance(_player.position, _berryBush.position) <= _interactDistance)
            {
                LastCare = Forage.Forest.Gather(RescueRanch.Inventory.Forage.Berry, Forage.Backpack) ? "Baya" : "No quedan bayas hasta mañana";
                return;
            }

            var animal = _animals.Nearest(_player.position, _interactDistance);
            if (animal != null)
            {
                CareFor(animal);
                return;
            }

            var cell = CellAt(_player.position);
            // La pala limpia el recinto donde está el jugador.
            var enclosureId = Grid.IsInside(cell.x, cell.y) ? Grid.GetCell(cell.x, cell.y).EnclosureId : 0;
            if (enclosureId == 0 && _gate.TryInteract(_player.position, _interactDistance)) return;
            if (enclosureId != 0) LastCare = Cleaning.Shovel(enclosureId) ? "Pala" : "No hay nada que limpiar";
        }
    }
}
