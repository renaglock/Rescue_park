using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Inventory;
using RescueRanch.Missions;
using RescueRanch.Neighbors;
using RescueRanch.Sanctuary;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRanch.Playtest
{
    /// Escena de prueba: arma los sistemas de C# puro, avanza el reloj y conecta el cuidado del conejo.
    // No es el juego final: sirve para probar a mano lo que ya hay. Lo arma Rescue Ranch > Armar escena de prueba.
    [DefaultExecutionOrder(-100)]
    public class TestSceneController : MonoBehaviour
    {
        public const string RabbitEnclosureItem = "RecintoPequeno";
        public const string StarterPathItem = "CaminoDeTierra";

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
        [Tooltip("A balancear: a qué hora despierta el jugador al dormir")]
        [SerializeField] private float _wakeHour = 6f;
        [SerializeField] private int _width = 20;
        [SerializeField] private int _height = 12;
        [SerializeField] private int _startCoins = 600;
        [Tooltip("A balancear: cuánto sube una barra con cada interacción")]
        [SerializeField] private float _careAmount = 40f;
        [Tooltip("Solo para probar: 1 = un día en 15 minutos")]
        [SerializeField] private float _timeScale = 1f;
        [SerializeField] private Vector2Int _enclosureCell = new Vector2Int(2, 4);
        [SerializeField] private float _interactDistance = 1.5f;

        private InputAction _interact;
        private readonly List<string> _enclosureItemIds = new List<string>();
        private bool _rabbitRequirementsMet;
        private readonly List<AnimalState> _animals = new List<AnimalState>();

        public InputActionAsset Controls => _controls;
        public EconomySettings EconomySettings => _economySettings.Settings;
        public ParkGrid Grid { get; private set; }
        public Wallet Wallet { get; private set; }
        public GameClock Clock { get; private set; }
        public ParkEditor Editor { get; private set; }
        public CleaningSystem Cleaning { get; private set; }
        public AnimalSettings Settings { get; private set; }
        public LevelProgress Level { get; private set; }
        /// La mochila y lo que hay para recolectar en el bosque y la selva.
        public ForageSystem Forage { get; private set; }
        /// Las misiones de historia; la 1 ya está hecha (Copito llegó con ella).
        public MissionSystem Missions { get; private set; }
        /// Rosa, Ana y Tito; la amistad todavía no se juega en la escena.
        public NeighborSystem Neighbors { get; private set; }
        /// Los regalos de amistad sin colocar; llegan con el cuarto corazón.
        public GiftInventory Gifts { get; private set; }
        public DayCycle Days { get; private set; }
        /// El recuento del último día cerrado; null hasta la primera medianoche.
        public DaySummary LastDay { get; private set; }
        /// Atractivo del parque, recalculado cada hora y cuando cambia el parque.
        public float Attractiveness => Today.Attractiveness;
        /// Lo que se espera de hoy con el parque de ahora: atractivo, visitantes (fijos desde que abre) y satisfacción.
        public DaySummary Today { get; private set; }
        /// Los visitantes caminando por el parque.
        public VisitorCrowd Crowd { get; private set; }
        public AnimalState Rabbit { get; private set; }
        /// Id del recinto del conejo; se busca en la grilla porque PlacedItem cambia al moverlo.
        public int RabbitEnclosureId { get; private set; }
        public IReadOnlyList<ItemDefinition> Catalog { get; private set; }
        public string LastCare { get; private set; } = "";
        /// Si se ve el panel del recuento (al despertar, hasta interactuar de nuevo). Con el panel abierto el reloj se detiene.
        public bool SummaryOpen { get; private set; }

        private void Awake()
        {
            if (_controls == null || _catalog == null || _rabbitSpecies == null || _animalSettings == null || _economySettings == null || _levels == null
                || _player == null || _rabbit == null || _bed == null || _berryBush == null || _missions == null || _missions.Length == 0
                || _neighbors == null || _neighbors.Length == 0)
                throw new System.InvalidOperationException("Faltan referencias: vuelve a armar la escena con Rescue Ranch > Armar escena de prueba");
            Settings = _animalSettings.Settings;
            Catalog = _catalog.Items.Select(i => i.Definition).ToList();
            Grid = new ParkGrid(_width, _height);
            Wallet = new Wallet(_startCoins);
            Clock = new GameClock(1, GameClock.SecondsPerHour * 8);
            Gifts = new GiftInventory();
            Editor = new ParkEditor(Grid, Wallet, Gifts);
            Cleaning = new CleaningSystem(Settings);

            // El recinto del tutorial y su camino desde la entrada son un regalo de Rosa: se colocan sin cobrar.
            RabbitEnclosureId = Grid.Place(FindItem(RabbitEnclosureItem), _enclosureCell.x, _enclosureCell.y, 0).Id;
            var path = FindItem(StarterPathItem);
            for (var y = Grid.Entrance.y; y <= _enclosureCell.y; y++) Grid.Place(path, Grid.Entrance.x, y, 0);
            for (var x = Grid.Entrance.x + 1; x < _enclosureCell.x; x++) Grid.Place(path, x, _enclosureCell.y, 0);
            Rabbit = new AnimalState
            {
                id = 1,
                name = "Copito",
                speciesId = _rabbitSpecies.Id,
                sex = Sex.Male,
                ageDays = 30f,
                weightKg = 1.8f,
                personality = Personality.Sociable,
                favoriteDecoration = FavoriteDecoration.Flowers,
                enclosureId = RabbitEnclosureId,
                food = 60f,
                water = 60f,
                fun = 60f
            };
            _animals.Add(Rabbit);
            Level = new LevelProgress(_levels);
            // En la escena de prueba solo hay conejos: las crías de Copito también lo son.
            Forage = new ForageSystem(Clock, _economySettings.Settings, new Backpack(), new ForageZone(Zone.Forest), new ForageZone(Zone.Jungle));
            Forage.ReplenishZones();
            Neighbors = new NeighborSystem(_neighbors, _economySettings.Settings);
            Days = new DayCycle(Grid, Wallet, Forage.Backpack, Neighbors, Level, Cleaning, _animals, _ => _rabbitSpecies, Settings, _economySettings.Settings, 1);
            Editor.EnclosureHasAnimals = id => id == Rabbit.enclosureId;
            Crowd = new VisitorCrowd(Grid, _economySettings.Settings);
            Missions = new MissionSystem(_missions);
            Missions.Refresh(Level.Level, 0);
            // El rescate de Copito es la misión 1: sus regalos (recinto, y aquí también el camino) ya están colocados.
            while (Missions.IsOpen(1)) Missions.Advance(1);
            PlaceRabbitInEnclosure();
            OnParkChanged(null);
            if (Clock.Hour >= _economySettings.Settings.openHour && Clock.Hour < _economySettings.Settings.closeHour) OpenToday();

            _interact = _controls.FindAction("Jugador/Interactuar", true);
        }

        private void OnEnable()
        {
            _controls.FindActionMap("Jugador", true).Enable();
            Clock.Advanced += OnAdvanced;
            Clock.HourChanged += OnHourChanged;
            Clock.DayChanged += OnDayChanged;
            Level.LevelChanged += OnLevelChanged;
            Missions.MissionCompleted += OnMissionCompleted;
            Neighbors.GiftArrived += OnGiftArrived;
            Editor.ItemPlaced += OnParkChanged;
            Editor.ItemRemoved += OnParkChanged;
            Editor.ItemMoved += OnItemMoved;
        }

        private void OnDisable()
        {
            _controls.Disable();
            Clock.Advanced -= OnAdvanced;
            Clock.HourChanged -= OnHourChanged;
            Clock.DayChanged -= OnDayChanged;
            Level.LevelChanged -= OnLevelChanged;
            Missions.MissionCompleted -= OnMissionCompleted;
            Neighbors.GiftArrived -= OnGiftArrived;
            Editor.ItemPlaced -= OnParkChanged;
            Editor.ItemRemoved -= OnParkChanged;
            Editor.ItemMoved -= OnItemMoved;
        }

        private void Update()
        {
            Clock.Tick(Time.deltaTime * _timeScale);
            if (_interact.WasPressedThisFrame()) Interact();
        }

        /// El objeto del catálogo con ese id; falla si no existe.
        public ItemDefinition FindItem(string id) => Catalog.First(i => i.Id == id);

        /// El centro de la casilla en coordenadas del mundo (1 casilla = 1 unidad = 16 px).
        public static Vector3 CellCenter(int x, int y) => new Vector3(x + 0.5f, y + 0.5f, 0f);

        /// La casilla que contiene ese punto del mundo.
        public Vector2Int CellAt(Vector3 world) => new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));

        public float RabbitHappiness => NeedsRules.Happiness(Rabbit, Cleaning.IsDirty(Rabbit.enclosureId), HasFavoriteDecoration, Settings);

        public Mood RabbitMood => NeedsRules.MoodFor(RabbitHappiness, Rabbit.isSick, Settings);

        private bool HasFavoriteDecoration => NeedsRules.HasFavoriteDecoration(Rabbit, _enclosureItemIds);

        // Lo de adentro del recinto se recalcula solo cuando cambia el parque, no en cada cuadro.
        private void OnParkChanged(PlacedItem _)
        {
            _enclosureItemIds.Clear();
            var inside = Grid.ItemsInEnclosure(Rabbit.enclosureId).ToList();
            _enclosureItemIds.AddRange(inside.Select(p => p.Item.Id));
            _rabbitRequirementsMet = EnclosureRules.MissingItems(_rabbitSpecies, inside).Count == 0;
            Crowd.ParkChanged();
            UpdateAttractiveness();
        }

        private void OnHourChanged(int hour)
        {
            if (hour == (int)_economySettings.Settings.openHour) OpenToday();
            UpdateAttractiveness();
        }

        // shortcut: en la escena no hay animales de la selva (0); se cuentan cuando lleguen sus rescates.
        private void OnLevelChanged(int level) => Missions.Refresh(level, 0);

        private void OnGiftArrived(Neighbor neighbor, string itemId) => Gifts.Add(itemId);

        private void OnMissionCompleted(MissionData mission) => MissionRewards.Apply(mission, Wallet, Level);

        // Al abrir se fija cuántos vienen hoy y se reparte su llegada.
        private void OpenToday()
        {
            Today = Days.OpenDay(Clock.Day, Clock.Season, 0);
            Crowd.StartDay(Today.Visitors, new System.Random(Clock.Day));
        }

        // A medianoche se cierra el día que terminó (en el juego será al dormir).
        private void OnDayChanged(int day)
        {
            // shortcut: las crías que nazcan entran a la lista, pero solo Copito tiene barras, sprite y cuidado en la escena.
            LastDay = Days.CloseDay(day - 1, GameClock.SeasonOf(day - 1), 0);
            Neighbors.NewDay(Level.Level);
            UpdateAttractiveness();
        }

        // shortcut: la basura no se dibuja ni se recoge todavía (0 en el suelo); DayCycle solo cuenta la que cae.
        private void UpdateAttractiveness() => Today = Days.Preview(Clock.Day, Clock.Season, 0);

        private void OnItemMoved(PlacedItem from, PlacedItem to)
        {
            OnParkChanged(to);
            if (to.Id == Rabbit.enclosureId) PlaceRabbitInEnclosure();
        }

        private void PlaceRabbitInEnclosure()
        {
            var enclosure = Grid.GetPlacement(Rabbit.enclosureId);
            _rabbit.position = CellCenter(enclosure.X + enclosure.Item.Width / 2, enclosure.Y + enclosure.Item.Height / 2);
        }

        private void OnAdvanced(float days)
        {
            var calm = _enclosureItemIds.Contains("Arbusto") || _enclosureItemIds.Contains("RocaDecorativa");
            var context = new NeedsContext { HasCalmingDecoration = calm };
            AnimalSimulation.Advance(Rabbit, _rabbitSpecies, Clock.Season, _rabbitRequirementsMet, days, context, Settings);
            Cleaning.Advance(_animals, days);
            Crowd.Advance((float)(Clock.SecondsIntoDay / GameClock.SecondsPerHour), days * 24f);
        }

        /// Duerme hasta la mañana: el día se cierra al pasar la medianoche (en el juego también se guardará) y, al despertar,
        /// aparece el recuento. Se puede dormir a cualquier hora y no hay castigo por no hacerlo (GDD).
        // shortcut: dormir todavía no guarda la partida (la escena no carga partidas); va con el guardado conectado al juego.
        public void Sleep()
        {
            // En modo edición o con el panel abierto el reloj está detenido: no se duerme.
            if (Clock.IsPaused) return;
            var before = LastDay;
            Clock.Tick(Clock.SecondsUntil(_wakeHour));
            // Entre las 0 y las 6 no se cruza la medianoche: no hay recuento nuevo que mostrar.
            SummaryOpen = LastDay != before;
            Clock.IsPaused = SummaryOpen;
        }

        // Con el panel abierto, cierra el panel. Junto a la cama: duerme. Junto al conejo: llena la barra más baja (comida,
        // agua o juego). Dentro del recinto, lejos de él: la pala.
        private void Interact()
        {
            if (SummaryOpen)
            {
                SummaryOpen = false;
                Clock.IsPaused = false;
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

            if (Vector2.Distance(_player.position, _rabbit.position) <= _interactDistance)
            {
                if (Rabbit.isSick) { LastCare = "Está enfermo: necesita la clínica"; return; }
                if (Rabbit.food <= Rabbit.water && Rabbit.food <= Rabbit.fun) { NeedsRules.Feed(Rabbit, _careAmount); LastCare = "Comida"; }
                else if (Rabbit.water <= Rabbit.fun) { NeedsRules.GiveWater(Rabbit, _careAmount); LastCare = "Agua"; }
                else { NeedsRules.Play(Rabbit, _careAmount, Settings); LastCare = "Juego"; }
                return;
            }

            var cell = CellAt(_player.position);
            if (Grid.IsInside(cell.x, cell.y) && Grid.GetCell(cell.x, cell.y).EnclosureId == Rabbit.enclosureId)
                LastCare = Cleaning.Shovel(Rabbit.enclosureId) ? "Pala" : "No hay nada que limpiar";
        }
    }
}
