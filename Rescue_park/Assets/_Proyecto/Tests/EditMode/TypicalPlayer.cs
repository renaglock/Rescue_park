using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Missions;
using RescueRanch.Neighbors;
using RescueRanch.Sanctuary;

namespace RescueRanch.Tests
{
    /// Un jugador típico para la simulación de la economía (GDD, "Ritmo del dinero del jugador típico"): cuida a todos cada día,
    /// rescata lo que aparece, aloja, compra los servicios que piden los visitantes y decora con una parte de lo que gana
    /// (nada en los niveles 1 y 2, un tercio en el 3 y 70 % desde el 4). Cada recinto nuevo lleva comedero, bebedero y lo que
    /// exige su especie. Los caminos van por los bordes, desde la entrada, y se pagan. En la Reserva contrata los empleados que
    /// pide su parque y les paga cada mañana. No se simulan: astas, heces, enfermos ni basura (la recoge a diario), y como
    /// cuida a todos él mismo, los empleados no cambian las barras.
    public class TypicalPlayer
    {
        // Misiones de historia: nivel o animales de la selva para abrirse, premio, especies que desbloquea y su animal.
        private static readonly (int level, int jungle, int prize, string[] unlocks, string animal)[] Missions =
        {
            (2, 0, 300, new[] { "Tortuga" }, "Tortuga"),
            (4, 0, 800, new[] { "PandaRojo" }, "PandaRojo"),
            (4, 0, 600, new[] { "Tucan", "Capibara", "Coati" }, "Coati"),
            (4, 3, 900, new[] { "Perezoso", "Guacamayo", "MonoCapuchino" }, "MonoCapuchino"),
            (4, 6, 1500, new[] { "Tapir", "Okapi" }, "Okapi")
        };

        private static readonly Dictionary<EnclosureSize, string> EnclosureItem = new Dictionary<EnclosureSize, string>
        {
            { EnclosureSize.Small, "RecintoPequeno" }, { EnclosureSize.Medium, "RecintoMediano" },
            { EnclosureSize.Large, "RecintoGrande" }, { EnclosureSize.Aviary, "AviarioMediano" }
        };

        private readonly Dictionary<string, SpeciesData> _species;
        private readonly Dictionary<string, ItemDefinition> _items;
        private readonly List<ItemDefinition> _decorations;
        // Cuánto espera que lleguen mañana: los de hoy más un margen, para comprar servicios a tiempo.
        private const float ExpectedGrowth = 1.15f;
        private const int ExpectedExtra = 5;
        private const int FirstDayExpected = 20;
        // Lo que guarda antes de decorar, para el próximo recinto.
        private const int SavingsBeforeDecorating = 300;

        private readonly EconomySettings _economy = new EconomySettings();
        private readonly Random _random;
        private readonly DayCycle _cycle;
        private readonly List<NeighborData> _neighborData = NeighborData.CreateDefaults();
        private readonly NeighborSystem _neighbors;
        private readonly EmployeeSystem _staff;
        private readonly bool _friendly;
        private readonly List<AnimalState> _animals = new List<AnimalState>();
        private int _missionsDone;
        private int _expectedVisitors = FirstDayExpected;

