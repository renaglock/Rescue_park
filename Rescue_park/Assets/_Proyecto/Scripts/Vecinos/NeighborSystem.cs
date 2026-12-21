using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Inventory;
using RescueRanch.Sanctuary;

namespace RescueRanch.Neighbors
{
    /// Amistad con Rosa, Ana y Tito (GDD, "Amistad" y "Encargos"): conversar suma 1 punto una vez al día y cumplir un
    /// encargo, 3. Cada vecino pide un encargo a la vez y el siguiente llega a la mañana siguiente; se pueden saltar sin
    /// castigo y nunca dan monedas. Cada corazón trae una recompensa a la mañana siguiente, de a una.
    public class NeighborSystem
    {
        private const int Fields = 5;

        private readonly List<NeighborData> _data;
        private readonly EconomySettings _settings;
        private readonly State[] _state;

        public NeighborSystem(IEnumerable<NeighborData> data, EconomySettings settings)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _data = data.OrderBy(d => d.Neighbor).ToList();
            var count = Enum.GetValues(typeof(Neighbor)).Length;
            if (_data.Count != count || _data.Select(d => d.Neighbor).Distinct().Count() != count)
                throw new ArgumentException("Hace falta un dato por vecino", nameof(data));
            if (_data.Any(d => d.Errands.Count == 0)) throw new ArgumentException("Cada vecino necesita encargos", nameof(data));
            // Sin su regalo, la recompensa 4 fallaría a mitad de la mañana y el regalo se perdería (decisiones.md, 12).
            if (_data.Any(d => string.IsNullOrEmpty(d.ExclusiveItem))) throw new ArgumentException("Cada vecino necesita su regalo exclusivo", nameof(data));
            _state = new State[count];
            for (var i = 0; i < count; i++) _state[i] = new State { HasErrand = true };
        }

        /// El vecino y sus corazones nuevos.
        public event Action<Neighbor, int> HeartsChanged;
        /// Llegó un encargo nuevo a la mañana.
        public event Action<Neighbor, Errand> ErrandArrived;
        /// Llegó la recompensa de ese corazón (1 a 5), por carta o con una visita.
        public event Action<Neighbor, int> RewardArrived;
        /// Con la recompensa del cuarto corazón llega el regalo exclusivo del vecino: el vecino y el id del objeto
        /// (decisiones.md, 12). Quien guarda los regalos lo suma a su inventario.
        public event Action<Neighbor, string> GiftArrived;

        /// La recompensa que trae el regalo exclusivo (GDD: 4 corazones).
        public const int GiftReward = 4;

        public int Points(Neighbor n) => _state[(int)n].Points;
        public int Hearts(Neighbor n) => HeartsFor(Points(n));
        /// Cuántas recompensas ya llegaron (una por corazón).
        public int RewardsDelivered(Neighbor n) => _state[(int)n].Rewards;
        public bool HasErrand(Neighbor n) => _state[(int)n].HasErrand;

        /// El encargo que pide ahora. Después del sexto se repiten pidiendo una cosa más por vuelta (a balancear); los de
        /// hacer algo una vez (encontrar el almuerzo, regatear) siguen siendo una vez.
        public Errand CurrentErrand(Neighbor n)
        {
            var errands = _data[(int)n].Errands;
            var done = _state[(int)n].ErrandsDone;
            var errand = errands[done % errands.Count];
            if (errand.kind == ErrandKind.Deliver || errand.amount > 1) errand.amount += done / errands.Count * _settings.errandRepeatExtra;
            return errand;
        }

        /// Los corazones con esos puntos (5, 12, 21, 32 y 45 en total).
        public int HeartsFor(int points)
        {
            var hearts = 0;
            foreach (var threshold in _settings.heartThresholds)
                if (points >= threshold) hearts++;
            return hearts;
        }

        /// Conversar: +1 la primera vez del día.
        public bool Talk(Neighbor n, int day)
        {
            var state = _state[(int)n];
            if (state.LastTalkDay == day) return false;
            state.LastTalkDay = day;
            AddPoints(n, _settings.talkPoints);
            return true;
        }

        /// Entrega lo que pide un encargo de traer cosas; si no alcanza no saca nada.
        public bool TryDeliver(Neighbor n, Backpack backpack)
        {
            if (backpack == null) throw new ArgumentNullException(nameof(backpack));
            if (!HasErrand(n)) return false;
            var errand = CurrentErrand(n);
            if (errand.kind != ErrandKind.Deliver || !backpack.TryTake(errand.forage, errand.amount)) return false;
            Finish(n, _settings.errandPoints);
            return true;
        }

