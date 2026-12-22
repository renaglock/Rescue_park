using System;

namespace RescueRanch.Audio
{
    /// Qué suena según lo que pasa en el juego (docs/musica.md, "Música que reacciona al juego"). C# puro.
    public static class MusicRules
    {
        /// Las capas que se apagan en el modo edición, para pensar tranquilo.
        private static readonly string[] SilentWhileEditing = { "melodia", "percusion" };

        /// El nombre de la pista que toca; null es silencio. Una escena manda sobre un rescate, y un rescate sobre el lugar.
        public static string Track(MusicState state, MusicSettings settings)
        {
            if (state.Silent) return null;
            if (state.Scene != null) return state.Scene;
            if (state.Rescue) return "rescate";
            switch (state.Place)
            {
                case MusicPlace.Menu: return "aguas_tibias";
                case MusicPlace.Forest: return "bosque";
                case MusicPlace.Jungle: return "selva";
                default: return ParkTrack(state.Hour, settings);
            }
        }

        /// Cuánto suena una capa, de 0 a 1. Las pistas que no son del parque tienen una sola, de nivel 1.
        public static float LayerVolume(MusicLayer layer, MusicState state) =>
            layer.Level > state.Level || (state.Editing && Array.IndexOf(SilentWhileEditing, layer.Name) >= 0) ? 0f : 1f;

        /// Cuándo empieza el próximo compás de una pista que partió en start, dejando al menos margin segundos para prepararlo.
        public static double NextBar(double now, double start, double barSeconds, double margin) =>
            start + Math.Max(0, Math.Ceiling((now + margin - start) / barSeconds)) * barSeconds;

        private static string ParkTrack(int hour, MusicSettings settings)
        {
            if (hour < settings.morningHour || hour >= settings.nightHour) return "parque_noche";
            if (hour < settings.dayHour) return "parque_manana";
            return hour < settings.afternoonHour ? "parque_dia" : "parque_tarde";
        }
    }
}
