using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Inventory;
using RescueRanch.Missions;
using RescueRanch.Neighbors;
using RescueRanch.Saving;
using RescueRanch.Sanctuary;

namespace RescueRanch.Game
{
    /// Una partida en el santuario: arma los sistemas (nuevos o desde el guardado), los conecta por sus eventos y ofrece lo
    /// que hace el jugador (cuidar, palear, recolectar, dormir). C# puro: las escenas solo la conectan.
    public sealed class SanctuarySession
    {
        // shortcut: los objetos que calman a los tímidos van por id; pasan a un dato del catálogo cuando haya más que estos dos.
        private static readonly string[] CalmingItems = { "Arbusto", "RocaDecorativa" };
        // La semilla de los días; la partida no guarda una propia todavía.
        private const int DaySeed = 1;

        private readonly List<AnimalState> _animals;
        // Lo que hay dentro de cada recinto, si calma a los tímidos y si cumple lo que exige cada especie. Se recalcula solo
        // cuando cambia el parque: OnAdvanced corre en cada cuadro y con 100 animales no puede asignar memoria.
        private readonly Dictionary<int, List<PlacedItem>> _inside = new Dictionary<int, List<PlacedItem>>();
        private readonly Dictionary<int, bool> _calm = new Dictionary<int, bool>();
        private readonly Dictionary<(int enclosureId, string speciesId), bool> _requirementsMet = new Dictionary<(int, string), bool>();

        private SanctuarySession(GameContent content, LoadedGame loaded, bool newGame)
        {
            Content = content;
            Repairs = loaded.Repairs;
            Grid = loaded.Grid;
            Wallet = loaded.Wallet;
            Clock = loaded.Clock;
            Cleaning = loaded.Cleaning;
            Level = loaded.Progress;
            Gifts = loaded.Gifts;
            _animals = loaded.Animals;
            DropLostSpecies(content, _animals, loaded.Repairs);

            Editor = new ParkEditor(Grid, Wallet, Gifts) { EnclosureHasAnimals = id => _animals.Any(a => a.enclosureId == id) };
            Forage = new ForageSystem(Clock, content.Economy, loaded.Backpack, loaded.Forest, loaded.Jungle);
            Missions = new MissionSystem(content.Missions);
            Neighbors = new NeighborSystem(content.Neighbors, content.Economy);
            Employees = new EmployeeSystem(content.Economy);
            LoadProgress(loaded);
            Days = new DayCycle(Grid, Wallet, Forage.Backpack, Neighbors, Level, Cleaning, _animals, content.Species, content.Animals, content.Economy, DaySeed);
            Crowd = new VisitorCrowd(Grid, content.Economy);
            Missions.Refresh(Level.Level, 0);
            if (newGame)
            {
                Forage.ReplenishZones();
                // El rescate de Copito es la misión 1: sus regalos ya están colocados, así que se cierra sin volver a pagarlos.
                while (Missions.IsOpen(1)) Missions.Advance(1);
            }

            ConnectSystems();
            OnParkChanged(null);
            if (loaded.OpenedDay == Clock.Day || IsOpenHour(Clock.Hour)) OpenToday(loaded.OpenedDay == Clock.Day ? loaded.OpenedVisitors : (int?)null);
        }

        // Una especie que ya no existe (datos cambiados o partida editada a mano) no se puede simular: el animal se descarta.
        private static void DropLostSpecies(GameContent content, List<AnimalState> animals, List<string> repairs)
        {
            foreach (var lost in animals.Where(a => !content.HasSpecies(a.speciesId)).ToList())
            {
                animals.Remove(lost);
                repairs.Add($"{lost.name} (#{lost.id}): la especie {lost.speciesId} no existe, se descarta");
            }
        }

        private void LoadProgress(LoadedGame loaded)
        {
            if (Missions.Load(loaded.Missions) > 0) loaded.Repairs.Add("Misiones: se descartaron datos inválidos");
            if (Neighbors.Load(loaded.Neighbors) > 0) loaded.Repairs.Add("Vecinos: se descartaron datos inválidos");
            if (Employees.Load(loaded.Employees) > 0) loaded.Repairs.Add("Empleados: se descartaron datos inválidos");
        }

