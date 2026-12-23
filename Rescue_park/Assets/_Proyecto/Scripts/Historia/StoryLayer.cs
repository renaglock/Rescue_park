using System;
using UnityEngine;

namespace RescueRanch.Story
{
    /// Una capa de una imagen de la historia: un sprite del arte que puede moverse, animarse y seguir a la cámara. Las posiciones
    /// van en píxeles del juego desde el centro de la imagen, con y hacia arriba.
    [Serializable]
    public sealed class StoryLayer
    {
        public string sheet;
        [Tooltip("El cuadro; con fps es el comienzo del nombre de la animación (viento = viento0, viento1…)")]
        public string frame;
        [Tooltip("Cuadros por segundo; 0 = imagen fija")]
        public float fps;
        public Vector2 from;
        public Vector2 to;
        [Tooltip("Cuándo parte de from y cuánto tarda en llegar a to; 0 = no se mueve de from")]
        public float moveStart;
        public float moveSeconds;
        [Tooltip("Cuánto sigue a la cámara: 0 = es parte del suelo, 1 = queda fija, como el cielo")]
        [Range(0f, 1f)] public float parallax;

        /// Dónde se dibuja, en píxeles enteros, a los seconds de la imagen y con la cámara en camera.
        public Vector2Int PositionAt(float seconds, Vector2 camera)
        {
            var moved = moveSeconds > 0f ? Vector2.Lerp(from, to, (seconds - moveStart) / moveSeconds) : from;
            return Vector2Int.RoundToInt(moved + camera * parallax);
        }

        /// Qué cuadro toca, de una animación de count cuadros.
        public int FrameAt(float seconds, int count) => count < 2 || fps <= 0f ? 0 : (int)(Mathf.Max(0f, seconds) * fps) % count;
    }
}
