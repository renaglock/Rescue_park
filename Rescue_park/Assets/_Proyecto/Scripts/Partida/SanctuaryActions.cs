using RescueRanch.Animals;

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

        /// La clave de lo que dice el letrero para esa acción, o null si no hay nada que decir. ready: si ahora se puede (hay sueño, bayas o
        /// algo que limpiar).
        public static string PromptKey(SanctuaryAction action, AnimalNeed need, bool ready) =>
            action switch
            {
                SanctuaryAction.None => null,
                SanctuaryAction.Sleep => ready ? "parque_Sleep" : "parque_Sleep_temprano",
                SanctuaryAction.Gather => ready ? "parque_Gather" : "parque_Gather_vacio",
                SanctuaryAction.Shovel => ready ? "parque_Shovel" : null,
                SanctuaryAction.Care => $"parque_Care_{need}",
                _ => $"parque_{action}"
            };
    }
}
