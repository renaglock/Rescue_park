namespace RescueRanch.Sanctuary
{
    // Lo que tiene encima una casilla. Los id empiezan en 1, así que 0 significa "nada".
    public struct Cell
    {
        public CellContent Content;
        public int PlacementId;
        public int EnclosureId;
        /// Puente encima de la casilla (capa propia, como los recintos).
        public int BridgeId;
    }
}