        /// Otro sistema avisa que el encargo de hacer algo se cumplió.
        public bool CompleteTask(Neighbor n)
        {
            if (!HasErrand(n) || CurrentErrand(n).kind != ErrandKind.Task) return false;
            Finish(n, _settings.errandPoints);
            return true;
        }

        /// Salta el encargo sin castigo: el siguiente llega a la mañana.
        public bool Skip(Neighbor n)
        {
            if (!HasErrand(n)) return false;
            Finish(n, 0);
            return true;
        }

        /// Cada mañana: llegan los encargos pendientes y, de cada vecino, una recompensa si hay alguna por llegar. La del
        /// quinto corazón espera el nivel del parque que pide su escena (NeighborData.FifthHeartLevel).
        public void NewDay(int parkLevel)
        {
            foreach (Neighbor n in Enum.GetValues(typeof(Neighbor)))
            {
                var state = _state[(int)n];
                if (!state.HasErrand)
                {
                    state.HasErrand = true;
                    ErrandArrived?.Invoke(n, CurrentErrand(n));
                }

                if (state.Rewards < Hearts(n) && (state.Rewards < 4 || parkLevel >= _data[(int)n].FifthHeartLevel))
                {
                    state.Rewards++;
                    RewardArrived?.Invoke(n, state.Rewards);
                    if (state.Rewards == GiftReward) GiftArrived?.Invoke(n, _data[(int)n].ExclusiveItem);
                }
            }
        }

        // Los beneficios valen desde la mañana en que llega la recompensa del tercer corazón, no la noche en que se gana.
        /// Tito con 3 corazones: la comida de los animales cuesta 20 % menos (economia.csv).
        public float RationDiscount => RewardsDelivered(Neighbor.Tito) >= 3 ? _settings.titoRationDiscount : 0f;
        /// Ana con 3 corazones: las curas en la clínica tardan menos (cuánto, a balancear).
        public float ClinicDaysMultiplier => RewardsDelivered(Neighbor.Ana) >= 3 ? 1f - _settings.anaClinicSpeedup : 1f;
        /// Rosa con 3 corazones: marca en el mapa dónde hay rescates ese día.
        public bool ShowsRescueMarks => RewardsDelivered(Neighbor.Rosa) >= 3;

        /// El estado para el guardado: por vecino, puntos, último día de charla, encargos hechos, si hay encargo y recompensas.
        public int[] ToArray() => _state.SelectMany(s => new[] { s.Points, s.LastTalkDay, s.ErrandsDone, s.HasErrand ? 1 : 0, s.Rewards }).ToArray();

        /// Carga lo guardado; sin datos (partida vieja) empieza de cero. Devuelve cuántos valores se corrigieron.
        public int Load(int[] saved)
        {
            for (var i = 0; i < _state.Length; i++) _state[i] = new State { HasErrand = true };
            if (saved == null || saved.Length == 0) return 0;
            var repaired = saved.Length == _state.Length * Fields ? 0 : 1;
            for (var i = 0; i < _state.Length && (i + 1) * Fields <= saved.Length; i++)
            {
                var at = i * Fields;
                var state = _state[i];
                state.Points = Math.Max(0, saved[at]);
                state.LastTalkDay = saved[at + 1];
                state.ErrandsDone = Math.Max(0, saved[at + 2]);
                state.HasErrand = saved[at + 3] != 0;
                state.Rewards = Math.Max(0, Math.Min(HeartsFor(state.Points), saved[at + 4]));
                if (state.Points != saved[at] || state.ErrandsDone != saved[at + 2] || state.Rewards != saved[at + 4]) repaired++;
            }

            return repaired;
        }

        private void Finish(Neighbor n, int points)
        {
            var state = _state[(int)n];
            state.HasErrand = false;
            state.ErrandsDone++;
            AddPoints(n, points);
        }

        private void AddPoints(Neighbor n, int points)
        {
            var before = Hearts(n);
            _state[(int)n].Points += points;
            var after = Hearts(n);
            if (after != before) HeartsChanged?.Invoke(n, after);
        }

        private sealed class State
        {
            public int Points;
            // 0 = nunca conversaron (los días empiezan en 1).
            public int LastTalkDay;
            public int ErrandsDone;
            public bool HasErrand;
            public int Rewards;
        }
    }
}
