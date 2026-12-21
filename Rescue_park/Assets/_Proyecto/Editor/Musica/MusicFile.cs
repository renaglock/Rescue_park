namespace RescueRanch.EditorTools
{
    /// Un archivo de audio de una pista, listo para el juego: una toma o la mezcla completa.
    public sealed class MusicFile
    {
        /// El nombre del archivo, sin extensión.
        public string Name { get; }
        /// De qué toma sale; null en la mezcla.
        public MusicTake Take { get; }
        public float[][] Audio { get; }

        public MusicFile(string name, MusicTake take, float[][] audio)
        {
            Name = name;
            Take = take;
            Audio = audio;
        }
    }
}
