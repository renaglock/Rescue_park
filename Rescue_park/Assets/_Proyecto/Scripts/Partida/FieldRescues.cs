using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Missions;

namespace RescueRanch.Game
{
    /// Los rescates de afuera: los del día, que se sortean cada mañana, y los de las misiones abiertas. Al soltarlo, el animal
    /// viaja en la caja de transporte (un animal sin recinto; lleva uno a la vez) hasta que House le encuentra lugar.
    public sealed class FieldRescues
    {
        private const int MinLitter = 3;
        private const int MaxLitter = 5;
        private const int StormPieces = 3;

        // shortcut: huellas y animal tímido llegan con la selva, que los estrena en sus misiones 5 y 6.
        private static readonly RescueType[] Playable = { RescueType.NetOrFence, RescueType.Litter, RescueType.Storm };

        private readonly SanctuarySession _session;
        private readonly List<RescueSite> _sites = new List<RescueSite>();
        private readonly HashSet<int> _lettersRead = new HashSet<int>();

        internal FieldRescues(SanctuarySession session, int savedDay, List<RescueSite> saved)
        {
            _session = session;
            if (savedDay == session.Clock.Day) Load(saved);
            else Roll(session.Clock.Day);
            AddMissionSites();
            session.Clock.DayChanged += OnDayChanged;
            session.Missions.MissionOpened += _ => AddMissionSites();
        }

        /// Cambió la lista: empezó otro día o se abrió una misión.
        public event Action Changed;

        /// Los que todavía esperan en esa zona.
        public IEnumerable<RescueSite> In(Zone zone) => _sites.Where(s => !s.done && _session.Content.Species(s.speciesId).Zone == zone);

        /// Los del día, también los que ya se hicieron, para el guardado.
        internal List<RescueSite> Daily => _sites.Where(s => s.mission == 0).ToList();

        /// El animal que va en la caja de transporte, o null.
        public AnimalState Boxed
        {
            get
            {
                // Sin LINQ: la escena lo mira en cada cuadro.
                for (var i = 0; i < _session.Animals.Count; i++)
                    if (_session.Animals[i].enclosureId == 0) return _session.Animals[i];
                return null;
            }
        }

        /// La misión que espera que el jugador salga y cuya carta no se leyó en esta sesión, o null. La marca como leída.
        public MissionData TakeLetter()
        {
            for (var i = 0; i < _session.Missions.Missions.Count; i++)
                if (IsWaiting(_session.Missions.Missions[i]) && _lettersRead.Add(_session.Missions.Missions[i].Number)) return _session.Missions.Missions[i];
            return null;
        }

        /// Si la misión está abierta y su animal todavía no aparece.
        public bool IsWaiting(MissionData mission) =>
            _session.Missions.IsOpen(mission.Number) && mission.Steps[_session.Missions.Step(mission.Number)].kind == MissionStepKind.Find;

        /// El jugador llegó hasta el animal. true la primera vez.
        public bool Find(RescueSite site)
        {
            if (site == null) throw new ArgumentNullException(nameof(site));
            if (site.found) return false;
            site.found = true;
            if (site.mission != 0 && IsWaiting(_session.Missions.Get(site.mission))) _session.Missions.Advance(site.mission);
            return true;
        }

        /// Si ya se despejó el paso que cierra la misión de la tormenta de esa zona.
        public bool PassageOpen(Zone zone)
        {
            var storm = _session.Missions.Missions.FirstOrDefault(m => m.Zone == zone && m.RescueType == RescueType.Storm);
            return storm == null || _session.Missions.IsCompleted(storm.Number)
                || (_session.Missions.IsOpen(storm.Number) && CurrentStep(storm.Number).kind == MissionStepKind.Bring);
        }

        /// Ayuda una vez. No se puede fallar; con la caja ocupada no pasa nada y el animal espera.
        public RescueWork Work(RescueSite site)
        {
            if (site == null) throw new ArgumentNullException(nameof(site));
            if (site.done) throw new ArgumentException("Ese animal ya está libre", nameof(site));
            if (Boxed != null) return RescueWork.BoxFull;
            Find(site);
            site.progress++;
            var last = site.progress >= site.goal;
            if (site.mission != 0) AdvanceMission(site, last);
            if (!last) return RescueWork.Progress;
            site.done = true;
            _session.PutInBox(NewAnimal(site));
            return RescueWork.Freed;
        }

        /// Lleva al animal de la caja a un recinto con lugar, y con eso termina su misión. false si no hay dónde: sigue en la caja.
        public bool House() => House(out _);

