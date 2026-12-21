using System.Collections.Generic;
using System.Linq;

namespace RescueRanch.EditorTools
{
    /// Una pista armada: los archivos que van al juego y las tomas de las que salieron, para poder revisarlas una por una.
    public sealed class MusicBuild
    {
        public Score Score { get; }
        /// Lo que va al juego: una por toma, o una sola mezcla.
        public IReadOnlyList<MusicFile> Files { get; }
        /// Cada toma como quedó en la mezcla. Vacía si la pista llegó ya mezclada.
        public IReadOnlyList<MusicFile> Takes { get; }
        /// Cuánto subió o bajó cada toma.
        public IReadOnlyDictionary<string, double> Gains { get; }
        /// Las que llegaron con la onda cortada arriba: bajarles el volumen ya no lo arregla.
        public IReadOnlyList<string> Clipped { get; }

        /// Lo que suena con el parque completo, en la estación de la partitura.
        public float[][] FullMix => Score.Stems ? MusicMix.Sum(Files.Where(f => f.Take.IsMain).Select(f => f.Audio).ToList()) : Files[0].Audio;

        public MusicBuild(Score score, IReadOnlyList<MusicFile> files, IReadOnlyList<MusicFile> takes, IReadOnlyDictionary<string, double> gains, IReadOnlyList<string> clipped)
        {
            Score = score;
            Files = files;
            Takes = takes;
            Gains = gains;
            Clipped = clipped;
        }
    }
}
