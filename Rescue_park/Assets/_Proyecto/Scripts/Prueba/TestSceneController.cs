using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Sanctuary;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRanch.Playtest
{
    // Escena de prueba: arma los sistemas de C# puro, avanza el reloj y conecta el cuidado del conejo.
    // No es el juego final: sirve para probar a mano lo que ya hay. Lo arma Rescue Ranch > Armar escena de prueba.
    [DefaultExecutionOrder(-100)]
    public class TestSceneController : MonoBehaviour
    {
        public const string RabbitEnclosureItem = "RecintoPequeno";

        [SerializeField] private InputActionAsset _controls;
        [SerializeField] private SpeciesData _rabbitSpecies;
        [SerializeField] private AnimalSettingsAsset _animalSettings;
        // shortcut: copia de catalogo.csv puesta por el armador de la escena; cambiarla por los assets del catálogo (tarea 4).
        [SerializeField, HideInInspector] private string _catalogCsv;
        [SerializeField] private Transform _player;
        [SerializeField] private Transform _rabbit;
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

        public InputActionAsset Controls => _controls;
        public ParkGrid Grid { get; private set; }
        public Wallet Wallet { get; private set; }
        public GameClock Clock { get; private set; }
        public ParkEditor Editor { get; private set; }
        public CleaningSystem Cleaning { get; private set; }
        public AnimalSettings Settings { get; private set; }
        public AnimalState Rabbit { get; private set; }
        public PlacedItem RabbitEnclosure { get; private set; }
        public IReadOnlyList<ItemDefinition> Catalog { get; private set; }
        public string LastCare { get; private set; } = "";

        private void Awake()
        {
            Settings = _animalSettings != null ? _animalSettings.Settings : new AnimalSettings();
            Catalog = CatalogCsv.Parse(_catalogCsv);
            Grid = new ParkGrid(_width, _height);
            Wallet = new Wallet(_startCoins);
            Clock = new GameClock(1, GameClock.SecondsPerHour * 8);
            Editor = new ParkEditor(Grid, Wallet);
            Cleaning = new CleaningSystem(Settings);

            // El recinto del tutorial es un regalo de Rosa: se coloca sin cobrar.
            RabbitEnclosure = Grid.Place(FindItem(RabbitEnclosureItem), _enclosureCell.x, _enclosureCell.y, 0);
            Rabbit = new AnimalState
            {
                id = 1, name = "Copito", speciesId = _rabbitSpecies != null ? _rabbitSpecies.Id : "Conejo", sex = Sex.Male, ageDays = 30f, weightKg = 1.8f,
                personality = Personality.Sociable, favoriteDecoration = FavoriteDecoration.Flowers, enclosureId = RabbitEnclosure.Id,
                food = 60f, water = 60f, fun = 60f
            };
            _rabbit.position = CellCenter(RabbitEnclosure.X + 1, RabbitEnclosure.Y + 1);
            Clock.Advanced += OnAdvanced;

            _interact = _controls.FindAction("Jugador/Interactuar", true);
        }

        private void OnEnable() => _controls.FindActionMap("Jugador", true).Enable();

        private void OnDisable() => _controls.Disable();

        private void OnDestroy()
        {
            if (Clock != null) Clock.Advanced -= OnAdvanced;
        }

        private void Update()
        {
            Clock.Tick(Time.deltaTime * _timeScale);
            if (_interact.WasPressedThisFrame()) Interact();
        }

        public ItemDefinition FindItem(string id) => Catalog.First(i => i.Id == id);

        public static Vector3 CellCenter(int x, int y) => new Vector3(x + 0.5f, y + 0.5f, 0f);

        public Vector2Int CellAt(Vector3 world) => new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));

        public float RabbitHappiness => NeedsRules.Happiness(Rabbit, Cleaning.IsDirty(Rabbit.enclosureId), HasFavoriteDecoration, Settings);

        public Mood RabbitMood => NeedsRules.MoodFor(RabbitHappiness, Rabbit.isSick, Settings);

        private bool HasFavoriteDecoration => NeedsRules.HasFavoriteDecoration(Rabbit, ItemIdsInEnclosure);

        private IEnumerable<string> ItemIdsInEnclosure => Grid.ItemsInEnclosure(Rabbit.enclosureId).Select(p => p.Item.Id);

        private void OnAdvanced(float days)
        {
            var ids = ItemIdsInEnclosure.ToList();
            var context = new NeedsContext { HasCalmingDecoration = ids.Contains("Arbusto") || ids.Contains("RocaDecorativa") };
            var rates = _rabbitSpecies != null ? _rabbitSpecies.Rates : new NeedRates(50f, 60f, 40f);
            AnimalSimulation.Advance(Rabbit, rates, days, context, Settings);
            Cleaning.Advance(new[] { Rabbit }, days);
        }

        // Junto al conejo: llena la barra más baja (comida, agua o juego). Dentro del recinto, lejos de él: la pala.
        private void Interact()
        {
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
