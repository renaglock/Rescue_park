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

        // Lo que dice Rosa si Copito se queda sin recinto. Va aparte: solo vale mientras falte.
        private const string NoPen = "no_pen";

        // Lo que dice Rosa al empezar cada paso. La llegada, el rescate y el primer recinto los cuenta la misión.
        private static readonly (FirstDayStep step, string moment)[] Stories =
        {
            (FirstDayStep.Visitors, "cared"), (FirstDayStep.Build, "visitors"), (FirstDayStep.Sleep, "night")
        };

        private readonly SanctuarySession _session;
        private readonly HashSet<string> _told = new HashSet<string>();
        private bool _cared, _visited, _built, _over;
        // Si queda algún recinto; null cuando cambió lo construido y hay que volver a mirar.
        private bool? _hasPen;

        internal FirstDay(SanctuarySession session)
        {
            _session = session;
            session.Editor.ItemPlaced += _ => _built = true;
            session.Editor.ItemPlaced += _ => _hasPen = null;
            session.Editor.ItemRemoved += _ => _hasPen = null;
            _over = session.Clock.Day != 1 && session.Missions.IsCompleted(Mission);
            // Si ya vinieron visitantes es que ese paso pasó, aunque a Copito le haya dado hambre otra vez.
            _cared = session.Crowd.EnteredToday > 0;
            // Los números siguen a los de la partida nueva: así cuenta aunque haya quitado algo.
            var given = NewGameData.Build(new NewGameOptions()).placements.Count;
            _built = session.Grid.Placements.Any(p => p.Id > given);
            if (Refresh() == FirstDayStep.NeedsPen) _told.Add(NoPen);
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
            if (Step == FirstDayStep.NeedsPen) return _told.Add(NoPen) ? NoPen : null;
            foreach (var (_, moment) in Stories)
                if (HasHappened(moment) && _told.Add(moment)) return moment;
            return null;
        }

        /// Lo último que contó, para repetirlo si el jugador le habla: "letter", "home" o un momento de TakeStory.
        public string LastStory
        {
            get
            {
                if (Step == FirstDayStep.NeedsPen) return NoPen;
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
            // Solo el primer animal: a los que lleguen después no los guía.
            var boxed = _session.Rescues.Boxed;
            if (boxed != null && boxed == _session.Animals[0]) return HasPen() ? FirstDayStep.Return : FirstDayStep.NeedsPen;
            if (!completed) return FirstDayStep.Rescue;
            _cared |= Needs() == null;
            _visited |= _cared && _session.Crowd.EnteredToday > 0;
            if (_session.CanSleepNow) return FirstDayStep.Sleep;
            if (!_cared) return FirstDayStep.Care;
            if (!_visited) return FirstDayStep.Visitors;
            return _built ? FirstDayStep.Free : FirstDayStep.Build;
        }

        private bool HasPen() => _hasPen ??= _session.Grid.Placements.Any(p => p.Item.Kind == Sanctuary.ItemKind.Enclosure);

        /// El primer animal alojado que pide algo, o null si están todos bien.
        public Animals.AnimalState Needs()
        {
            for (var i = 0; i < _session.Animals.Count; i++)
                if (_session.Animals[i].enclosureId != 0 && _session.Care.NeedOf(_session.Animals[i]) != Animals.AnimalNeed.None) return _session.Animals[i];
            return null;
        }
    }
}