        /// Partida nueva: 600 monedas, la clínica, el kit del tutorial y Copito.
        /// friendly: si conversa y cumple encargos (el jugador del GDD); sin amistad no tiene el descuento de Tito.
        public TypicalPlayer(int seed, Dictionary<string, SpeciesData> species, IReadOnlyList<(ItemDefinition item, ItemCategory category)> catalog,
            bool friendly = true)
        {
            _friendly = friendly;
            _species = species;
            _items = catalog.ToDictionary(c => c.item.Id, c => c.item);
            _decorations = catalog.Where(c => (c.category == ItemCategory.Nature || c.category == ItemCategory.Decoration)
                    && c.item.Kind == ItemKind.Object && c.item.Attractiveness > 0)
                .Select(c => c.item).OrderByDescending(i => i.Attractiveness).ToList();
            _random = new Random(seed);
            var reserve = TestData.Levels.Get(TestData.Levels.MaxLevel).Terrain;
            Grid = new ParkGrid(reserve.x, reserve.y);
            Wallet = new Wallet(600);
            Level = new LevelProgress(TestData.Levels);
            LevelTerrain.Apply(Grid, Level.Current);
            // El jugador simulado no recolecta: valida el peor caso, con todas las raciones pagadas.
            _neighbors = new NeighborSystem(_neighborData, _economy);
            _staff = new EmployeeSystem(_economy);
            _cycle = new DayCycle(Grid, Wallet, new RescueRanch.Inventory.Backpack(), _neighbors, Level, new CleaningSystem(new AnimalSettings()), _animals, id => _species[id], new AnimalSettings(),
                _economy, seed);

            PaveStreets(free: true);
            TryPlace(ParkServices.ClinicItem, free: true);
            var enclosure = TryPlace("RecintoPequeno", free: true);
            Grid.Place(_items["Comedero"], enclosure.X, enclosure.Y, 0);
            Grid.Place(_items["Bebedero"], enclosure.X + 1, enclosure.Y, 0);
            var copito = RescueRules.NewAnimal(1, _species["Conejo"], _random);
            copito.enclosureId = enclosure.Id;
            _animals.Add(copito);
        }

        public ParkGrid Grid { get; }
        public Wallet Wallet { get; }
        public LevelProgress Level { get; }
        public IReadOnlyList<AnimalState> Animals => _animals;
        /// Día en que se llegó a cada nivel (al dormir esa noche).
        public Dictionary<int, int> LevelDay { get; } = new Dictionary<int, int> { { 1, 1 } };
        public List<DaySummary> Days { get; } = new List<DaySummary>();
        /// Los sueldos pagados cada mañana (0 si no había empleados o no alcanzó), uno por día como Days.
        public List<int> Wages { get; } = new List<int>();
        /// Lo que costaron los caminos.
        public int PathCoins { get; private set; }

        /// Los vecinos que la simulación del GDD supone: conversa con todos cada día y cumple un encargo cada 2 días
        /// (lo que pida lo trae de afuera, sin simular la recolección).
        private void BeFriendly(int day)
        {
            if (day > 1) _neighbors.NewDay(Level.Level);
            if (!_friendly) return;
            foreach (Neighbor n in System.Enum.GetValues(typeof(Neighbor)))
            {
                _neighbors.Talk(n, day);
                if (day % 2 != 0 || !_neighbors.HasErrand(n)) continue;
                var errand = _neighbors.CurrentErrand(n);
                if (errand.kind == ErrandKind.Task) _neighbors.CompleteTask(n);
                else
                {
                    var bag = new RescueRanch.Inventory.Backpack();
                    bag.Add(errand.forage, errand.amount);
                    _neighbors.TryDeliver(n, bag);
                }
            }
        }

        /// Los corazones de Tito, para comparar el ritmo con el GDD.
        public int TitoHearts => _neighbors.Hearts(Neighbor.Tito);

        /// Juega un día completo y lo cierra al dormir.
        public DaySummary PlayDay()
        {
            var day = Days.Count + 1;
            Wages.Add(_staff.PayDay(Wallet));
            if (day > 1)
            {
                DoMission();
                for (var i = RescueRules.RescuesToday(day, _random, _economy); i > 0; i--) Rescue(day);
                foreach (var boxed in _animals.Where(a => a.enclosureId == 0).ToList()) House(boxed);
            }

            BeFriendly(day);
            PaveStreets();
            BuyServices();
            Decorate();
            HireStaff();
            foreach (var a in _animals) a.food = a.water = a.fun = NeedsRules.Max; // el jugador típico cuida a todos

            var summary = _cycle.CloseDay(day, GameClock.SeasonOf(day), 0);
            Days.Add(summary);
            _expectedVisitors = (int)(summary.Visitors * ExpectedGrowth) + ExpectedExtra;
            if (summary.LeveledUp)
            {
                LevelDay[summary.Level] = day;
                LevelTerrain.Apply(Grid, Level.Current);
            }

            return summary;
        }