        // Los sistemas no se llaman entre sí: la partida escucha sus eventos y los conecta. Vive lo mismo que ellos, así que
        // nunca se desuscribe.
        private void ConnectSystems()
        {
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

        /// Se cerró un día (a medianoche, durmiendo o despierto): el recuento.
        public event Action<DaySummary> DayClosed;
        /// Llegó la hora de dormir (decisiones.md, 17): el HUD muestra el aviso.
        public event Action SleepTimeArrived;
        /// El cuidador durmió hasta la mañana; quien escucha guarda la partida.
        public event Action Slept;

        public GameContent Content { get; }
        public ParkGrid Grid { get; }
        public Wallet Wallet { get; }
        public GameClock Clock { get; }
        public ParkEditor Editor { get; }
        public CleaningSystem Cleaning { get; }
        public LevelProgress Level { get; }
        public GiftInventory Gifts { get; }
        public ForageSystem Forage { get; }
        public MissionSystem Missions { get; }
        public NeighborSystem Neighbors { get; }
        public EmployeeSystem Employees { get; }
        public DayCycle Days { get; }
        public VisitorCrowd Crowd { get; }
        /// Los animales del santuario; las crías que nacen se agregan aquí.
        public IReadOnlyList<AnimalState> Animals => _animals;
        /// Lo que se reparó al cargar (depuración).
        public IReadOnlyList<string> Repairs { get; }
        /// Lo que se espera de hoy con el parque de ahora: atractivo, visitantes y satisfacción.
        public DaySummary Today { get; private set; }
        /// El recuento del último día cerrado; null hasta la primera medianoche.
        public DaySummary LastDay { get; private set; }
        /// Se ve el recuento: el reloj queda detenido hasta cerrarlo.
        public bool SummaryOpen { get; private set; }
        /// Si a esta hora ya se puede dormir.
        public bool CanSleepNow => SleepRules.CanSleep(Clock.SecondsIntoDay, Content.Economy);

        /// Una partida nueva el día 1 a la hora de abrir: Copito en su recinto, con su camino desde la entrada.
        public static SanctuarySession NewGame(GameContent content, NewGameOptions options)
        {
            if (content == null) throw new ArgumentNullException(nameof(content));
            if (options == null) throw new ArgumentNullException(nameof(options));
            var data = NewGameData.Build(options);
            return new SanctuarySession(content, SaveGame.Restore(data, content.FindItem, content.Animals, content.Levels), true);
        }

        /// Carga una partida guardada; lo que no cuadra se repara (ver Repairs).
        public static SanctuarySession Load(GameContent content, SaveData data)
        {
            if (content == null) throw new ArgumentNullException(nameof(content));
            if (data == null) throw new ArgumentNullException(nameof(data));
            return new SanctuarySession(content, SaveGame.Restore(data, content.FindItem, content.Animals, content.Levels), false);
        }

        /// La partida tal como está, para guardarla.
        public SaveData Capture()
        {
            var data = SaveGame.Capture(Wallet, Clock, Grid, Cleaning, _animals, Level, Forage.Backpack, Forage.Forest, Forage.Jungle, Missions,
                Neighbors, Employees, Gifts);
            if (Days.OpenedDay == Clock.Day) (data.openedDay, data.openedVisitors) = (Days.OpenedDay, Days.OpenedVisitors);
            return data;
        }

        /// Avanza el reloj; en el modo edición o con el recuento abierto está detenido.
        public void Tick(double gameSeconds) => Clock.Tick(gameSeconds);

        /// Intenta dormir hasta la mañana. Si cruza la medianoche se cierra el día y queda abierto el recuento.
        public SleepResult TrySleep()
        {
            if (Clock.IsPaused) return SleepResult.Paused;
            if (!CanSleepNow) return SleepResult.TooEarly;
            var before = LastDay;
            Clock.Tick(Clock.SecondsUntil(Content.Economy.wakeHour));
            // Entre la medianoche y el amanecer no se cruza otra medianoche: no hay recuento nuevo que mostrar.
            SummaryOpen = LastDay != before;
            Clock.IsPaused = SummaryOpen;
            Slept?.Invoke();
            return SleepResult.Slept;
        }

        /// Cierra el recuento y el reloj sigue.
        public void CloseSummary()
        {
            if (!SummaryOpen) return;
            SummaryOpen = false;
            Clock.IsPaused = false;
        }

        /// Cuida al animal llenando su barra más baja (comida, agua o juego); un animal enfermo necesita la clínica.
        public CareKind Care(AnimalState animal, float amount)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (animal.isSick) return CareKind.NeedsClinic;
            if (animal.food <= animal.water && animal.food <= animal.fun)
            {
                NeedsRules.Feed(animal, amount);
                return CareKind.Food;
            }

            if (animal.water <= animal.fun)
            {
                NeedsRules.GiveWater(animal, amount);
                return CareKind.Water;
            }

            NeedsRules.Play(animal, amount, Content.Animals);
            return CareKind.Play;
        }

