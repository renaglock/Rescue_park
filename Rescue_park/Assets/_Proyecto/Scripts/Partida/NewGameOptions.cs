using UnityEngine;

namespace RescueRanch.Game
{
    /// Cómo empieza una partida nueva. Los valores por defecto son los del juego; la escena de prueba cambia algunos.
    public sealed class NewGameOptions
    {
        /// A balancear: las monedas del primer día.
        public int StartCoins = 600;
        /// La grilla del santuario: la de la Reserva con sus áreas extra. El terreno de cada nivel deja jugable solo una parte
        /// (LevelTerrain) y se abre al subir.
        public int GridWidth = 62;
        public int GridHeight = 46;
        /// A qué hora empieza el día 1.
        public float StartHour = 8f;
        /// La casilla de la esquina inferior izquierda del recinto de Copito.
        public Vector2Int EnclosureCell = new Vector2Int(2, 4);
        /// La casilla de la clínica: dentro del terreno del nivel 1 y lejos del recinto de Copito.
        public Vector2Int ClinicCell = new Vector2Int(2, 9);
        /// El primer animal: Copito, el conejo de la misión 1 (guion.md).
        public string FirstAnimalName = "Copito";
        public string FirstAnimalSpecies = "Conejo";
        /// El juego de verdad: Copito espera en el bosque y hay que rescatarlo (misión 1). Si no, parte en su recinto.
        public bool RescueFirstAnimal;
    }
}
