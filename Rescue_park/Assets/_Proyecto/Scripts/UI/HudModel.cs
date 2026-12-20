using System.Collections.Generic;
using RescueRanch.Game;

namespace RescueRanch.UI
{
    /// Lo que muestra el HUD en este momento (maquetas Main y Movil): día, estación, hora con sol o luna, monedas, atractivo,
    /// nivel con sus metas y el aviso de la hora de dormir.
    public sealed class HudModel
    {
        public int Day { get; private set; }
        /// La clave de la estación en la tabla UI.
        public string SeasonKey { get; private set; }
        public string Clock { get; private set; }
        /// De noche se ve la luna (desde la hora de dormir hasta el amanecer).
        public bool Night { get; private set; }
        public string Coins { get; private set; }
        public int Attractiveness { get; private set; }
        public int Level { get; private set; }
        /// La clave del nombre del nivel.
        public string LevelKey => $"nivel_{Level}";
        public IReadOnlyList<GoalBar> Goals { get; private set; }
        /// El avance hacia el nivel siguiente, de 0 a 1.
        public float LevelProgress { get; private set; }
        /// Si ya se puede dormir (decisiones.md, 17).
        public bool CanSleep { get; private set; }

        public static HudModel From(SanctuarySession session)
        {
            var goals = LevelGoals.For(session);
            return new HudModel
            {
                Day = session.Clock.Day,
                SeasonKey = $"estacion_{session.Clock.Season}",
                Clock = TextFormat.Clock(session.Clock.SecondsIntoDay),
                Night = session.CanSleepNow,
                Coins = TextFormat.Thousands(session.Wallet.Coins),
                Attractiveness = (int)System.Math.Round(session.Today?.Attractiveness ?? 0f),
                Level = session.Level.Level,
                Goals = goals,
                LevelProgress = LevelGoals.Progress(goals),
                CanSleep = session.CanSleepNow
            };
        }

        /// Una de las frases de la cama antes de la hora de dormir, distinta cada vez que se intenta (decisiones.md, 17).
        public static string TooEarlyKey(int attempt) => $"cama_temprano_{attempt % 3 + 1}";
    }
}
