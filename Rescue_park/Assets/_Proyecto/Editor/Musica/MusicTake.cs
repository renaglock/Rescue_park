namespace RescueRanch.EditorTools
{
    /// Una toma: una capa tocada por un instrumento. La melodía que cambia con la estación tiene cuatro.
    public sealed class MusicTake
    {
        /// El nombre de la toma, y el de su pista en LMMS: guitarra o melodia_verano.
        public string Name { get; }
        public ScoreLayer Layer { get; }
        public string Instrument { get; }
        /// Si es la que va en la mezcla: la única de su capa, o la del instrumento de la partitura.
        public bool IsMain => Instrument == Layer.Instrument;

        public MusicTake(string name, ScoreLayer layer, string instrument)
        {
            Name = name;
            Layer = layer;
            Instrument = instrument;
        }
    }
}
