using System;
using UnityEngine;

namespace RescueRanch.Missions
{
    /// Un paso de una misión: qué se hace, cuántas veces (por ejemplo, 5 basuras) y la clave de su texto en Localization.
    [Serializable]
    public struct MissionStep
    {
        public MissionStepKind kind;
        [Tooltip("Cuántas veces hay que cumplir el objetivo; 1 si es una sola acción")]
        public int amount;
        [Tooltip("Clave del texto en Localization (el texto sale de docs/guion.md)")]
        public string textKey;

        public MissionStep(MissionStepKind kind, int amount, string textKey)
        {
            this.kind = kind;
            this.amount = amount;
            this.textKey = textKey;
        }
    }
}