        private int JungleAnimals => _animals.Count(a => _species[a.speciesId].Zone == Zone.Jungle);

        private void DoMission()
        {
            if (_missionsDone >= Missions.Length) return;
            var (level, jungle, prize, unlocks, animal) = Missions[_missionsDone];
            if (Level.Level < level || JungleAnimals < jungle) return;
            _missionsDone++;
            Wallet.Add(prize);
            foreach (var id in unlocks) Level.UnlockSpecies(id);
            Arrive(_species[animal]);
        }

        private void Rescue(int day)
        {
            var unlocked = _species.Values.Where(s => Level.IsSpeciesUnlocked(s.Id));
            var inPark = new HashSet<string>(_animals.Select(a => a.speciesId));
            var species = RescueRules.PickSpecies(unlocked, inPark, JungleAnimals, TestData.Levels.Get(TestData.Levels.MaxLevel).RequiredJungleAnimals,
                GameClock.SeasonOf(day), _random, _economy);
            if (species != null) Arrive(species);
        }

        private void Arrive(SpeciesData species)
        {
            var animal = RescueRules.NewAnimal(_animals.Max(a => a.id) + 1, species, _random);
            EnsureEnclosure(species);
            if (RescueRules.Arrive(animal, species, Grid, _animals) != RescueOutcome.Skipped) _animals.Add(animal);
        }

        private void House(AnimalState animal)
        {
            var species = _species[animal.speciesId];
            EnsureEnclosure(species);
            var others = _animals.Where(a => a.id != animal.id).ToList();
            RescueRules.Arrive(animal, species, Grid, others);
        }

        // Si ningún recinto compatible tiene lugar, compra uno del tamaño mínimo de la especie.
        private void EnsureEnclosure(SpeciesData species)
        {
            var hasPlace = Grid.Placements.Any(p => p.Item.Kind == ItemKind.Enclosure && EnclosureRules.CanHouse(species, p,
                _animals.Where(a => a.enclosureId == p.Id).ToList(), Array.Empty<PlacedItem>()) == HousingError.None);
            if (hasPlace) return;
            var enclosure = TryPlace(EnclosureItem[species.MinEnclosure]);
            if (enclosure == null) return;
            var inside = new List<string> { "Comedero", "Bebedero" };
            inside.AddRange(species.RequiredItems);
            if (species.NeedsWater) inside.Add(EnclosureRules.WaterItem);
            if (species.NeedsTree) inside.Add(EnclosureRules.TreeItem);
            foreach (var id in inside) TryPlaceInside(id, enclosure);
        }

        private void TryPlaceInside(string itemId, PlacedItem enclosure)
        {
            var item = _items[itemId];
            for (var y = enclosure.Y; y + item.Height <= enclosure.Y + enclosure.Item.Height; y++)
                for (var x = enclosure.X; x + item.Width <= enclosure.X + enclosure.Item.Width; x++)
                    if (Grid.Validate(item, x, y, Wallet.Coins) == EditError.None && Wallet.TrySpend(item.Cost))
                    {
                        Grid.Place(item, x, y, item.Cost);
                        return;
                    }
        }

        private void BuyServices()
        {
            var v = _expectedVisitors;
            BuyWhile(ParkServices.BinItem, s => s.Bins * _economy.visitorsPerBin < v);
            if (Level.Level < 2) return;
            var maxBuyers = v * (_economy.shopBuyersBase + _economy.shopBuyersFromSatisfaction);
            BuyWhile(ParkServices.ShopItem, s => s.Shops * _economy.buyersPerShop < maxBuyers);
            BuyWhile(ParkServices.ToiletItem, s => s.Toilets * _economy.visitorsPerToilet < v);
            BuyWhile(ParkServices.BenchItem, s => s.Seats * _economy.visitorsPerSeat < v);
            if (Level.Level < 3) return;
            BuyWhile(ParkServices.FoodStallItem, s => s.FoodStalls * _economy.salesPerFoodStall < v * _economy.hungryVisitors);
        }

        private void BuyWhile(string itemId, Func<ParkServices, bool> needsMore)
        {
            while (needsMore(ParkServices.Count(Grid, _economy)))
                if (TryPlace(itemId) == null) return;
        }

