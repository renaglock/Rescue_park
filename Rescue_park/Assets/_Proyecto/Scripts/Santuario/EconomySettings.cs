using System;
using UnityEngine;

namespace RescueRanch.Sanctuary
{
    /// Números de la economía. Los que dicen "CSV" salen de economia.csv; los demás son propuestas a balancear.
    /// Campos públicos en minúscula porque es una clase de datos que se serializa dentro de EconomySettingsAsset.
    [Serializable]
    public class EconomySettings
    {
        [Header("Visitantes al día (CSV: 8 + 2,9 × atractivo^0,65, ±10 %)")]
        public float visitorBase = 8f;
        public float visitorFactor = 2.9f;
        public float visitorExponent = 0.65f;
        [Tooltip("CSV: azar de ±10 % (0,1)")]
        public float visitorRandomRange = 0.1f;
        [Tooltip("CSV: verano +15 %")]
        public float summerVisitorMultiplier = 1.15f;
        [Tooltip("CSV: invierno −15 %")]
        public float winterVisitorMultiplier = 0.85f;
        [Tooltip("CSV: el día 1 (tutorial) llegan 3 visitantes")]
        public int firstDayVisitors = 3;

        [Header("Atractivo (a balancear: el GDD dice que restan, no cuánto)")]
        [Tooltip("Atractivo que resta cada basura en el suelo")]
        public float litterAttractivenessPenalty = 2f;
        [Tooltip("Atractivo que resta cada recinto sucio")]
        public float dirtyEnclosureAttractivenessPenalty = 5f;

        /// Corrige valores que romperían la fórmula (un azar de 100 % o más puede dar cero visitantes).
        /// Lo llama EconomySettingsAsset.OnValidate al editar en el Inspector.
        public void Sanitize()
        {
            visitorBase = Math.Max(0f, visitorBase);
            visitorFactor = Math.Max(0f, visitorFactor);
            visitorExponent = Math.Max(0f, visitorExponent);
            visitorRandomRange = Math.Max(0f, Math.Min(0.9f, visitorRandomRange));
            summerVisitorMultiplier = Math.Max(0f, summerVisitorMultiplier);
            winterVisitorMultiplier = Math.Max(0f, winterVisitorMultiplier);
            firstDayVisitors = Math.Max(0, firstDayVisitors);
            litterAttractivenessPenalty = Math.Max(0f, litterAttractivenessPenalty);
            dirtyEnclosureAttractivenessPenalty = Math.Max(0f, dirtyEnclosureAttractivenessPenalty);
        }
    }
}
