namespace RescueRanch.EditorTools
{
    /// Un instrumento: su registro, dónde pone el bajo y los acordes, y su programa General MIDI.
    public sealed class MusicInstrument
    {
        /// La nota más grave y la más aguda que toca (MIDI).
        public int Low { get; internal set; }
        public int High { get; internal set; }
        public int BassLow { get; internal set; }
        public int ChordLow { get; internal set; }
        public int ChordHigh { get; internal set; }
        /// Programa General MIDI, desde 0; −1 en la percusión, que va por el canal 10.
        public int Program { get; internal set; }
        /// Lo que suena en mono: bajo y percusión (musica.md, "Formato y peso").
        public bool Mono { get; internal set; }
    }
}