        /// finished: la misión que terminó con esto, o null.
        public bool House(out MissionData finished)
        {
            finished = null;
            var animal = Boxed;
            if (animal == null || _session.Welcome(animal) != RescueOutcome.Housed) return false;
            finished = _session.Missions.Missions.FirstOrDefault(m => m.SpeciesId == animal.speciesId && _session.Missions.IsOpen(m.Number)
                && m.Steps[_session.Missions.Step(m.Number)].kind == MissionStepKind.Bring);
            if (finished != null) _session.Missions.Advance(finished.Number);
            return true;
        }

        // El paso "liberar" cuenta cada ayuda si su cantidad es mayor que 1 (las 5 basuras); si no, se cumple con la última.
        private void AdvanceMission(RescueSite site, bool last)
        {
            if (last || CurrentStep(site.mission).amount > 1) _session.Missions.Advance(site.mission);
        }

        private MissionStep CurrentStep(int number) => _session.Missions.Get(number).Steps[_session.Missions.Step(number)];

        private AnimalState NewAnimal(RescueSite site)
        {
            var species = _session.Content.Species(site.speciesId);
            var id = _session.Animals.Select(a => a.id).DefaultIfEmpty(0).Max() + 1;
            var animal = RescueRules.NewAnimal(id, species, new Random(_session.Clock.Day * 31 + id));
            animal.food = animal.water = _session.Content.Animals.rescuedNeeds;
            if (site.mission == 0) return animal;
            var mission = _session.Missions.Get(site.mission);
            if (!string.IsNullOrEmpty(mission.AnimalName)) (animal.name, animal.sex) = (mission.AnimalName, mission.AnimalSex);
            return animal;
        }

        private void OnDayChanged(int day)
        {
            Roll(day);
            Changed?.Invoke();
        }

        private void AddMissionSites()
        {
            foreach (var mission in _session.Missions.Missions)
            {
                if (!_session.Missions.IsOpen(mission.Number) || _sites.Any(s => s.mission == mission.Number)) continue;
                var step = CurrentStep(mission.Number);
                if (step.kind == MissionStepKind.Bring) continue;
                var amount = mission.Steps.First(s => s.kind == MissionStepKind.Free).amount;
                _sites.Add(new RescueSite
                {
                    speciesId = mission.SpeciesId,
                    type = mission.RescueType,
                    mission = mission.Number,
                    goal = amount,
                    progress = step.kind == MissionStepKind.Free ? _session.Missions.StepProgress(mission.Number) : 0
                });
            }

            Changed?.Invoke();
        }

        // La semilla es el día: el sorteo no cambia al salir y volver a entrar.
        private void Roll(int day)
        {
            _sites.RemoveAll(s => s.mission == 0);
            var (content, random) = (_session.Content, new Random(day * 7919));
            var unlocked = content.AllSpecies.Where(s => _session.Level.IsSpeciesUnlocked(s.Id)).ToList();
            var inPark = new HashSet<string>(_session.Animals.Select(a => a.speciesId));
            var needed = content.Levels.Get(content.Levels.MaxLevel).RequiredJungleAnimals;
            // GDD: un tipo aparece solo después de la misión que lo estrena.
            var types = Playable.Where(t => _session.Missions.Missions.Any(m => m.RescueType == t && _session.Missions.IsCompleted(m.Number))).ToList();
            if (types.Count == 0) return;
            for (var i = RescueRules.RescuesToday(day, random, content.Economy); i > 0; i--)
            {
                var species = RescueRules.PickSpecies(unlocked, inPark, _session.JungleAnimals, needed, _session.Clock.Season, random, content.Economy);
                if (species == null) return;
                inPark.Add(species.Id);
                var type = types[random.Next(types.Count)];
                var goal = type == RescueType.Litter ? random.Next(MinLitter, MaxLitter + 1) : type == RescueType.Storm ? StormPieces : 1;
                _sites.Add(new RescueSite { speciesId = species.Id, type = type, goal = goal });
            }
        }

        // Lo que no cuadra se descarta: ese rescate no aparece hoy, y mañana hay otros.
        private void Load(List<RescueSite> saved)
        {
            foreach (var site in saved)
                if (site != null && site.mission == 0 && _session.Content.HasSpecies(site.speciesId) && Playable.Contains(site.type)
                    && site.goal >= 1 && site.goal <= MaxLitter && site.progress >= 0 && (site.done || site.progress < site.goal)) _sites.Add(site);
        }
    }
}
