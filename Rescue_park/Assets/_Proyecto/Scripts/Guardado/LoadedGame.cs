using System.Collections.Generic;
using RescueRanch.Animals;
using RescueRanch.Core;
using RescueRanch.Inventory;
using RescueRanch.Missions;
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
        public Backpack Backpack;
        public ForageZone Forest;
        public ForageZone Jungle;
        /// El estado de las misiones tal como se guardó; MissionSystem.Load lo valida (necesita las misiones).
        public int[] Missions;
        /// La amistad tal como se guardó; NeighborSystem.Load la valida (necesita los vecinos).
        public int[] Neighbors;
        /// Los empleados tal como se guardaron; EmployeeSystem.Load los valida (necesita los ajustes de la economía).
        public int[] Employees;
        /// La basura de los caminos tal como se guardó; LitterSystem.Load la valida.
        public int[] Litter;
        /// Los regalos de amistad sin colocar, más los que ya no cabían en el parque.
        public GiftInventory Gifts;
        /// El día que ya había abierto el parque; 0 si no es el día del reloj.
        public int OpenedDay;
        /// Los visitantes que fijó ese día al abrir, entre 0 y la capacidad del nivel.
        public int OpenedVisitors;
        /// Los rescates guardados y su día; FieldRescues los valida (necesita las especies).
        public int RescueDay;
        public List<RescueSite> Rescues;
        // Lo que no cuadraba y se reparó al cargar (texto de depuración, no para el jugador).
        public List<string> Repairs = new List<string>();
    }
}
