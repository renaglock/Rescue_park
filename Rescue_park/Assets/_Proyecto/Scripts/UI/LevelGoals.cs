using System.Collections.Generic;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Game;
using RescueRanch.Sanctuary;

namespace RescueRanch.UI
{
    /// Las metas del nivel siguiente con su avance: lo que piden el HUD y el recuento (RF-14).
    public static class LevelGoals
    {
        /// Vacío en el nivel más alto.
        public static List<GoalBar> For(SanctuarySession session)
        {
            var level = session.Level;
            var bars = new List<GoalBar>();
            if (level.IsMaxLevel) return bars;
            var next = session.Content.Levels.Get(level.Level + 1);
            // Como en LevelProgress.MissingGoals: solo cuentan los alojados en un recinto.
            var housed = session.Animals.Where(a => a.enclosureId != 0).ToList();
            bars.Add(new GoalBar(LevelGoal.Animals, housed.Count, next.RequiredAnimals));
            bars.Add(new GoalBar(LevelGoal.SatisfiedVisitors, level.SatisfiedVisitors, next.RequiredSatisfiedVisitors));
            if (next.RequiredDaysWithoutSick > 0) bars.Add(new GoalBar(LevelGoal.DaysWithoutSick, level.DaysWithoutSick, next.RequiredDaysWithoutSick));
            if (next.RequiredSpecies.Count > 0)
                bars.Add(new GoalBar(LevelGoal.RequiredSpecies, next.RequiredSpecies.Count(id => housed.Any(a => a.speciesId == id)), next.RequiredSpecies.Count));
            if (next.RequiredJungleAnimals > 0)
                bars.Add(new GoalBar(LevelGoal.JungleAnimals, housed.Count(a => session.Content.Species(a.speciesId).Zone == Zone.Jungle),
                    next.RequiredJungleAnimals));
            return bars;
        }

        /// El avance total hacia el nivel siguiente (la barra única del HUD móvil): el promedio de las metas.
        public static float Progress(IReadOnlyList<GoalBar> bars) => bars.Count == 0 ? 1f : bars.Average(b => b.Fill);
    }
}
