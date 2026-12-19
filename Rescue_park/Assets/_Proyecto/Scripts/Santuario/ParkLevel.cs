using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueRanch.Sanctuary
{
    /// Un nivel del parque: lo que pide para llegar, lo que da al llegar y lo que abre. Los números salen de economia.csv.
    [Serializable]
    public class ParkLevel
    {
        [Tooltip("Animales en el santuario para llegar (las crías cuentan)")]
        [SerializeField] private int _requiredAnimals;
        [Tooltip("Visitantes satisfechos en total desde el día 1")]
        [SerializeField] private int _requiredSatisfiedVisitors;
        [Tooltip("Días seguidos que terminan sin animales enfermos")]
        [SerializeField] private int _requiredDaysWithoutSick;
        [Tooltip("Al menos un animal de cada una de estas especies (ids)")]
        [SerializeField] private List<string> _requiredSpecies = new List<string>();
        [Tooltip("Animales de la selva")]
        [SerializeField] private int _requiredJungleAnimals;
        [Tooltip("Monedas al llegar a este nivel")]
        [SerializeField] private int _prize;
        [Tooltip("Terreno abierto: un rectángulo desde la esquina (0, 0), en casillas")]
        [SerializeField] private Vector2Int _terrain;
        [Tooltip("Visitantes al día como máximo")]
        [SerializeField] private int _dailyCapacity;
        [Tooltip("Monedas por visitante")]
        [SerializeField] private int _ticketPrice;
        [Tooltip("Especies que se desbloquean al llegar (ids); las de las misiones se desbloquean aparte")]
        [SerializeField] private List<string> _unlockedSpecies = new List<string>();

        /// Nivel con todos sus valores (los usa LevelTable para los valores iniciales).
        public ParkLevel(int requiredAnimals, int requiredSatisfiedVisitors, int requiredDaysWithoutSick, List<string> requiredSpecies,
            int requiredJungleAnimals, int prize, Vector2Int terrain, int dailyCapacity, int ticketPrice, List<string> unlockedSpecies)
        {
            _requiredAnimals = requiredAnimals;
            _requiredSatisfiedVisitors = requiredSatisfiedVisitors;
            _requiredDaysWithoutSick = requiredDaysWithoutSick;
            _requiredSpecies = requiredSpecies ?? new List<string>();
            _requiredJungleAnimals = requiredJungleAnimals;
            _prize = prize;
            _terrain = terrain;
            _dailyCapacity = dailyCapacity;
            _ticketPrice = ticketPrice;
            _unlockedSpecies = unlockedSpecies ?? new List<string>();
        }

        /// Animales para llegar (las crías cuentan).
        public int RequiredAnimals => _requiredAnimals;
        /// Visitantes satisfechos en total.
        public int RequiredSatisfiedVisitors => _requiredSatisfiedVisitors;
        /// Días seguidos sin enfermos.
        public int RequiredDaysWithoutSick => _requiredDaysWithoutSick;
        /// Especies con al menos un animal.
        public IReadOnlyList<string> RequiredSpecies => _requiredSpecies;
        /// Animales de la selva.
        public int RequiredJungleAnimals => _requiredJungleAnimals;
        /// Monedas al llegar.
        public int Prize => _prize;
        /// Terreno abierto en casillas.
        public Vector2Int Terrain => _terrain;
        /// Casillas de terreno abierto.
        public int TerrainCells => _terrain.x * _terrain.y;
        /// Aforo: visitantes al día como máximo.
        public int DailyCapacity => _dailyCapacity;
        /// Entrada por visitante.
        public int TicketPrice => _ticketPrice;
        /// Especies que se desbloquean al llegar.
        public IReadOnlyList<string> UnlockedSpecies => _unlockedSpecies;
    }
}
