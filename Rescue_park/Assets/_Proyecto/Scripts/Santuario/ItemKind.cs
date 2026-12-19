namespace RescueRanch.Sanctuary
{
    public enum ItemKind
    {
        // Ocupa sus celdas con CellContent.Object.
        Object,
        // Se pinta casilla a casilla y deja CellContent.Path.
        Path,
        // Se pinta casilla a casilla y deja CellContent.Water.
        Water,
        // No tapa el suelo: marca sus celdas como interior, donde se colocan comederos, juguetes y estanques.
        Enclosure,
        // Va sobre el agua, en su propia capa: el agua sigue debajo y la casilla se puede caminar.
        Bridge
    }
}