        private void Decorate()
        {
            var share = Level.Level >= 4 ? 0.7f : Level.Level == 3 ? 1f / 3f : 0f;
            var budget = (int)((Wallet.Coins - SavingsBeforeDecorating) * share);
            foreach (var item in _decorations)
            {
                if (item.Level > Level.Level) continue;
                while (item.Cost <= budget && (item.MaxPerPark == 0 || Grid.CountOf(item.Id) < item.MaxPerPark))
                {
                    if (TryPlace(item.Id) == null) break;
                    budget -= item.Cost;
                }
            }
        }

        // En la Reserva: un cuidador y un limpiador por cada 6 recintos con animales y un conserje por cada 150 visitantes
        // esperados, sin pasar del aforo. Contratar no cuesta; cobran desde la mañana siguiente.
        private void HireStaff()
        {
            if (!Level.IsMaxLevel) return;
            var enclosures = _animals.Where(a => a.enclosureId != 0).Select(a => a.enclosureId).Distinct().Count();
            HireUpTo(Staff.Keeper, CeilDiv(enclosures, _economy.enclosuresPerKeeper));
            HireUpTo(Staff.Cleaner, CeilDiv(enclosures, _economy.enclosuresPerCleaner));
            HireUpTo(Staff.Janitor, CeilDiv(Math.Min(_expectedVisitors, Level.Current.DailyCapacity), _economy.visitorsPerJanitor));
        }

        private static int CeilDiv(int amount, int per) => (amount + per - 1) / per;

        private void HireUpTo(Staff kind, int wanted)
        {
            for (var n = _staff.Count(kind); n < wanted; n++)
                if (!_staff.Hire(kind, Level)) return;
        }

        // Un camino por el borde de abajo y otro por el de la izquierda, desde la entrada y hasta donde llegue el terreno: los
        // servicios y basureros van junto a ellos, porque lejos de un camino no atienden (decisiones.md, 10). Cada casilla se
        // paga; si no alcanza, sigue al día siguiente. El de la partida nueva es un regalo de Rosa (NewGameData), como en el juego.
        private void PaveStreets(bool free = false)
        {
            for (var x = 0; x < Grid.OpenWidth; x++) Pave(x, 0, free);
            for (var y = 1; y < Grid.OpenHeight; y++) Pave(0, y, free);
        }

        private void Pave(int x, int y, bool free)
        {
            var path = _items["CaminoDeTierra"];
            var cost = free ? 0 : path.Cost;
            if (Grid.Validate(path, x, y, Wallet.Coins) != EditError.None || !Wallet.TrySpend(cost)) return;
            Grid.Place(path, x, y, cost);
            PathCoins += cost;
        }

        // Coloca y cobra; null si no alcanza o no cabe. Los servicios y basureros van en la primera casilla libre donde atiendan;
        // lo demás, desde la esquina opuesta a la entrada, para dejarles a ellos el lugar junto a los caminos.
        private PlacedItem TryPlace(string itemId, bool free = false)
        {
            var item = _items[itemId];
            if (item.Level > Level.Level && !free) return null;
            var coins = free ? int.MaxValue : Wallet.Coins;
            var reachable = ParkServices.IsService(item) || itemId == ParkServices.BinItem ? ParkPaths.Reachable(Grid) : null;
            for (var row = 0; row + item.Height <= Grid.OpenHeight; row++)
                for (var col = 0; col + item.Width <= Grid.OpenWidth; col++)
                {
                    var (x, y) = reachable != null ? (col, row) : (Grid.OpenWidth - item.Width - col, Grid.OpenHeight - item.Height - row);
                    var error = Grid.Validate(item, x, y, coins);
                    if (error == EditError.NotEnoughCoins) return null;
                    if (error != EditError.None || reachable != null && !ParkServices.Serves(Grid, item, x, y, reachable, _economy)) continue;
                    if (!free && !Wallet.TrySpend(item.Cost)) return null;
                    return Grid.Place(item, x, y, free ? 0 : item.Cost);
                }

            return null;
        }
    }
}
