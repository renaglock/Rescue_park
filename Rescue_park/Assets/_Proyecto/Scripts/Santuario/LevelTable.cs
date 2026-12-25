using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueRanch.Sanctuary
{
    /// Los 5 niveles del parque (Datos/Niveles.asset). Los valores iniciales son los de economia.csv y del GDD;
    /// una prueba revisa que el asset siga calzando con economia.csv.
    [CreateAssetMenu(menuName = "Rescue Ranch/Niveles del parque", fileName = "Niveles")]
    public class LevelTable : ScriptableObject
    {
        [Tooltip("Índice 0 = nivel 1 (Refugio) ... índice 4 = nivel 5 (Reserva)")]
        [SerializeField] private List<ParkLevel> _levels = Defaults();

        /// El último nivel (la Reserva).
        public int MaxLevel => _levels.Count;

        /// Datos del nivel (de 1 a MaxLevel).
        public ParkLevel Get(int level)
        {
            if (level < 1 || level > _levels.Count) throw new ArgumentOutOfRangeException(nameof(level), $"Nivel {level} fuera de 1..{_levels.Count}");
            return _levels[level - 1];
        }

        /// Tabla con los valores de economia.csv, y el terreno de decisiones.md, 25, para las pruebas y para crear el asset.
        public static LevelTable CreateDefault()
        {
            var table = CreateInstance<LevelTable>();
            table._levels = Defaults();
            return table;
        }

        private static List<ParkLevel> Defaults()
        {
            var forest = new List<string> { "Conejo", "Erizo", "Ardilla", "Tortuga", "Mapache", "ZorroRojo" };
            return new List<ParkLevel>
            {
                new ParkLevel(0, 0, 0, null, 0, 0, new Vector2Int(28, 18), 50, 8, new List<string> { "Conejo", "Erizo" }),
                new ParkLevel(3, 40, 0, null, 0, 500, new Vector2Int(36, 20), 100, 9, new List<string> { "Ardilla", "Tortuga" }),
                new ParkLevel(6, 200, 3, null, 0, 800, new Vector2Int(40, 26), 160, 10, new List<string> { "Mapache", "ZorroRojo" }),
                new ParkLevel(10, 600, 0, forest, 0, 1500, new Vector2Int(50, 30), 230, 11, new List<string> { "Ciervo" }),
                new ParkLevel(30, 1800, 0, null, 12, 3000, new Vector2Int(50, 34), 300, 12, null)
            };
        }
    }
}
