using System;
using UnityEngine;

namespace RescueRanch.Audio
{
    /// Las horas y los tiempos de la música que reacciona al juego (docs/musica.md). Se editan en Datos/Musica.asset.
    [Serializable]
    public sealed class MusicSettings
    {
        [Header("Desde qué hora suena cada pista del parque")]
        public int morningHour = 6;
        public int dayHour = 10;
        public int afternoonHour = 17;
        public int nightHour = 20;

        [Header("Fundidos, en segundos")]
        [Tooltip("El cruce entre dos pistas; parte al terminar el compás")]
        public float trackFade = 4f;
        [Tooltip("La capa nueva, la mañana después de subir de nivel")]
        public float levelFade = 8f;
        [Tooltip("La melodía y la percusión al entrar y salir del modo edición")]
        public float editFade = 2f;
        [Tooltip("Cuando la historia corta la música, como el candado del prólogo")]
        public float silenceFade = 0.5f;

        [Header("Cuánto baja la música, de 0 (silencio) a 1")]
        [Tooltip("En la vista de gestión, como si el parque se escuchara desde lejos")]
        public float managementVolume = 0.6f;
        [Tooltip("Bajo un remate de comedia")]
        public float stingerVolume = 0.5f;
        public float stingerSeconds = 2f;
        [Tooltip("Bajo un jingle, mientras dure")]
        public float jingleVolume = 0.15f;
        [Tooltip("Lo que tarda en bajar y en volver")]
        public float duckFade = 0.4f;
    }
}
