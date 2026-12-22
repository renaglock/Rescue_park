using System;
using System.Collections.Generic;

namespace RescueRanch.EditorTools
{
    /// Una partitura de herramientas/musica/partituras, con sus capas ya desplegadas en notas. El formato está en
    /// herramientas/musica/LEEME.md.
    public sealed class Score
    {
        private const int WebBlock = 1024;

        /// El nombre del archivo, sin extensión.
        public string Name { get; internal set; }
        public string Title { get; internal set; }
        /// Negras por minuto, como en MIDI y en LMMS, también en 6/8.
        public float Tempo { get; internal set; }
        public int BeatsPerBar { get; internal set; }
        public int BeatUnit { get; internal set; }
        public string Key { get; internal set; }
        public bool Loops { get; internal set; }
        /// Si el juego prende y apaga sus capas (las pistas del parque); las demás suenan en un solo archivo.
        public bool Stems { get; internal set; }
        public int Bars { get; internal set; }
        /// Los acordes de cada compás: uno, o dos que se reparten por mitades.
        public List<string[]> Chords { get; } = new List<string[]>();
        public List<ScoreLayer> Layers { get; } = new List<ScoreLayer>();

        /// Semicorcheas por compás.
        public int StepsPerBar => BeatsPerBar * 16 / BeatUnit;
        public int Steps => Bars * StepsPerBar;
        public float SecondsPerStep => 60f / Tempo / 4f;
        public double Seconds => (double)Steps * 15.0 / Tempo;

        /// El largo exacto en muestras. El de un loop se redondea a bloques de 1.024, a lo más 12 ms: la Web comprime en bloques de ese
        /// tamaño y rellena el último con silencio, que en cada vuelta se oiría como un hueco.
        public int Samples(int rate) => Loops ? (int)Math.Round(Seconds * rate / WebBlock) * WebBlock : (int)Math.Round(Seconds * rate);
    }
}
