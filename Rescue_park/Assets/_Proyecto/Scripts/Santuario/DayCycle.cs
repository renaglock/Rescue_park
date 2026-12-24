using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Inventory;
using RescueRanch.Neighbors;

namespace RescueRanch.Sanctuary
{
    /// Cierra el día al dormir: felicidad de los animales, atractivo, visitantes, satisfacción, caja (entradas, tienda,
    /// snacks y raciones), metas de nivel, crías y crecimiento. Devuelve los datos del recuento (RF-14).
    public class DayCycle
    {
        // shortcut: el guacamayo se reconoce por su id; si otra especie conversa con los visitantes, pasa a un dato de SpeciesData.
        public const string MacawSpecies = "Guacamayo";
        // Primo para mezclar la semilla de la partida con el día.
        private const int DaySeedMultiplier = 7919;

        private readonly ParkGrid _grid;
        private readonly Wallet _wallet;
        private readonly Backpack _backpack;
        private readonly NeighborSystem _neighbors;
        private readonly LevelProgress _level;
        private readonly CleaningSystem _cleaning;
        private readonly List<AnimalState> _animals;
        private readonly Func<string, SpeciesData> _speciesOf;
        private readonly AnimalSettings _animalSettings;
        private readonly EconomySettings _economy;
        private readonly int _seed;
        private readonly Dictionary<int, float> _happiness = new Dictionary<int, float>();
        // Se guardan (SaveData.openedDay) para que cargar a mitad del día no cambie los visitantes.
        private int _openedDay;
        private int _openedVisitors;

        /// El recuento, al cerrar cada día.
        public event Action<DaySummary> DayClosed;

        /// animals: la lista del santuario; las crías que nacen se agregan a ella. backpack: sus bayas y frutas reemplazan
        /// raciones al cerrar el día. neighbors: Tito con 3 corazones abarata la comida. seed: semilla de la partida.
        public DayCycle(ParkGrid grid, Wallet wallet, Backpack backpack, NeighborSystem neighbors, LevelProgress level, CleaningSystem cleaning, List<AnimalState> animals,
            Func<string, SpeciesData> speciesOf, AnimalSettings animalSettings, EconomySettings economy, int seed)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _backpack = backpack ?? throw new ArgumentNullException(nameof(backpack));
            _neighbors = neighbors ?? throw new ArgumentNullException(nameof(neighbors));
            _level = level ?? throw new ArgumentNullException(nameof(level));
            _cleaning = cleaning ?? throw new ArgumentNullException(nameof(cleaning));
            _animals = animals ?? throw new ArgumentNullException(nameof(animals));
            _speciesOf = speciesOf ?? throw new ArgumentNullException(nameof(speciesOf));
            _animalSettings = animalSettings ?? throw new ArgumentNullException(nameof(animalSettings));
            _economy = economy ?? throw new ArgumentNullException(nameof(economy));
            _seed = seed;
        }

        /// Cierra el día. litterOnGround: la basura que sigue en el suelo al dormir. La que cae ese día viene en
        /// DaySummary.LitterDropped, y quien llama la suma a la del suelo (LitterSystem).
        public DaySummary CloseDay(int day, Season season, int litterOnGround)
        {
            if (day < 1) throw new ArgumentOutOfRangeException(nameof(day));
            if (litterOnGround < 0) throw new ArgumentOutOfRangeException(nameof(litterOnGround));
            var random = DayRandom(day);
            var summary = Rate(day, season, litterOnGround, random, out var services);
            summary.SatisfiedVisitors = SatisfactionRules.SatisfiedVisitors(summary.Visitors, summary.Satisfaction);
            summary.LitterDropped = LitterDropped(summary.Visitors, services, day);

            CollectMoney(summary, services, season);
            MarkBasicFood(summary, season);
            _level.AddSatisfiedVisitors(summary.SatisfiedVisitors);
            _level.EndDay(summary.SickAnimals > 0);
            Breed(summary, season, random);

            summary.LeveledUp = _level.Sleep(_animals, id => _speciesOf(id).Zone, _wallet);
            summary.Level = _level.Level;
            summary.MissingGoals = _level.MissingGoals(_animals, id => _speciesOf(id).Zone);
            summary.Animals = _animals.Count;
            summary.CoinsAtEnd = _wallet.Coins;
            DayClosed?.Invoke(summary);
            return summary;
        }

        /// Abre el parque: fija cuántos visitantes vienen hoy con el atractivo de ahora, y CloseDay cobra a esos mismos aunque
        /// el parque cambie durante el día. Devuelve lo que se espera del día (atractivo, visitantes y satisfacción).
        public DaySummary OpenDay(int day, Season season, int litterOnGround)
        {
            var summary = Preview(day, season, litterOnGround);
            _openedDay = day;
            _openedVisitors = summary.Visitors;
            return summary;
        }

        /// El último día que abrió (0 si todavía ninguno), para guardarlo.
        public int OpenedDay => _openedDay;
        /// Los visitantes que fijó ese día al abrir, para guardarlos.
        public int OpenedVisitors => _openedVisitors;

