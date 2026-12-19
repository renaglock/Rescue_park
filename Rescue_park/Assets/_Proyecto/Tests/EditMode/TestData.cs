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
        public static RescueRanch.Sanctuary.LevelProgress Reserve() => new RescueRanch.Sanctuary.LevelProgress(Levels, Levels.MaxLevel);

        public static string Read(string fileName)
        {
            return File.ReadAllText(Path.Combine(Application.dataPath, "..", "..", "docs", "datos", fileName));
        }
    }
}
