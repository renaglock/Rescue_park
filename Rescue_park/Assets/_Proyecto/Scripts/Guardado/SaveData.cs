using System;
using System.Collections.Generic;
using RescueRanch.Animals;
using RescueRanch.Missions;

namespace RescueRanch.Saving
{
    // La partida completa en un solo JSON. Al cambiar el formato, sube CurrentVersion y migra las partidas viejas en SaveGame.FromJson.
    // Campos públicos para que JsonUtility los serialice.
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 13;

        // Empieza en 0 para que un JSON sin versión se rechace; Capture pone CurrentVersion.
        public int version;
        public int coins;
        public int day;
        public double secondsIntoDay;
        public int gridWidth;
        public int gridHeight;
        // Desde la versión 2. Las partidas de la versión 1 cargan en el nivel 1. El terreno abierto sale del nivel.
        public int level;
        public int satisfiedVisitors;
        public int daysWithoutSick;
        public List<string> missionSpecies = new List<string>();
        public List<PlacedItemSave> placements = new List<PlacedItemSave>();
        public List<PoopSave> poops = new List<PoopSave>();
        // Solo el estado propio de cada animal; los datos de la especie se buscan por speciesId.
        public List<AnimalState> animals = new List<AnimalState>();
        // Versión 4: la mochila y lo que queda por recolectar hoy, en el orden de Inventory.Forage.
        public int[] backpack = System.Array.Empty<int>();
        public int[] forest = System.Array.Empty<int>();
        public int[] jungle = System.Array.Empty<int>();
        // Versión 5: por misión, el paso y después el progreso del paso (MissionSystem.ToArray).
        public int[] missions = System.Array.Empty<int>();
        // Versión 6: la amistad con los vecinos (NeighborSystem.ToArray).
        public int[] neighbors = System.Array.Empty<int>();
        // Versión 7: las áreas extra (x, y, ancho y alto de cada una) y los empleados (EmployeeSystem.ToArray).
        public int[] extraAreas = System.Array.Empty<int>();
        public int[] employees = System.Array.Empty<int>();
        // Versión 8: AnimalState.ateBasicFood (decisiones.md, 8). Una partida vieja carga con false: nadie comió comida básica.
        // Versión 9: los regalos de amistad sin colocar (GiftInventory.ToArray).
        public string[] gifts = System.Array.Empty<string>();
        // Versión 10: el día que abrió el parque y los visitantes que fijó (DayCycle.OpenDay), para que cargar a mitad del día
        // no los vuelva a contar con el parque cambiado. Una partida vieja tiene 0: el día se abre de nuevo al cargar.
        public int openedDay;
        public int openedVisitors;
        // Versión 11: los rescates del día rescueDay, hechos o no. En una partida vieja se sortean al cargar.
        public int rescueDay;
        public List<RescueSite> rescues = new List<RescueSite>();
        // Versión 12: las casillas del bosque y de la selva donde ya se recogió algo hoy (ForageZone.TakenToArray).
        public int[] forestTaken = System.Array.Empty<int>();
        public int[] jungleTaken = System.Array.Empty<int>();
        // Versión 13: las casillas con basura (LitterSystem.ToArray). Una partida vieja carga con los caminos limpios.
        public int[] litter = System.Array.Empty<int>();
    }
}
