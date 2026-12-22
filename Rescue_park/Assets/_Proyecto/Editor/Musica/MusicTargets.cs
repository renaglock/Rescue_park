using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Las metas de volumen y calidad de la música (Editor/Musica/MetasMusica.asset). Se cambian en el Inspector y valen desde el
    /// próximo render.
    public sealed class MusicTargets : ScriptableObject
    {
        [Tooltip("Volumen integrado de las pistas que se repiten, en LUFS")]
        [SerializeField] private float _musicLufs = -20f;
        [Tooltip("Volumen de los jingles y motivos: suenan encima de la música")]
        [SerializeField] private float _jingleLufs = -18f;
        [Tooltip("Cuánto se puede alejar una pista de su meta")]
        [SerializeField] private float _lufsTolerance = 1f;
        [Tooltip("El pico real más alto, en dBTP")]
        [SerializeField] private float _maxTruePeak = -1f;
        [SerializeField] private float _maxStartSilenceMs = 5f;
        [Tooltip("Corriente continua: cuánto se corre el centro de la onda, de 0 a 1")]
        [SerializeField] private float _maxDc = 0.002f;
        [Tooltip("El salto de la unión del loop, frente al más grande que tiene cerca: sobre 1 se oye un clic")]
        [SerializeField] private float _maxSeam = 1.2f;
        [Tooltip("Qué parte de las notas de la partitura tiene que oírse, de 0 a 1")]
        [SerializeField] private float _minNotesFound = 0.9f;
        [Tooltip("Cuánto puede quedar la melodía bajo el resto de las capas mientras canta, en LU")]
        [SerializeField] private float _minMelodyLift = -2.5f;

        public float MusicLufs => _musicLufs;
        public float JingleLufs => _jingleLufs;
        public float LufsTolerance => _lufsTolerance;
        public float MaxTruePeak => _maxTruePeak;
        public float MaxStartSilenceMs => _maxStartSilenceMs;
        public float MaxDc => _maxDc;
        public float MaxSeam => _maxSeam;
        public float MinNotesFound => _minNotesFound;
        public float MinMelodyLift => _minMelodyLift;

        /// La meta de volumen de una partitura.
        public float LufsOf(Score score) => score.Loops ? _musicLufs : _jingleLufs;
    }
}
