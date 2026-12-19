using System;

namespace RescueRanch.Core
{
    // Reloj del juego: un día dura 15 minutos reales, un año 28 días y 4 estaciones de 7.
    // Se pausa en el modo edición. Un MonoBehaviour le pasa Time.deltaTime en Tick.
    public class GameClock
    {
        public const float SecondsPerDay = 15 * 60;
        public const float SecondsPerHour = SecondsPerDay / 24;
        public const int DaysPerSeason = 7;
        public const int SeasonsPerYear = 4;
        public const int DaysPerYear = DaysPerSeason * SeasonsPerYear;

        // Se publica en cada Tick (y una vez más por cada borde de hora que cruza), con los días de juego que pasaron.
        // Las necesidades, la limpieza y la enfermedad avanzan con este evento.
        public event Action<float> Advanced;
        public event Action<int> HourChanged;
        public event Action<int> DayChanged;
        public event Action<Season> SeasonChanged;

        private double _secondsIntoDay;

        public GameClock(int day = 1, double secondsIntoDay = 0)
        {
            if (day < 1) throw new ArgumentOutOfRangeException(nameof(day));
            if (secondsIntoDay < 0 || secondsIntoDay >= SecondsPerDay) throw new ArgumentOutOfRangeException(nameof(secondsIntoDay));
            Day = day;
            _secondsIntoDay = secondsIntoDay;
            Hour = (int)(secondsIntoDay / SecondsPerHour);
        }

        public bool IsPaused { get; set; }
        public int Day { get; private set; }
        public int Hour { get; private set; }
        public double SecondsIntoDay => _secondsIntoDay;
        public float DayProgress => (float)(_secondsIntoDay / SecondsPerDay);
        public Season Season => SeasonOf(Day);
        /// La estación de cualquier día (empieza en 1).
        public static Season SeasonOf(int day) => (Season)((day - 1) / DaysPerSeason % SeasonsPerYear);
        public int DayOfSeason => (Day - 1) % DaysPerSeason + 1;
        public int Year => (Day - 1) / DaysPerYear + 1;

        /// Segundos reales hasta la próxima vez que el reloj marque esa hora (hoy si aún no llega, si no mañana). Para dormir.
        public double SecondsUntil(float hour)
        {
            if (hour < 0f || hour >= 24f) throw new ArgumentOutOfRangeException(nameof(hour));
            var target = hour * (double)SecondsPerHour;
            var wait = target - _secondsIntoDay;
            return wait > 0 ? wait : wait + SecondsPerDay;
        }

        // En double para que dormir hasta una hora exacta llegue justo a esa hora (un float puede quedar unos µs antes).
        public void Tick(double realSeconds)
        {
            if (IsPaused || realSeconds <= 0) return;
            double remaining = realSeconds;
            while (remaining > 0)
            {
                var nextHour = Hour + 1;
                var toBoundary = nextHour * (double)SecondsPerHour - _secondsIntoDay;
                if (remaining < toBoundary)
                {
                    _secondsIntoDay += remaining;
                    Advanced?.Invoke((float)(remaining / SecondsPerDay));
                    return;
                }

                // Se fija el tiempo justo en el borde para no acumular errores de redondeo.
                remaining -= toBoundary;
                _secondsIntoDay = nextHour * (double)SecondsPerHour;
                Advanced?.Invoke((float)(toBoundary / SecondsPerDay));
                if (nextHour < 24)
                {
                    Hour = nextHour;
                    HourChanged?.Invoke(Hour);
                    continue;
                }

                var oldSeason = Season;
                _secondsIntoDay = 0;
                Hour = 0;
                Day++;
                HourChanged?.Invoke(Hour);
                DayChanged?.Invoke(Day);
                if (Season != oldSeason) SeasonChanged?.Invoke(Season);
            }
        }
    }
}
