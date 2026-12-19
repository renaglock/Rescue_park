using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Core;

namespace RescueRanch.Sanctuary
{
    /// Empleados desde la Reserva: se contratan y despiden, cobran su sueldo cada mañana y, si no hay monedas, ese día
    /// no viene ninguno y vuelven solos cuando las hay (economia.csv). Cuidador y limpiador atienden cada uno 6 recintos
    /// (los de id más bajo entre los que necesitan algo); el conserje, la basura de unos 150 visitantes.
    public class EmployeeSystem
    {
        private static readonly int Kinds = Enum.GetValues(typeof(Staff)).Length;

        private readonly EconomySettings _settings;
        private readonly int[] _count = new int[Kinds];
        // Los que cobraron esta mañana: solo ellos trabajan hoy, así quien se contrata después del pago empieza mañana.
        private readonly int[] _paid = new int[Kinds];

        public EmployeeSystem(EconomySettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// Si hoy vino alguien (se pagaron los sueldos esta mañana).
        public bool PresentToday => _paid.Any(n => n > 0);

        /// Cuántos de ese tipo están contratados.
        public int Count(Staff kind) => _count[(int)kind];

        /// Cuántos de ese tipo trabajan hoy: los que cobraron esta mañana y siguen contratados.
        public int Working(Staff kind) => Math.Min(_paid[(int)kind], Count(kind));

        /// Lo que cobran todos juntos al día.
        public int Wages => Count(Staff.Keeper) * _settings.keeperWage + Count(Staff.Cleaner) * _settings.cleanerWage
            + Count(Staff.Janitor) * _settings.janitorWage;

        /// Contrata uno; solo en la Reserva. Contratar no cuesta: se paga el sueldo desde la mañana siguiente.
        public bool Hire(Staff kind, LevelProgress level)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            if (!level.IsMaxLevel || Count(kind) >= _settings.maxEmployeesPerKind) return false;
            _count[(int)kind]++;
            return true;
        }

        /// Despide a uno, que se va enseguida; el sueldo de hoy no se devuelve.
        public bool Fire(Staff kind)
        {
            if (Count(kind) == 0) return false;
            _count[(int)kind]--;
            return true;
        }

        /// Cada mañana: cobran todos o no viene ninguno. Devuelve lo pagado.
        public int PayDay(Wallet wallet)
        {
            if (wallet == null) throw new ArgumentNullException(nameof(wallet));
            var wages = Wages;
            var paid = wages > 0 && wallet.TrySpend(wages);
            for (var i = 0; i < Kinds; i++) _paid[i] = paid ? _count[i] : 0;
            return paid ? wages : 0;
        }

        /// El trabajo del día; se llama una vez cada mañana, después de PayDay (con 50 a 60 por día, las barras llenas
        /// no se vacían antes de la noche). Cada cuidador llena las barras de 6 recintos con animales y cada limpiador
        /// saca las heces de 6 recintos sucios, los de id más bajo primero: un recinto vacío o limpio no ocupa cupo.
        /// Devuelve cuántos animales y recintos atendieron.
        public (int animals, int enclosures) Work(IEnumerable<AnimalState> animals, CleaningSystem cleaning)
        {
            if (animals == null) throw new ArgumentNullException(nameof(animals));
            if (cleaning == null) throw new ArgumentNullException(nameof(cleaning));
            // La caja de transporte (recinto 0) no es un recinto, y en la clínica los cuida la clínica.
            var cared = animals.Where(a => a.enclosureId != 0 && !a.inClinic).ToList();
            var keeperZone = new HashSet<int>(cared.Select(a => a.enclosureId).Distinct().OrderBy(id => id)
                .Take(Working(Staff.Keeper) * _settings.enclosuresPerKeeper));
            cared.RemoveAll(a => !keeperZone.Contains(a.enclosureId));
            foreach (var animal in cared) animal.food = animal.water = animal.fun = NeedsRules.Max;

            var cleaned = cleaning.AllPoops.Where(p => p.Value > 0).Select(p => p.Key).OrderBy(id => id)
                .Take(Working(Staff.Cleaner) * _settings.enclosuresPerCleaner).ToList();
            foreach (var id in cleaned) cleaning.SetPoops(id, 0);
            return (cared.Count, cleaned.Count);
        }

        /// La basura que recoge el conserje de la que tiran los visitantes del día.
        public int LitterCleared(int visitors, int litter)
        {
            if (visitors < 0 || litter < 0) throw new ArgumentOutOfRangeException(nameof(visitors));
            if (visitors == 0) return 0;
            var share = Math.Min(1f, Working(Staff.Janitor) * _settings.visitorsPerJanitor / (float)visitors);
            return (int)Math.Round(litter * share);
        }

        /// Por tipo, cuántos hay, y después cuántos cobraron esta mañana.
        public int[] ToArray() => _count.Concat(_paid).ToArray();

        /// Devuelve cuántos valores se corrigieron.
        public int Load(int[] saved)
        {
            Array.Clear(_count, 0, Kinds);
            Array.Clear(_paid, 0, Kinds);
            if (saved == null || saved.Length == 0) return 0;
            var repaired = saved.Length == 2 * Kinds ? 0 : 1;
            // Primero los contratados (hasta el tope) y después los que cobraron (nunca más que los contratados).
            for (var i = 0; i < Math.Min(saved.Length, 2 * Kinds); i++)
            {
                var kind = i % Kinds;
                var value = Math.Max(0, Math.Min(i < Kinds ? _settings.maxEmployeesPerKind : _count[kind], saved[i]));
                if (value != saved[i]) repaired++;
                (i < Kinds ? _count : _paid)[kind] = value;
            }

            return repaired;
        }
    }
}