        /// Vuelve a abrir un día guardado a mitad de camino con los visitantes que ya había fijado.
        public DaySummary ResumeDay(int day, Season season, int litterOnGround, int visitors)
        {
            if (day < 1) throw new ArgumentOutOfRangeException(nameof(day));
            if (visitors < 0) throw new ArgumentOutOfRangeException(nameof(visitors));
            _openedDay = day;
            _openedVisitors = visitors;
            return Preview(day, season, litterOnGround);
        }

        /// Atractivo, visitantes y satisfacción del día con el parque de ahora, con las mismas reglas que el cierre y sin
        /// cambiar nada (para la UI y la escena de prueba).
        public DaySummary Preview(int day, Season season, int litterOnGround)
        {
            if (day < 1) throw new ArgumentOutOfRangeException(nameof(day));
            if (litterOnGround < 0) throw new ArgumentOutOfRangeException(nameof(litterOnGround));
            return Rate(day, season, litterOnGround, DayRandom(day), out _);
        }

        // Una semilla por día: el mismo día da lo mismo aunque se cargue la partida a mitad de camino.
        private Random DayRandom(int day) => new Random(unchecked(_seed * DaySeedMultiplier + day));

        private DaySummary Rate(int day, Season season, int litterOnGround, Random random, out ParkServices services)
        {
            var summary = new DaySummary { Day = day, Level = _level.Level };
            var animalsAttractiveness = RateAnimals(summary, out var happyMacaw);
            summary.Attractiveness = ParkAttractiveness.Total(_grid, animalsAttractiveness, litterOnGround, DirtyEnclosures(), _economy);
            // Sin animales en sus recintos no hay nada que ver y no viene nadie: el parque abre con el primero. Se sortea siempre, para que
            // el azar de las crías no cambie según se haya abierto el día o no.
            var visitors = VisitorRules.DailyVisitors(day, summary.Attractiveness, season, _level.Current, random, _economy);
            summary.Visitors = day == _openedDay ? _openedVisitors : _animals.Any(IsHoused) ? visitors : 0;

            services = ParkServices.Count(_grid, _economy);
            var mean = _happiness.Count == 0 ? 0f : _happiness.Values.Average();
            summary.Satisfaction = SatisfactionRules.Satisfaction(mean, summary.SickAnimals, summary.Visitors, services, _level.Level, day,
                happyMacaw, _economy, out var missing);
            summary.MissingNeed = missing;
            return summary;
        }

        // Hasta freeRationsPerZone bayas (bosque) y otras tantas frutas (selva) salen de la mochila, una por animal. Se comen
        // aunque después no alcance para pagar el resto: los animales las comieron igual.
        private int EatForage()
        {
            var berries = Math.Min(Math.Min(_backpack.Count(Forage.Berry), _economy.freeRationsPerZone), _animals.Count);
            var fruits = Math.Min(Math.Min(_backpack.Count(Forage.Fruit), _economy.freeRationsPerZone), _animals.Count - berries);
            _backpack.TryTake(Forage.Berry, berries);
            _backpack.TryTake(Forage.Fruit, fruits);
            return berries + fruits;
        }

        private int DirtyEnclosures() => _grid.Placements.Count(p => p.Item.Kind == ItemKind.Enclosure && _cleaning.IsDirty(p.Id));

