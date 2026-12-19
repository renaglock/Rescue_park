using System.Collections.Generic;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Sanctuary;

namespace RescueRanch.Saving
{
    // Los sistemas armados desde una partida guardada.
    public class LoadedGame
    {
        public Wallet Wallet;
        public GameClock Clock;
        public ParkGrid Grid;
        public CleaningSystem Cleaning;
        public List<AnimalState> Animals;
        /// Nivel y metas; null si Restore no recibió la tabla de niveles.
        public LevelProgress Progress;
        // Lo que no cuadraba y se reparó al cargar (texto de depuración, no para el jugador).
        public List<string> Repairs = new List<string>();
    }
}
