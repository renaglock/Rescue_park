using System;
using System.Collections.Generic;
using RescueRanch.Animals;

namespace RescueRanch.Saving
{
    // La partida completa en un solo JSON. Al cambiar el formato, sube CurrentVersion y migra las partidas viejas en SaveGame.FromJson.
    // Campos públicos para que JsonUtility los serialice.
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        // Empieza en 0 para que un JSON sin versión se rechace; Capture pone CurrentVersion.
        public int version;
        public int coins;
        public int day;
        public double secondsIntoDay;
        public int gridWidth;
        public int gridHeight;
        public List<PlacedItemSave> placements = new List<PlacedItemSave>();
        public List<PoopSave> poops = new List<PoopSave>();
        // Solo el estado propio de cada animal; los datos de la especie se buscan por speciesId.
        public List<AnimalState> animals = new List<AnimalState>();
    }
}
