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
        // La semilla de los días; la partida no guarda una propia todavía.
        private const int DaySeed = 1;

        private readonly List<AnimalState> _animals;
        private readonly EnclosureContents _enclosures = new EnclosureContents();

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
            content.DropLostSpecies(_animals, loaded.Repairs);

            Editor = new ParkEditor(Grid, Wallet, Gifts) { EnclosureHasAnimals = id => _animals.Any(a => a.enclosureId == id) };
            Forage = new ForageSystem(Clock, content.Economy, loaded.Backpack, loaded.Forest, loaded.Jungle);
            Missions = new MissionSystem(content.Missions);
            Neighbors = new NeighborSystem(content.Neighbors, content.Economy);
            Employees = new EmployeeSystem(content.Economy);
            LoadProgress(loaded);
            Days = new DayCycle(Grid, Wallet, Forage.Backpack, Neighbors, Level, Cleaning, _animals, content.Species, content.Animals, content.Economy, DaySeed);
            Crowd = new VisitorCrowd(Grid, content.Economy);
            Missions.Refresh(Level.Level, JungleAnimals);
            if (newGame) Forage.ReplenishZones();
            // Con Copito ya en su recinto, su rescate (la misión 1) está hecho: al empezar así, o en una partida sin misiones guardadas.
            while ((newGame || loaded.Missions.Length == 0) && _animals.Count > 0 && Missions.IsOpen(1)) Missions.Advance(1);
            ConnectSystems();
            Rescues = new FieldRescues(this, loaded.RescueDay, loaded.Rescues);
            OnParkChanged(null);
            if (loaded.OpenedDay == Clock.Day || IsOpenHour(Clock.Hour)) OpenToday(loaded.OpenedDay == Clock.Day ? loaded.OpenedVisitors : (int?)null);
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
        /// Llegó, nació, creció o fue a la clínica algún animal (o volvió de ella): las vistas se ponen al día.
        public event Action AnimalsChanged;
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
        /// Los animales que esperan ayuda en el bosque y la selva, y el que va en la caja de transporte.
        public FieldRescues Rescues { get; }
        public NeighborSystem Neighbors { get; }
        public EmployeeSystem Employees { get; }
        public DayCycle Days { get; }
        public VisitorCrowd Crowd { get; }
        /// Los animales del santuario; las crías que nacen se agregan aquí.
        public IReadOnlyList<AnimalState> Animals => _animals;
        /// Cuántos son de la selva: abren sus misiones.
        public int JungleAnimals => _animals.Count(a => Content.Species(a.speciesId).Zone == Zone.Jungle);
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
            (data.rescueDay, data.rescues) = (Clock.Day, Rescues.Daily);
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

        /// Recibe a un animal rescatado, o aloja al que espera en la caja: lo lleva a un recinto con lugar, a la caja, o el rescate
        /// se deja pasar (RescueRules.Arrive).
        public RescueOutcome Welcome(AnimalState animal)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            var outcome = RescueRules.Arrive(animal, Content.Species(animal.speciesId), Grid, _animals.Where(a => a != animal).ToList());
            if (outcome != RescueOutcome.Skipped && !_animals.Contains(animal)) _animals.Add(animal);
            Missions.Refresh(Level.Level, JungleAnimals);
            UpdateToday();
            AnimalsChanged?.Invoke();
            return outcome;
        }

        /// El animal recién liberado viaja en la caja de transporte, sin recinto, hasta Welcome.
        internal void PutInBox(AnimalState animal)
        {
            _animals.Add(animal);
            AnimalsChanged?.Invoke();
        }

        /// Lleva a la clínica a un animal enfermo; vuelve solo a su recinto cuando se cura. false si no está enfermo o ya está ahí.
        public bool SendToClinic(AnimalState animal)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (!HealthRules.SendToClinic(animal, Content.Animals, Neighbors.ClinicDaysMultiplier)) return false;
            AnimalsChanged?.Invoke();
            return true;
        }

        /// La felicidad del animal con su recinto de ahora.
        public float Happiness(AnimalState animal)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            var inside = _enclosures.Of(animal.enclosureId).Select(p => p.Item.Id);
            return NeedsRules.Happiness(animal, Cleaning.IsDirty(animal.enclosureId), NeedsRules.HasFavoriteDecoration(animal, inside), Content.Animals);
        }

        /// Feliz, normal, triste o enfermo.
        public Mood MoodOf(AnimalState animal) => NeedsRules.MoodFor(Happiness(animal), animal.isSick, Content.Animals);

        private bool IsOpenHour(int hour) => hour >= Content.Economy.openHour && hour < Content.Economy.closeHour;

        // Lo de adentro de cada recinto se recalcula solo cuando cambia el parque, no en cada cuadro.
        private void OnParkChanged(PlacedItem _)
        {
            _enclosures.Refresh(Grid);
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

        private void OnLevelChanged(int level)
        {
            LevelTerrain.Apply(Grid, Level.Current);
            Missions.Refresh(level, JungleAnimals);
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
            AnimalsChanged?.Invoke();
            DayClosed?.Invoke(LastDay);
        }

        private void UpdateToday() => Today = Days.Preview(Clock.Day, Clock.Season, 0);

        // shortcut: los animales de la caja de transporte no avanzan (no tienen recinto que revisar); se ven con los rescates.
        private void OnAdvanced(float days)
        {
            var cured = false;
            for (var i = 0; i < _animals.Count; i++)
            {
                var animal = _animals[i];
                if (animal.enclosureId == 0) continue;
                var species = Content.Species(animal.speciesId);
                var context = new NeedsContext { HasCalmingDecoration = _enclosures.IsCalm(animal.enclosureId) };
                var met = _enclosures.RequirementsMet(animal.enclosureId, species);
                var change = AnimalSimulation.Advance(animal, species, Clock.Season, met, days, context, Content.Animals);
                cured |= change == HealthChange.Cured;
            }

            if (cured) AnimalsChanged?.Invoke();
            Cleaning.Advance(_animals, days);
            Crowd.Advance((float)(Clock.SecondsIntoDay / GameClock.SecondsPerHour), days * 24f);
        }
    }
}
