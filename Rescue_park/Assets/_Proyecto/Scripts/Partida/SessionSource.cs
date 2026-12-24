using UnityEngine;

namespace RescueRanch.Game
{
    /// De dónde sale la partida cuando la escena se abre sola, sin pasar por Boot (el parque de muestra). En el juego no se usa.
    public abstract class SessionSource : MonoBehaviour
    {
        /// Arma la partida con ese contenido.
        public abstract SanctuarySession Create(GameContent content);
    }
}
