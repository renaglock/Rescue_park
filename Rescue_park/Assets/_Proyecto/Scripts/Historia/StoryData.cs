using System;
using UnityEngine;

namespace RescueRanch.Story
{
    /// Una escena contada con imágenes, como el prólogo (Datos/Historia). StoryPlayer lleva el tiempo.
    [CreateAssetMenu(menuName = "Rescue Ranch/Historia")]
    public sealed class StoryData : ScriptableObject
    {
        [Tooltip("La partitura que suena desde el comienzo")]
        public string music;
        [Tooltip("El ambiente que suena en loop toda la escena")]
        public AudioClip ambience;
        [Tooltip("Lo que tarda en aparecer o apagarse cada imagen")]
        public float fadeSeconds = 0.6f;
        [Tooltip("Letras por segundo del cuadro de diálogo")]
        public float lettersPerSecond = 32f;
        public StoryPanel[] panels = Array.Empty<StoryPanel>();
    }
}