        // Felicidad de cada animal alojado (los de la caja de transporte no se ven) y lo que suman al atractivo.
        private float RateAnimals(DaySummary summary, out bool happyMacaw)
        {
            _happiness.Clear();
            happyMacaw = false;
            var total = 0f;
            var bySpecies = new Dictionary<string, float>();
            foreach (var animal in _animals)
            {
                if (animal.isSick) summary.SickAnimals++;
                if (!IsHoused(animal)) continue;
                var species = _speciesOf(animal.speciesId);
                var happiness = HappinessOf(animal, species);
                _happiness[animal.id] = happiness;
                var mood = NeedsRules.MoodFor(happiness, animal.isSick, _animalSettings);
                var points = NeedsRules.Attractiveness(mood, species.HappyAttractiveness, _animalSettings);
                total += points;
                bySpecies[species.Id] = (bySpecies.TryGetValue(species.Id, out var sum) ? sum : 0f) + points;
                happyMacaw |= species.Id == MacawSpecies && mood == Mood.Happy;
            }

            summary.FavoriteSpeciesId = bySpecies.Where(kv => kv.Value > 0f).OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key)
                .Select(kv => kv.Key).FirstOrDefault();
            return total;
        }

        private float HappinessOf(AnimalState animal, SpeciesData species)
        {
            var itemIds = _grid.ItemsInEnclosure(animal.enclosureId).Select(p => p.Item.Id);
            var happiness = NeedsRules.Happiness(animal, _cleaning.IsDirty(animal.enclosureId), NeedsRules.HasFavoriteDecoration(animal, itemIds),
                _animalSettings);
            return TraitRules.Happiness(species, happiness, Mates(animal).Any(m => m.speciesId == animal.speciesId), _animalSettings);
        }

        private int LitterDropped(int visitors, ParkServices services, int day)
        {
            if (!SatisfactionRules.IsActive(VisitorNeed.Litter, _level.Level, day, _economy)) return 0;
            var unserved = Math.Max(0f, visitors - SatisfactionRules.Capacity(VisitorNeed.Litter, services, _economy));
            return (int)Math.Round(unserved * _economy.litterPerUnservedVisitor, MidpointRounding.AwayFromZero);
        }

        // Primero se cobra, después se paga la comida: así lo ganado en el día alcanza para las raciones.
        // Si no alcanza, nada se cobra a medias: comen comida básica gratis (GDD).
        private void CollectMoney(DaySummary summary, ParkServices services, Season season)
        {
            var level = _level.Current;
            summary.TicketIncome = VisitorRules.TicketIncome(summary.Visitors, level);
            var species = _animals.Where(IsHoused).Select(a => a.speciesId).Distinct().ToList();
            var rare = species.Count(id => _speciesOf(id).IsRare);
            summary.ShopIncome = DayIncome.Shop(summary.Visitors, summary.Satisfaction, services.Shops, _level.Level, _level.IsMaxLevel,
                species.Count, rare, _economy);
            summary.SnackIncome = DayIncome.Snacks(summary.Visitors, services.FoodStalls, _level.Level, _economy);
            summary.AntlerIncome = AntlerIncome(summary.Day);
            _wallet.Add(summary.Income);
            summary.FreeRations = EatForage();
            summary.RationCost = DayIncome.Rations(_animals, _speciesOf, season, _animalSettings, _economy, summary.FreeRations,
                _neighbors.RationDiscount);
            summary.RationsPaid = _wallet.TrySpend(summary.RationCost);
        }

        // Sin raciones pagadas comen comida básica, salvo a los que les tocaron las bayas y frutas. Se nota al día siguiente
        // (decisiones.md, 8), en NeedsRules.Happiness.
        private void MarkBasicFood(DaySummary summary, Season season)
        {
            foreach (var animal in _animals) animal.ateBasicFood = !summary.RationsPaid;
            if (summary.RationsPaid) return;
            foreach (var animal in DayIncome.FedByForage(_animals, _speciesOf, season, _animalSettings, _economy, summary.FreeRations))
                animal.ateBasicFood = false;
        }

        // El último día del invierno cada ciervo macho adulto alojado bota sus astas (decisiones.md, 13), que se venden en la tienda.
        // Sale del día y no de la estación recibida, así no se paga en otro día aunque las dos no coincidan.
        private int AntlerIncome(int day)
        {
            if (day % GameClock.DaysPerYear != 0 || _level.Level < _economy.antlerLevel) return 0;
            return _animals.Count(a => IsHoused(a) && a.sex == Sex.Male && _speciesOf(a.speciesId).DropsAntlers && BreedingRules.IsAdult(a, _speciesOf(a.speciesId)))
                * _economy.antlerPrice;
        }

        // Días felices, partos, preñeces y crecimiento. La comida básica de anoche ya viene en la felicidad (a lo más normal).
        private void Breed(DaySummary summary, Season season, Random random)
        {
            var nextId = _animals.Count == 0 ? 1 : _animals.Max(a => a.id) + 1;
            foreach (var animal in _animals)
            {
                var happy = _happiness.TryGetValue(animal.id, out var h) && !animal.isSick
                    && NeedsRules.MoodFor(h, false, _animalSettings) == Mood.Happy;
                BreedingRules.EndDayMood(animal, happy);
            }

            foreach (var animal in _animals.ToList())
            {
                var species = _speciesOf(animal.speciesId);
                BreedingRules.Grow(animal, species, 1f, _animalSettings);
                if (animal.sex != Sex.Female) continue;
                // Las otras hembras preñadas del recinto tienen su lugar reservado: esta camada no puede ocuparlo.
                var free = FreeSpaces(animal) - Mates(animal).Count(m => m.pregnancyDaysLeft > 0);
                var babies = BreedingRules.AdvanceDay(animal, species, Math.Max(0, free), random, () => nextId++, _animalSettings);
                _animals.AddRange(babies);
                summary.Births.AddRange(babies);
                if (animal.enclosureId != 0 && BreedingRules.TryConceive(animal, Mates(animal), species, season, FreeSpaces(animal), random, _animalSettings))
                    summary.Conceptions++;
            }
        }

        // En un recinto que existe; los de la caja de transporte no se ven.
        private bool IsHoused(AnimalState animal) => animal.enclosureId != 0 && _grid.GetPlacement(animal.enclosureId) != null;

        private IEnumerable<AnimalState> Mates(AnimalState animal) =>
            _animals.Where(a => a.id != animal.id && a.enclosureId != 0 && a.enclosureId == animal.enclosureId);

        private int FreeSpaces(AnimalState animal)
        {
            if (animal.enclosureId == 0) return 0;
            return EnclosureRules.FreeSpaces(_grid.GetPlacement(animal.enclosureId), _animals.Count(a => a.enclosureId == animal.enclosureId));
        }
    }
}
