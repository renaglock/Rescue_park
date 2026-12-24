using System.Collections.Generic;
using System.Linq;

namespace RescueRanch.Game
{
    /// El primer día, guiado por Rosa (docs/guion.md, "Prólogo y misión 1"): en qué paso va y lo que ella dice al llegar a cada uno. Dura
    /// hasta la noche del día 1 o, si el jugador se atrasó, hasta que lleguen los primeros visitantes. No se guarda: al cargar se
    /// deduce de la partida, y lo que ya pasó no se vuelve a contar.
    public sealed class FirstDay
    {
        /// La misión del primer rescate.
        public const int Mission = 1;

        // Lo que dice Rosa al empezar cada paso. La llegada, el rescate y el primer recinto los cuenta la misión.
        private static readonly (FirstDayStep step, string moment)[] Stories =
        {
            (FirstDayStep.Visitors, "cared"), (FirstDayStep.Build, "visitors"), (FirstDayStep.Sleep, "night")
        };

        private readonly SanctuarySession _session;
        private readonly HashSet<string> _told = new HashSet<string>();
        private bool _cared, _visited, _built, _over;

        internal FirstDay(SanctuarySession session)
        {
            _session = session;
            session.Editor.ItemPlaced += _ => _built = true;
            _over = session.Clock.Day != 1 && session.Missions.IsCompleted(Mission);
            // Si ya vinieron visitantes es que ese paso pasó, aunque a Copito le haya dado hambre otra vez.
            _cared = session.Crowd.EnteredToday > 0;
            _built = session.Grid.Placements.Count() > NewGameData.Build(new NewGameOptions()).placements.Count;
            Refresh();
            foreach (var (_, moment) in Stories)
                if (HasHappened(moment)) _told.Add(moment);
        }

        /// En qué paso va, según la última vez que se miró.
        public FirstDayStep Step { get; private set; }

        /// Vuelve a mirar la partida. Lo cumplido no se deshace: si a Copito le da hambre otra vez, el día sigue.
        public FirstDayStep Refresh() => Step = Find();

        /// Lo próximo que Rosa tiene que contar, o null. Lo da una sola vez y en orden.
        public string TakeStory()
        {
            if (Step == FirstDayStep.None) return null;
            foreach (var (_, moment) in Stories)
                if (HasHappened(moment) && _told.Add(moment)) return moment;
            return null;
        }

        /// Lo último que contó, para repetirlo si el jugador le habla: "letter", "home" o un momento de TakeStory.
        public string LastStory
        {
            get
            {
                for (var i = Stories.Length - 1; i >= 0; i--)
                    if (_told.Contains(Stories[i].moment)) return Stories[i].moment;
                return Step < FirstDayStep.Care ? "letter" : "home";
            }
        }

        private bool HasHappened(string moment) => moment switch
        {
            "cared" => _cared,
            "visitors" => _visited,
            _ => Step == FirstDayStep.Sleep
        };

        private FirstDayStep Find()
        {
            var completed = _session.Missions.IsCompleted(Mission);
            _over |= _session.Clock.Day != 1 && completed && _told.Contains("visitors");
            if (_over) return FirstDayStep.None;
            if (_session.Rescues.Boxed != null) return FirstDayStep.Return;
            if (!completed) return FirstDayStep.Rescue;
            _cared |= Needs() == null;
            _visited |= _cared && _session.Crowd.EnteredToday > 0;
            if (_session.CanSleepNow) return FirstDayStep.Sleep;
            if (!_cared) return FirstDayStep.Care;
            if (!_visited) return FirstDayStep.Visitors;
            return _built ? FirstDayStep.Free : FirstDayStep.Build;
        }

        /// El primer animal que pide algo, o null si están todos bien.
        public Animals.AnimalState Needs()
        {
            for (var i = 0; i < _session.Animals.Count; i++)
                if (_session.Care.NeedOf(_session.Animals[i]) != Animals.AnimalNeed.None) return _session.Animals[i];
            return null;
        }
    }
}
