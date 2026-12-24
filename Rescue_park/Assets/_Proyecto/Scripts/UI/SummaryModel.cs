using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Game;
using RescueRanch.Sanctuary;

namespace RescueRanch.UI
{
    /// Lo que muestra el recuento del día (RF-14, maqueta Recuento): la caja, los visitantes con lo que más gustó y lo que
    /// faltó, los animales por ánimo, las metas, el dato del día y lo que viene mañana.
    public sealed class SummaryModel
    {
        /// guion.md, "El dato del recuento del día": empieza en 410 y suma 1 cada 3 días.
        public const int BandidaStart = 410;

        public int Day { get; private set; }
        public int Animals { get; private set; }
        public int Level { get; private set; }
        public List<SummaryRow> Income { get; } = new List<SummaryRow>();
        public List<SummaryRow> Expenses { get; } = new List<SummaryRow>();
        public int Total { get; private set; }
        public int Balance { get; private set; }
        public int Visitors { get; private set; }
        public int Happy { get; private set; }
        public int HappyPercent { get; private set; }
        /// La especie que más gustó, o null si no vino nadie o ningún animal lució.
        public string FavoriteSpeciesId { get; private set; }
        /// El texto de "Lo que más gustó": la especie, que no vino nadie, o que ningún animal estaba feliz para lucirse.
        public string FavoriteKey => FavoriteSpeciesId != null ? $"especie_{FavoriteSpeciesId}" : Visitors == 0 ? "gusto_nadie" : "gusto_ninguno";
        public string MissingKey { get; private set; }
        /// Felices, normales, tristes y enfermos.
        public int[] Moods { get; } = new int[4];
        /// Lo que pasó hoy: clave y dato.
        public List<(string key, object arg)> Events { get; } = new List<(string, object)>();
        public IReadOnlyList<GoalBar> Goals { get; private set; }
        public int FunFact { get; private set; }
        public List<string> Tomorrow { get; } = new List<string>();

        public static SummaryModel From(DaySummary day, SanctuarySession session)
        {
            if (day == null) throw new ArgumentNullException(nameof(day));
            var model = new SummaryModel
            {
                Day = day.Day,
                Animals = session.Animals.Count,
                Level = day.Level,
                Total = day.Income - (day.RationsPaid ? day.RationCost : 0) - day.WagesPaid,
                Balance = day.CoinsAtEnd,
                Visitors = day.Visitors,
                Happy = day.SatisfiedVisitors,
                HappyPercent = day.Visitors == 0 ? 0 : (int)Math.Round(100.0 * day.SatisfiedVisitors / day.Visitors),
                FavoriteSpeciesId = string.IsNullOrEmpty(day.FavoriteSpeciesId) ? null : day.FavoriteSpeciesId,
                MissingKey = $"falta_{day.MissingNeed}",
                Goals = LevelGoals.For(session),
                FunFact = BandidaStart + (day.Day - 1) / 3
            };
            var ticket = session.Content.Levels.Get(day.Level).TicketPrice;
            if (day.TicketIncome > 0) model.Income.Add(new SummaryRow("ingreso_entradas", day.TicketIncome, day.Visitors, ticket));
            if (day.ShopIncome > 0) model.Income.Add(new SummaryRow("ingreso_tienda", day.ShopIncome));
            if (day.SnackIncome > 0) model.Income.Add(new SummaryRow("ingreso_snacks", day.SnackIncome));
            if (day.AntlerIncome > 0) model.Income.Add(new SummaryRow("ingreso_astas", day.AntlerIncome));
            if (!day.RationsPaid) model.Expenses.Add(new SummaryRow("gasto_basica", 0));
            else if (day.RationCost > 0) model.Expenses.Add(new SummaryRow("gasto_raciones", -day.RationCost));
            if (day.WagesPaid > 0) model.Expenses.Add(new SummaryRow("gasto_sueldos", -day.WagesPaid));

            foreach (var animal in session.Animals) model.Moods[MoodIndex(session.Care.MoodOf(animal))]++;
            if (day.LeveledUp) model.Events.Add(("evento_subio", day.Level));
            if (day.Births.Count > 0) model.Events.Add(("evento_crias", day.Births.Count));
            if (day.Conceptions > 0) model.Events.Add(("evento_preneces", day.Conceptions));
            if (day.SickAnimals > 0) model.Events.Add(("evento_enfermos", day.SickAnimals));
            if (day.LitterOnGround > 0) model.Events.Add(("evento_basura", day.LitterOnGround));
            if (day.WagesPaid < day.WagesDue) model.Events.Add(("evento_sin_sueldos", day.WagesDue));
            if (model.Events.Count == 0) model.Events.Add(("evento_tranquilo", null));
            if (day.LeveledUp) model.Tomorrow.Add("manana_nivel");
            model.Tomorrow.Add("manana_rosa");
            return model;
        }

        /// El número que se ve durante la entrada animada: sube de 0 al valor final, frenando al llegar.
        public static int CountUp(int target, float elapsed, float duration)
        {
            if (duration <= 0f || elapsed >= duration) return target;
            var t = Math.Max(0f, elapsed) / duration;
            var eased = 1f - (1f - t) * (1f - t) * (1f - t);
            return (int)Math.Round(target * eased);
        }

        private static int MoodIndex(Mood mood) =>
            mood switch
            {
                Mood.Happy => 0,
                Mood.Sad => 2,
                Mood.Sick => 3,
                _ => 1
            };
    }
}
