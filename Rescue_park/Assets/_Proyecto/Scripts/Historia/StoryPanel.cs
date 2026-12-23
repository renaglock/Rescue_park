using System;
using UnityEngine;

namespace RescueRanch.Story
{
    /// Una imagen de la historia: sus capas, el paneo, los globos y un sonido en su momento.
    [Serializable]
    public sealed class StoryPanel
    {
        [Tooltip("De atrás hacia adelante")]
        public StoryLayer[] layers = Array.Empty<StoryLayer>();
        [Tooltip("Los globos, en orden. Sin globos, la imagen dura seconds y pasa sola")]
        public StoryLine[] lines = Array.Empty<StoryLine>();
        [Tooltip("Lo que dura una imagen sin globos")]
        public float seconds;
        [Tooltip("Cuándo aparece el primer globo")]
        public float linesAfter;
        [Tooltip("La cámara, en píxeles desde el centro, y cuánto tarda el paneo")]
        public Vector2 cameraFrom;
        public Vector2 cameraTo;
        public float panSeconds;
        [Tooltip("Texto grande al centro, como «Veinte años después»; vacío = ninguno")]
        public string captionKey;
        public AudioClip sound;
        [Tooltip("Cuándo suena sound y, si corresponde, se corta la música")]
        public float cueAt;
        public bool cutsMusic;

        /// Si algo pasa en cueAt.
        public bool HasCue => sound != null || cutsMusic;

        /// Dónde está la cámara a los seconds de la imagen, en píxeles enteros.
        public Vector2Int CameraAt(float time) =>
            Vector2Int.RoundToInt(panSeconds > 0f ? Vector2.Lerp(cameraFrom, cameraTo, time / panSeconds) : cameraFrom);
    }
}
