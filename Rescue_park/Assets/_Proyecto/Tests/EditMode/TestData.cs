using System.IO;
using UnityEngine;

namespace RescueRanch.Tests
{
    // Lee los CSV de docs/datos, que viven fuera del proyecto de Unity.
    public static class TestData
    {
        private static RescueRanch.Sanctuary.LevelTable _levels;

        /// Tabla de niveles con los valores de economia.csv, compartida por las pruebas (no se modifica).
        public static RescueRanch.Sanctuary.LevelTable Levels => _levels != null ? _levels : _levels = RescueRanch.Sanctuary.LevelTable.CreateDefault();

        /// Progreso en la Reserva: todo el terreno abierto, para las pruebas que no tratan de niveles.
        private static RescueRanch.Missions.MissionSystem _missions;

        /// Un sistema de misiones con las 6 del GDD, sin abrir; compartido (las pruebas que lo cambian crean el suyo).
        public static RescueRanch.Missions.MissionSystem Missions =>
            _missions ??= new RescueRanch.Missions.MissionSystem(RescueRanch.Missions.MissionData.CreateDefaults());

        private static RescueRanch.Neighbors.NeighborSystem _neighbors;

        /// Vecinos sin amistad todavía; compartido y sin cambios (las pruebas que lo cambian crean el suyo).
        public static RescueRanch.Neighbors.NeighborSystem Neighbors =>
            _neighbors ??= new RescueRanch.Neighbors.NeighborSystem(RescueRanch.Neighbors.NeighborData.CreateDefaults(), new RescueRanch.Sanctuary.EconomySettings());

        /// Sin empleados; compartido y sin cambios (las pruebas que lo cambian crean el suyo).
        public static RescueRanch.Sanctuary.EmployeeSystem Employees { get; } = new RescueRanch.Sanctuary.EmployeeSystem(new RescueRanch.Sanctuary.EconomySettings());

        /// Sin regalos de amistad; uno nuevo cada vez.
        public static RescueRanch.Inventory.GiftInventory Gifts => new RescueRanch.Inventory.GiftInventory();

        public static RescueRanch.Sanctuary.LevelProgress Reserve() => new RescueRanch.Sanctuary.LevelProgress(Levels, Levels.MaxLevel);

        /// Las 16 especies de especies.csv por id. Quien las pide las destruye con DestroySpecies.
        public static System.Collections.Generic.Dictionary<string, RescueRanch.Animals.SpeciesData> AllSpecies()
        {
            var all = new System.Collections.Generic.Dictionary<string, RescueRanch.Animals.SpeciesData>();
            foreach (var row in RescueRanch.Core.CsvParser.ParseWithHeader(Read("especies.csv")))
            {
                var species = ScriptableObject.CreateInstance<RescueRanch.Animals.SpeciesData>();
                species.ApplyCsvRow(row);
                all.Add(species.Id, species);
            }

            return all;
        }

        /// Destruye las especies de AllSpecies.
        public static void DestroySpecies(System.Collections.Generic.Dictionary<string, RescueRanch.Animals.SpeciesData> all)
        {
            if (all == null) return;
            foreach (var species in all.Values) Object.DestroyImmediate(species);
        }

        public static string Read(string fileName)
        {
            return File.ReadAllText(Path.Combine(Application.dataPath, "..", "..", "docs", "datos", fileName));
        }
    }
}
