namespace RescueRanch.EditorTools
{
    /// Una nota de la partitura. El tiempo va en pasos de semicorchea desde el comienzo.
    public readonly struct ScoreNote
    {
        /// Número MIDI (60 = Do central); en la percusión, el golpe del kit General MIDI.
        public readonly int Pitch;
        public readonly float Start, Length;
        /// Fuerza de 0 a 1.
        public readonly float Velocity;
        /// Marcada con ! en la partitura: está fuera del tono a propósito.
        public readonly bool Chromatic;

        public ScoreNote(int pitch, float start, float length, float velocity, bool chromatic)
        {
            Pitch = pitch;
            Start = start;
            Length = length;
            Velocity = velocity;
            Chromatic = chromatic;
        }

        public float End => Start + Length;
    }
}
