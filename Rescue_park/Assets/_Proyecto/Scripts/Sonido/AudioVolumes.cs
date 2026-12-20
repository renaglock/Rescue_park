using UnityEngine;
using UnityEngine.Audio;

namespace RescueRanch.Audio
{
    /// Los deslizadores de Opciones mueven los volúmenes expuestos del mezclador (Audio/Mezclador.mixer).
    public static class AudioVolumes
    {
        /// El silencio del mezclador, en decibeles.
        public const float SilenceDb = -80f;

        /// El parámetro expuesto del mezclador para cada deslizador de Opciones; null si no hay.
        public static string Parameter(string slider) =>
            slider switch
            {
                "vol-general" => "VolGeneral",
                "vol-musica" => "VolMusica",
                "vol-efectos" => "VolEfectos",
                "vol-ambiente" => "VolAmbiente",
                _ => null
            };

        /// De 0..1 a decibeles: la mitad suena a la mitad (−6 dB) y 0 es silencio.
        public static float ToDecibels(float volume) => volume <= 0.0001f ? SilenceDb : Mathf.Max(SilenceDb, 20f * Mathf.Log10(volume));

        public static void Apply(AudioMixer mixer, string slider, float volume)
        {
            var parameter = Parameter(slider);
            if (mixer != null && parameter != null) mixer.SetFloat(parameter, ToDecibels(volume));
        }
    }
}
