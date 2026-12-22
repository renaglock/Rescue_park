using RescueRanch.Core;

namespace RescueRanch.Audio
{
    /// Lo que la música sabe del juego. MusicRules decide con esto qué suena.
    public sealed class MusicState
    {
        public MusicPlace Place { get; set; } = MusicPlace.Menu;
        public int Hour { get; set; }
        public Season Season { get; set; }
        /// El nivel del parque que ya se escucha: el nuevo se oye desde la mañana siguiente.
        public int Level { get; set; } = 1;
        public bool Editing { get; set; }
        /// Si se ve el parque desde lejos, en la vista de gestión.
        public bool Management { get; set; }
        /// Si hay un animal en problemas.
        public bool Rescue { get; set; }
        /// La pista que trae una escena; null si no hay ninguna.
        public string Scene { get; set; }
        /// Si la historia pide silencio (musica.md: "Silencio cuando importa").
        public bool Silent { get; set; }
    }
}
