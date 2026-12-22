using System.Collections.Generic;
using System.Linq;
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
    /// Conecta la partida (SanctuarySession) con la escena: avanza el reloj, el cuidado de Copito, la cama y la UI. En la
    /// escena Santuario la partida viene de GameRoot; en la escena de prueba, o al abrir Santuario sin pasar por Boot, arma
    /// una nueva. Lo arman Rescue Ranch > Armar escena de prueba y Armar escenas del juego.
    // shortcut: solo el primer animal (Copito) tiene su vista en la escena; las vistas de los demás llegan con los rescates.
    [DefaultExecutionOrder(-100)]
    public class TestSceneController : MonoBehaviour
    {
        [SerializeField] private InputActionAsset _controls;
        [SerializeField] private SpeciesData _rabbitSpecies;
        [SerializeField] private AnimalSettingsAsset _animalSettings;
        [SerializeField] private EconomySettingsAsset _economySettings;
        [SerializeField] private LevelTable _levels;
        [SerializeField] private ItemCatalog _catalog;
        [SerializeField] private Transform _player;
        [SerializeField] private Transform _rabbit;
        [SerializeField] private Transform _bed;
        [Tooltip("Arbusto de bayas: con E se recoge una del bosque (los mapas de afuera llegan con el arte)")]
        [SerializeField] private Transform _berryBush;
        [SerializeField] private MissionData[] _missions;
        [SerializeField] private NeighborData[] _neighbors;
        [SerializeField] private ParkGroundView _ground;
        [SerializeField] private ParkObjectsView _objects;
        [SerializeField] private VisitorCrowdView _visitors;
        [SerializeField] private HudView _hud;
        [SerializeField] private SummaryView _summary;
        [SerializeField] private RescueRanch.Audio.SoundPlayer _sounds;
        [Tooltip("Solo en la escena de prueba; en el juego la música viene de Boot")]
        [SerializeField] private GameMusic _music;
        [SerializeField] private int _width = 20;
        [SerializeField] private int _height = 12;
        [SerializeField] private int _startCoins = 600;
        [Tooltip("A balancear: cuánto sube una barra con cada interacción")]
        [SerializeField] private float _careAmount = 40f;
        [SerializeField] private Vector2Int _enclosureCell = new Vector2Int(2, 4);
        [SerializeField] private float _interactDistance = 1.5f;

        private InputAction _interact;
        private InputAction _pause;
        private AnimalView _rabbitView;
        private int _coins;

        /// La partida: todos los sistemas y lo que hace el jugador.
        public SanctuarySession Session { get; private set; }
        public InputActionAsset Controls => _controls;
        public EconomySettings EconomySettings => _economySettings.Settings;
        public ParkGrid Grid => Session.Grid;
        public Wallet Wallet => Session.Wallet;
        public GameClock Clock => Session.Clock;
        public ParkEditor Editor => Session.Editor;
        public CleaningSystem Cleaning => Session.Cleaning;
        public AnimalSettings Settings => _animalSettings.Settings;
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
        public AnimalState Rabbit { get; private set; }
        /// Id del recinto del conejo.
        public int RabbitEnclosureId => Rabbit.enclosureId;
        public IReadOnlyList<ItemDefinition> Catalog { get; private set; }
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
            if (_controls == null || _catalog == null || _rabbitSpecies == null || _animalSettings == null || _economySettings == null || _levels == null
                || _player == null || _rabbit == null || _bed == null || _berryBush == null || _missions == null || _missions.Length == 0
                || _neighbors == null || _neighbors.Length == 0 || _ground == null || _objects == null || _visitors == null
                || _hud == null || _summary == null)
                throw new System.InvalidOperationException("Faltan referencias: vuelve a armar la escena con Rescue Ranch > Armar escena de prueba");
            Catalog = _catalog.Items.Select(i => i.Definition).ToList();
            // En la escena de prueba solo hay conejos: las crías de Copito también lo son.
            var content = new GameContent(Catalog, new[] { _rabbitSpecies }, _animalSettings.Settings, _economySettings.Settings, _levels, _missions,
                _neighbors);
            var root = GameRoot.Instance;
            Session = root != null && root.Session != null ? root.Session : SanctuarySession.NewGame(content, new NewGameOptions
            {
                StartCoins = _startCoins,
                GridWidth = _width,
                GridHeight = _height,
                EnclosureCell = _enclosureCell,
                FirstAnimalSpecies = _rabbitSpecies.Id
            });
            // En el juego el que escucha está en GameRoot, para que la música no se corte al cambiar de escena.
            if (root == null) gameObject.AddComponent<AudioListener>();
            Rabbit = Session.Animals.Count > 0 ? Session.Animals[0] : null;
            _rabbitView = _rabbit.GetComponent<AnimalView>();
            _ground.Bind(Session);
            _objects.Bind(Session);
            _visitors.Bind(Session.Crowd);
            _interact = _controls.FindAction("Jugador/Interactuar", true);
            _pause = _controls.FindAction("Jugador/Pausa", true);
        }

        // La UI se conecta en Start: los UIDocument arman su árbol en su OnEnable, después del Awake de este controlador.
        private void Start()
        {
            _hud.Bind(Session);
            _hud.MenuRequested += BackToMenu;
            _summary.Closed += Session.CloseSummary;
            if (Music != null) Music.Enter(Session, Audio.MusicPlace.Park);
            PlaceRabbitInEnclosure();
        }

        private void OnEnable()
        {
            _controls.FindActionMap("Jugador", true).Enable();
            Editor.ItemMoved += OnItemMoved;
            _coins = Wallet.Coins;
            Wallet.CoinsChanged += OnCoinsChanged;
        }

        private void OnDisable()
        {
            _controls.Disable();
            Editor.ItemMoved -= OnItemMoved;
            Wallet.CoinsChanged -= OnCoinsChanged;
        }

        private void Update()
        {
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

        /// El objeto del catálogo con ese id; falla si no existe.
        public ItemDefinition FindItem(string id) => Session.Content.Item(id);

        /// El centro de la casilla en coordenadas del mundo (1 casilla = 1 unidad = 16 px).
        public static Vector3 CellCenter(int x, int y) => new Vector3(x + 0.5f, y + 0.5f, 0f);

        /// La casilla que contiene ese punto del mundo.
        public static Vector2Int CellAt(Vector3 world) => new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));

        public float RabbitHappiness => Session.Happiness(Rabbit);

        public Mood RabbitMood => Session.MoodOf(Rabbit);

        private void OnItemMoved(PlacedItem from, PlacedItem to)
        {
            if (Rabbit != null && to.Id == Rabbit.enclosureId) PlaceRabbitInEnclosure();
        }

        private void PlaceRabbitInEnclosure()
        {
            var enclosure = Rabbit == null ? null : Grid.GetPlacement(Rabbit.enclosureId);
            // Sin recinto (una partida reparada lo deja en la caja de transporte), Copito no se dibuja.
            _rabbit.gameObject.SetActive(enclosure != null);
            if (enclosure == null) return;
            _rabbitView.SetHome(new Rect(enclosure.X, enclosure.Y, enclosure.Item.Width, enclosure.Item.Height));
        }

        // Suena la moneda cuando entra plata (no cuando se gasta).
        private void OnCoinsChanged(int coins)
        {
            if (coins > _coins && _sounds != null) _sounds.Play(RescueRanch.Audio.Sfx.Coin);
            _coins = coins;
        }

        /// Cuida a Copito y muestra su reacción: comida da un corazón, juego una nota y agua una gota.
        public CareKind CareForRabbit()
        {
            var kind = Session.Care(Rabbit, _careAmount);
            if (kind == CareKind.Food) _rabbitView.React("corazon", true);
            else if (kind == CareKind.Play) _rabbitView.React("nota", false);
            else if (kind == CareKind.Water) _rabbitView.React("gota", false);
            LastCare = kind.ToString();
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

        // Con el panel abierto, cierra el panel. Junto a la cama: duerme. Junto al conejo: llena la barra más baja (comida,
        // agua o juego). Dentro del recinto, lejos de él: la pala.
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

            if (_rabbit.gameObject.activeSelf && Vector2.Distance(_player.position, _rabbit.position) <= _interactDistance)
            {
                CareForRabbit();
                return;
            }

            var cell = CellAt(_player.position);
            // La pala limpia el recinto donde está el jugador.
            var enclosureId = Grid.IsInside(cell.x, cell.y) ? Grid.GetCell(cell.x, cell.y).EnclosureId : 0;
            if (enclosureId != 0) LastCare = Cleaning.Shovel(enclosureId) ? "Pala" : "No hay nada que limpiar";
        }
    }
}
