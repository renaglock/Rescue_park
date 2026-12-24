using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace RescueRanch.Sanctuary
{
    /// Los visitantes del día caminando por el parque: entran por la entrada a lo largo del horario, van de un recinto o
    /// servicio a otro solo por los caminos, se detienen a mirar y se van cuando termina su visita. Solo mueve gente:
    /// cuántos vienen lo decide DayCycle.OpenDay y la caja se cierra en DayCycle.CloseDay.
    // shortcut: cada ruta nueva (al elegir destino, unas pocas por segundo con 50 visitantes) crea sus arreglos de búsqueda;
    // si el perfilador en Android muestra basura del GC, ParkPaths pasa a reusar los buffers.
    public class VisitorCrowd
    {
        // La proporción áurea reparte parejo cualquier cantidad de visitantes entre 0 y 1.
        private const float GoldenRatio = 0.618034f;

        private readonly ParkGrid _grid;
        private readonly EconomySettings _settings;
        private readonly List<Visitor> _visitors = new List<Visitor>();
        private readonly List<float> _arrivals = new List<float>();
        private readonly List<PlacedItem> _targets = new List<PlacedItem>();
        private int _nextArrival;
        private Random _random = new Random(0);

        public VisitorCrowd(ParkGrid grid, EconomySettings settings)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            ParkChanged();
        }

        /// Los que están ahora en el parque.
        public IReadOnlyList<Visitor> Visitors => _visitors;
        /// Los que ya entraron hoy.
        public int EnteredToday { get; private set; }
        /// Los que vienen hoy en total.
        public int ExpectedToday => _arrivals.Count;

        /// Reparte la llegada de los visitantes del día entre la apertura y la última hora con tiempo para la visita.
        /// Los que quedaban del día anterior se van. fromHour: si el parque abrió tarde, nadie llegó antes de esa hora.
        public void StartDay(int visitors, Random random, float fromHour = 0f)
        {
            if (visitors < 0) throw new ArgumentOutOfRangeException(nameof(visitors));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            foreach (var visitor in _visitors)
                if (!visitor.IsLeaving) Route(visitor, null);
            _arrivals.Clear();
            _nextArrival = 0;
            EnteredToday = 0;
            var first = Math.Max(_settings.openHour, fromHour);
            var last = Math.Max(first, _settings.closeHour - _settings.visitHours);
            for (var i = 0; i < visitors; i++) _arrivals.Add(first + (float)_random.NextDouble() * (last - first));
            _arrivals.Sort();
        }

        /// hour: la hora del día ahora (con decimales). hours: las horas de juego que pasaron.
        public void Advance(float hour, float hours)
        {
            if (hours < 0f) throw new ArgumentOutOfRangeException(nameof(hours));
            for (; _nextArrival < _arrivals.Count && _arrivals[_nextArrival] <= hour; _nextArrival++)
            {
                EnteredToday++;
                // Al abrir la escena o cargar a mitad del día, las visitas que ya terminaron no aparecen.
                var leaveAt = _arrivals[_nextArrival] + _settings.visitHours;
                if (leaveAt > hour) _visitors.Add(new Visitor(_grid.Entrance, leaveAt, EnteredToday * GoldenRatio % 1f));
            }

            for (var i = _visitors.Count - 1; i >= 0; i--)
                if (Step(_visitors[i], hour, hours)) _visitors.RemoveAt(i);
        }

        /// Se llama cuando cambia el parque: renueva los destinos y las rutas de quienes caminan.
        public void ParkChanged()
        {
            _targets.Clear();
            var reachable = ParkPaths.Reachable(_grid);
            foreach (var placed in _grid.Placements)
                if (ParkPaths.NeedsVisitorAccess(placed.Item) && ParkPaths.HasAccess(_grid, placed, reachable))
                    _targets.Add(placed);
            foreach (var visitor in _visitors)
            {
                if (visitor.Path == null) continue;
                var target = visitor.IsLeaving ? null : _grid.GetPlacement(visitor.TargetId);
                // Si quitaron su destino, elige otro en el próximo paso.
                if (target == null && !visitor.IsLeaving) visitor.Path = null;
                else Route(visitor, target);
            }
        }

        // Devuelve true cuando el visitante salió del parque.
        private bool Step(Visitor visitor, float hour, float hours)
        {
            if (visitor.IsLooking)
            {
                visitor.LookingHours -= hours;
                if (visitor.IsLooking) return false;
                hours = 0f; // el resto de este paso lo pasa eligiendo a dónde ir
            }

            if (visitor.Path == null && !ChooseNext(visitor, hour)) return true; // sin ruta posible: se va
            if (!Walk(visitor, hours * _settings.visitorWalkCellsPerHour)) return false;
            if (visitor.IsLeaving) return true;
            visitor.Path = null;
            visitor.LookingHours = _settings.lookHours;
            return false;
        }

        // Elige el próximo destino y su ruta; false si no hay ninguna posible.
        private bool ChooseNext(Visitor visitor, float hour)
        {
            // La visita incluye la vuelta: va a otro destino solo si le alcanza para ir, mirarlo y volver a la entrada.
            // Si el sorteado queda lejos, prueba con el más cercano; si ninguno alcanza, se va.
            var hoursLeft = visitor.LeaveAtHour - hour - _settings.lookHours;
            var target = _targets.Count == 0 ? null : PickTarget(visitor);
            if (target != null && Trip(visitor, target) >= hoursLeft)
            {
                target = null;
                var shortest = float.MaxValue;
                foreach (var other in _targets)
                {
                    var trip = Trip(visitor, other);
                    if (other.Id != visitor.TargetId && trip < shortest && trip < hoursLeft) (target, shortest) = (other, trip);
                }
            }

            Route(visitor, target);
            // Con la ruta real (los caminos pueden dar vueltas): si no le alcanza para ir, mirar y volver, se va.
            if (target != null && visitor.Path != null && !FitsInTheVisit(visitor.Path, hoursLeft)) Route(visitor, null);
            return visitor.Path != null;
        }

        // Avanza move casillas por su ruta; true si llegó al final.
        private static bool Walk(Visitor visitor, float move)
        {
            while (visitor.PathIndex < visitor.Path.Count)
            {
                var next = (Vector2)visitor.Path[visitor.PathIndex];
                var distance = Vector2.Distance(visitor.Position, next);
                if (distance > move)
                {
                    visitor.Position = Vector2.MoveTowards(visitor.Position, next, move);
                    return false;
                }

                visitor.Position = next;
                move -= distance;
                visitor.PathIndex++;
            }

            return true;
        }

        private bool FitsInTheVisit(List<Vector2Int> path, float hoursLeft)
        {
            var entrance = _grid.Entrance;
            var back = ParkPaths.FindPath(_grid, path[path.Count - 1], (x, y) => Math.Abs(x - entrance.x) + Math.Abs(y - entrance.y) <= 1);
            return back != null && (path.Count + back.Count) / _settings.visitorWalkCellsPerHour < hoursLeft;
        }

        // Horas de ida al destino y de vuelta a la entrada, por la grilla y sin diagonales: lo mínimo que camina.
        private float Trip(Visitor visitor, PlacedItem target)
        {
            var at = new Vector2(target.X, target.Y);
            return (Distance(visitor.Position, at) + Distance(at, _grid.Entrance)) / _settings.visitorWalkCellsPerHour;
        }

        private static float Distance(Vector2 a, Vector2 b) => Math.Abs(a.x - b.x) + Math.Abs(a.y - b.y);

        private PlacedItem PickTarget(Visitor visitor)
        {
            // Otro destino que el que acaba de ver, si hay más de uno.
            var target = _targets[_random.Next(_targets.Count)];
            if (target.Id == visitor.TargetId && _targets.Count > 1) target = _targets[(_targets.IndexOf(target) + 1) % _targets.Count];
            return target;
        }

        // Ruta hasta el destino, o hasta la entrada si target es null. Si no hay ruta, Path queda en null.
        private void Route(Visitor visitor, PlacedItem target)
        {
            var from = Vector2Int.RoundToInt(visitor.Position);
            var entrance = _grid.Entrance;
            visitor.IsLeaving = target == null;
            visitor.TargetId = target?.Id ?? 0;
            visitor.Path = target != null
                ? ParkPaths.PathTo(_grid, from, target)
                : ParkPaths.FindPath(_grid, from, (x, y) => Math.Abs(x - entrance.x) + Math.Abs(y - entrance.y) <= 1);
            visitor.PathIndex = 0;
            if (visitor.Path == null && target != null) Route(visitor, null);
        }
    }
}
