using RescueRanch.Animals;

namespace RescueRanch.Game
{
    /// Qué hace el botón de interactuar cuando hay varias cosas cerca.
    public static class SanctuaryActions
    {
        /// Elige una sola, por orden. reach es hasta dónde alcanza el jugador. Lo de afuera no se usa desde
        /// adentro de un recinto. Regalonear a un animal contento espera a que se recoja la basura de al lado.
        public static SanctuaryAction Choose(float reach, Surroundings near)
        {
            if (near.Bed <= reach) return SanctuaryAction.Sleep;
            if (near.Bush <= reach) return SanctuaryAction.Gather;
            var litter = near.EnclosureId == 0 && near.Litter <= reach;
            if (near.Animal <= reach && (near.AnimalNeeds || !litter)) return SanctuaryAction.Care;
            if (near.EnclosureId != 0) return SanctuaryAction.Shovel;
            if (litter) return SanctuaryAction.Litter;
            if (near.Box <= reach) return SanctuaryAction.Box;
            if (near.Sign <= reach) return SanctuaryAction.Forest;
            if (near.Rosa <= reach) return SanctuaryAction.Rosa;
            return near.OldGate <= reach ? SanctuaryAction.OldGate : SanctuaryAction.None;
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
