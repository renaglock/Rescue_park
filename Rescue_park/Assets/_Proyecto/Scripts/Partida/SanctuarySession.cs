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
            Litter = new LitterSystem(Grid);
            Care = new AnimalCare(content, _animals, Cleaning, () => Neighbors.ClinicDaysMultiplier);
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
            if (loaded.OpenedDay == Clock.Day) OpenToday(loaded.OpenedVisitors);
            else TryOpen();
            // Los que ya entraron hoy, para que el primer día siga donde iba.
            Crowd.Advance(HourNow, 0f);
            FirstDay = new FirstDay(this);
        }

        private void LoadProgress(LoadedGame loaded)
        {
            if (Missions.Load(loaded.Missions) > 0) loaded.Repairs.Add("Misiones: se descartaron datos inválidos");
            if (Neighbors.Load(loaded.Neighbors) > 0) loaded.Repairs.Add("Vecinos: se descartaron datos inválidos");
            if (Employees.Load(loaded.Employees) > 0) loaded.Repairs.Add("Empleados: se descartaron datos inválidos");
            if (Litter.Load(loaded.Litter) > 0) loaded.Repairs.Add("Basura: se descartaron casillas inválidas");
        }

        // Los sistemas no se llaman entre sí: la partida escucha sus eventos y los conecta. Vive lo mismo que ellos, así que
        // nunca se desuscribe.
        private void ConnectSystems()
        {
            Clock.Advanced += OnAdvanced;
            Care.ClinicChanged += () => AnimalsChanged?.Invoke();
            Clock.HourChanged += OnHourChanged;
            Clock.DayChanged += OnDayChanged;
            Level.LevelChanged += OnLevelChanged;
            Missions.MissionCompleted += OnMissionCompleted;
            Neighbors.GiftArrived += OnGiftArrived;
            Litter.Changed += UpdateToday;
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
        /// La basura en los caminos.
        public LitterSystem Litter { get; }
        /// Cómo están los animales en su recinto y lo que hace el cuidador por ellos.
        public AnimalCare Care { get; }
        public LevelProgress Level { get; }
        public GiftInventory Gifts { get; }
        public ForageSystem Forage { get; }
        public MissionSystem Missions { get; }
        /// Los animales que esperan ayuda en el bosque y la selva, y el que va en la caja de transporte.
        public FieldRescues Rescues { get; }
        /// La guía de Rosa.
        public FirstDay FirstDay { get; }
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
            data.litter = Litter.ToArray();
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

        /// Recibe a un animal rescatado, o aloja al que espera en la caja: lo lleva a un recinto con lugar, a la caja, o el rescate
        /// se deja pasar (RescueRules.Arrive).
        public RescueOutcome Welcome(AnimalState animal)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            var outcome = RescueRules.Arrive(animal, Content.Species(animal.speciesId), Grid, _animals.Where(a => a != animal).ToList());
            if (outcome != RescueOutcome.Skipped && !_animals.Contains(animal)) _animals.Add(animal);
            Missions.Refresh(Level.Level, JungleAnimals);
            UpdateToday();
            if (Days.OpenedDay != Clock.Day) OpenLate();
            AnimalsChanged?.Invoke();
            return outcome;
        }

        /// El animal recién liberado viaja en la caja de transporte, sin recinto, hasta Welcome.
        internal void PutInBox(AnimalState animal)
        {
            _animals.Add(animal);
            AnimalsChanged?.Invoke();
        }

        private bool IsOpenHour(int hour) => hour >= Content.Economy.openHour && hour < Content.Economy.closeHour;

        private void OnParkChanged(PlacedItem _)
        {
            Care.ParkChanged(Grid);
            Crowd.ParkChanged();
            Litter.ParkChanged();
            UpdateToday();
        }

        private void OnItemMoved(PlacedItem from, PlacedItem to) => OnParkChanged(to);

        private void OnHourChanged(int hour)
        {
            if (hour == (int)Content.Economy.wakeHour) Employees.Work(_animals, Cleaning);
            if (hour == (int)Content.Economy.openHour) TryOpen();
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

        // El parque abre a su hora, o cuando llega el primer animal: sin ninguno no hay nada que ver.
        private void TryOpen()
        {
            if (IsOpenHour(Clock.Hour) && _animals.Any(a => a.enclosureId != 0)) OpenToday();
        }

        // Llega un animal con el parque todavía cerrado. Si es el primero y ya pasó la hora de cierre, hoy no vino nadie.
        private void OpenLate()
        {
            if (Clock.Hour >= Content.Economy.closeHour && _animals.Count(a => a.enclosureId != 0) == 1) Days.ResumeDay(Clock.Day, Clock.Season, 0, 0);
            else TryOpen();
        }

        private float HourNow => (float)(Clock.SecondsIntoDay / GameClock.SecondsPerHour);

        // Al abrir se fija cuántos vienen hoy; savedVisitors retoma una partida abierta hoy, aunque se cargue después del cierre.
        private void OpenToday(int? savedVisitors = null)
        {
            Today = savedVisitors is int saved ? Days.ResumeDay(Clock.Day, Clock.Season, Litter.Count, saved) : Days.OpenDay(Clock.Day, Clock.Season, Litter.Count);
            Crowd.StartDay(Today.Visitors, new Random(Clock.Day), savedVisitors == null ? HourNow : 0f);
        }

        // A medianoche se cierra el día que terminó, durmiendo o despierto, sin castigo (decisiones.md, 17).
        private void OnDayChanged(int day)
        {
            LastDay = Days.CloseDay(day - 1, GameClock.SeasonOf(day - 1), Litter.Count);
            PayStaff(day);
            Neighbors.NewDay(Level.Level);
            UpdateToday();
            AnimalsChanged?.Invoke();
            DayClosed?.Invoke(LastDay);
        }

        // Con el día recién cerrado: el conserje de ayer recoge la parte de los visitantes que alcanza a atender y el resto queda en los caminos. Después cobran los que
        // vienen hoy, que trabajan al amanecer: el jugador despierta con todo listo.
        private void PayStaff(int day)
        {
            Litter.Drop(LastDay.LitterDropped, new Random(day));
            Litter.Sweep(Employees.LitterCleared(LastDay.Visitors, Litter.Count));
            LastDay.LitterOnGround = Litter.Count;
            LastDay.WagesDue = Employees.Wages;
            LastDay.WagesPaid = Employees.PayDay(Wallet);
            LastDay.CoinsAtEnd = Wallet.Coins;
        }

        /// Lo que siente ese visitante por lo que está mirando.
        public VisitorFeeling FeelingOf(Visitor visitor)
        {
            if (visitor == null) throw new ArgumentNullException(nameof(visitor));
            // Solo se mira a los animales si eso cambia la respuesta.
            var sad = Today.MissingNeed == VisitorNeed.None && visitor.Patience >= Today.Satisfaction
                && _animals.Any(a => a.enclosureId != 0 && Care.MoodOf(a) is (Mood.Sad or Mood.Sick));
            return VisitorFeelings.Of(visitor.Patience, Today, sad, Grid.GetPlacement(visitor.TargetId)?.Item);
        }

        private void UpdateToday() => Today = Days.Preview(Clock.Day, Clock.Season, Litter.Count);

        private void OnAdvanced(float days)
        {
            Care.Advance(Clock.Season, days);
            Crowd.Advance(HourNow, days * 24f);
        }
    }
}
