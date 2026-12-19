using System;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Sanctuary;

namespace RescueRanch.Inventory
{
    /// La mochila y las dos zonas de recolección: cada mañana (al cambiar el día) el bosque y la selva se reponen.
    public class ForageSystem
    {
        private readonly GameClock _clock;
        private readonly EconomySettings _settings;

        /// backpack, forest y jungle salen de una partida nueva o de LoadedGame.
        public ForageSystem(GameClock clock, EconomySettings settings, Backpack backpack, ForageZone forest, ForageZone jungle)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Backpack = backpack ?? throw new ArgumentNullException(nameof(backpack));
            Forest = forest ?? throw new ArgumentNullException(nameof(forest));
            Jungle = jungle ?? throw new ArgumentNullException(nameof(jungle));
            if (forest.Zone != Zone.Forest || jungle.Zone != Zone.Jungle) throw new ArgumentException("Las zonas van en orden: bosque y selva");
            _clock.DayChanged += OnDayChanged;
        }

        public Backpack Backpack { get; }
        public ForageZone Forest { get; }
        public ForageZone Jungle { get; }

        /// Repone las dos zonas; al empezar una partida nueva y cada mañana.
        public void ReplenishZones()
        {
            Forest.Replenish(_settings);
            Jungle.Replenish(_settings);
        }

        /// Deja de escuchar al reloj (al descargar la escena).
        public void Detach() => _clock.DayChanged -= OnDayChanged;

        private void OnDayChanged(int day) => ReplenishZones();
    }
}