        /// La felicidad del animal con su recinto de ahora.
        public float Happiness(AnimalState animal)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            var inside = InsideOf(animal.enclosureId).Select(p => p.Item.Id);
            return NeedsRules.Happiness(animal, Cleaning.IsDirty(animal.enclosureId), NeedsRules.HasFavoriteDecoration(animal, inside), Content.Animals);
        }

        /// Feliz, normal, triste o enfermo.
        public Mood MoodOf(AnimalState animal) => NeedsRules.MoodFor(Happiness(animal), animal.isSick, Content.Animals);

        // Si el recinto tiene lo que exige la especie; se calcula la primera vez que se pide tras cada cambio del parque.
        private bool RequirementsMet(int enclosureId, SpeciesData species)
        {
            var key = (enclosureId, species.Id);
            if (!_requirementsMet.TryGetValue(key, out var met))
                _requirementsMet[key] = met = EnclosureRules.MissingItems(species, InsideOf(enclosureId)).Count == 0;
            return met;
        }

        private bool IsOpenHour(int hour) => hour >= Content.Economy.openHour && hour < Content.Economy.closeHour;

        private IReadOnlyList<PlacedItem> InsideOf(int enclosureId) =>
            _inside.TryGetValue(enclosureId, out var items) ? items : (IReadOnlyList<PlacedItem>)Array.Empty<PlacedItem>();

        // Lo de adentro de cada recinto se recalcula solo cuando cambia el parque, no en cada cuadro.
        private void OnParkChanged(PlacedItem _)
        {
            _inside.Clear();
            _calm.Clear();
            _requirementsMet.Clear();
            foreach (var enclosure in Grid.Placements.Where(p => p.Item.Kind == ItemKind.Enclosure))
            {
                var inside = Grid.ItemsInEnclosure(enclosure.Id).ToList();
                _inside[enclosure.Id] = inside;
                _calm[enclosure.Id] = inside.Any(p => CalmingItems.Contains(p.Item.Id));
            }

            Crowd.ParkChanged();
            UpdateToday();
        }

        private void OnItemMoved(PlacedItem from, PlacedItem to) => OnParkChanged(to);

        private void OnHourChanged(int hour)
        {
            if (hour == (int)Content.Economy.openHour) OpenToday();
            if (hour == (int)Content.Economy.sleepFromHour) SleepTimeArrived?.Invoke();
            UpdateToday();
        }

        // shortcut: no hay animales de la selva en el santuario todavía (0); se cuentan cuando lleguen sus rescates.
        private void OnLevelChanged(int level)
        {
            LevelTerrain.Apply(Grid, Level.Current);
            Missions.Refresh(level, 0);
            OnParkChanged(null);
        }

        private void OnGiftArrived(Neighbor neighbor, string itemId) => Gifts.Add(itemId);

        private void OnMissionCompleted(MissionData mission) => MissionRewards.Apply(mission, Wallet, Level);

        // Al abrir se fija cuántos vienen hoy; savedVisitors retoma una partida abierta hoy, aunque se cargue después del cierre.
        private void OpenToday(int? savedVisitors = null)
        {
            Today = savedVisitors is int saved ? Days.ResumeDay(Clock.Day, Clock.Season, 0, saved) : Days.OpenDay(Clock.Day, Clock.Season, 0);
            Crowd.StartDay(Today.Visitors, new Random(Clock.Day));
        }

        // A medianoche se cierra el día que terminó, durmiendo o despierto, sin castigo (decisiones.md, 17).
        // shortcut: la basura no se dibuja ni se recoge todavía (0 en el suelo); DayCycle solo cuenta la que cae.
        private void OnDayChanged(int day)
        {
            LastDay = Days.CloseDay(day - 1, GameClock.SeasonOf(day - 1), 0);
            Neighbors.NewDay(Level.Level);
            UpdateToday();
            DayClosed?.Invoke(LastDay);
        }

        private void UpdateToday() => Today = Days.Preview(Clock.Day, Clock.Season, 0);

        // shortcut: los animales de la caja de transporte no avanzan (no tienen recinto que revisar); se ven con los rescates.
        private void OnAdvanced(float days)
        {
            for (var i = 0; i < _animals.Count; i++)
            {
                var animal = _animals[i];
                if (animal.enclosureId == 0) continue;
                var species = Content.Species(animal.speciesId);
                var context = new NeedsContext { HasCalmingDecoration = _calm.TryGetValue(animal.enclosureId, out var calm) && calm };
                AnimalSimulation.Advance(animal, species, Clock.Season, RequirementsMet(animal.enclosureId, species), days, context, Content.Animals);
            }

            Cleaning.Advance(_animals, days);
            Crowd.Advance((float)(Clock.SecondsIntoDay / GameClock.SecondsPerHour), days * 24f);
        }
    }
}
