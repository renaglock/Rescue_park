namespace RescueRanch.Game
{
    /// Qué hace el botón de interactuar cuando hay varias cosas cerca.
    public static class SanctuaryActions
    {
        /// Elige una sola, por orden. Cada distancia es la que hay hasta esa cosa (infinito si no está), reach es hasta dónde alcanza
        /// el jugador y enclosureId, el recinto que pisa (0 = ninguno). La salida al bosque no se usa desde adentro de un recinto.
        public static SanctuaryAction Choose(float reach, float bed, float bush, float animal, int enclosureId, float box, float sign)
        {
            if (bed <= reach) return SanctuaryAction.Sleep;
            if (bush <= reach) return SanctuaryAction.Gather;
            if (animal <= reach) return SanctuaryAction.Care;
            if (enclosureId != 0) return SanctuaryAction.Shovel;
            if (box <= reach) return SanctuaryAction.Box;
            return sign <= reach ? SanctuaryAction.Forest : SanctuaryAction.None;
        }
    }
}
