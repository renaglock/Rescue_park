using System;
using UnityEngine;

namespace RescueRanch.Animals
{
    // Números de los animales. Los que dicen "GDD" salen del documento; los demás son propuestas a balancear.
    // Campos públicos en minúscula porque es una clase de datos que se serializa dentro de AnimalSettingsAsset.
    [Serializable]
    public class AnimalSettings
    {
        [Header("Personalidades")]
        [Tooltip("GDD: el glotón gasta la comida 25 % más rápido")]
        public float gluttonFoodMultiplier = 1.25f;
        [Tooltip("GDD: la diversión del juguetón baja 25 % más rápido")]
        public float playfulFunMultiplier = 1.25f;
        [Tooltip("GDD: jugar con el juguetón llena el doble")]
        public float playfulPlayMultiplier = 2f;
        [Tooltip("GDD: las barras del dormilón bajan 15 % más lento")]
        public float sleepyMultiplier = 0.85f;
        [Tooltip("A balancear: diversión del tímido con visitantes pegados a la cerca")]
        public float shyStressedFunMultiplier = 1.5f;
        [Tooltip("A balancear: diversión del sociable con otro de su especie")]
        public float sociableTogetherFunMultiplier = 0.75f;
        [Tooltip("A balancear: diversión del sociable solo")]
        public float sociableAloneFunMultiplier = 1.25f;

        [Header("Felicidad (GDD)")]
        public float dirtyPenalty = 20f;
        public float favoriteDecorationBonus = 10f;
        public float happyFrom = 70f;
        public float normalFrom = 40f;
        [Tooltip("Bajo esto una barra se pide con una burbuja (a balancear)")]
        public float needsHelpBelow = 50f;
        [Tooltip("Con cuánta comida y agua llega un animal recién rescatado: viene con hambre")]
        public float rescuedNeeds = 35f;

        [Header("Limpieza (a balancear)")]
        [Tooltip("Días de juego entre una hez y la siguiente; el ordenado tarda el doble (GDD)")]
        public float poopIntervalDays = 0.25f;
        [Tooltip("Desde cuántas heces el recinto cuenta como sucio")]
        public int dirtyFromPoops = 3;
        [Tooltip("Tope de heces por recinto, para no llenar la pantalla")]
        public int maxPoopsPerEnclosure = 20;

        [Header("Enfermedad y clínica")]
        [Tooltip("GDD: se enferma con la comida o el agua en 0 durante medio día")]
        public float sickAfterEmptyDays = 0.5f;
        [Tooltip("GDD: la clínica cura en 1 día")]
        public float clinicCureDays = 1f;
        [Tooltip("GDD: con hierbas, en medio día")]
        public float herbsCureDays = 0.5f;
        [Tooltip("A balancear: comida y agua mínimas con que sale de la clínica")]
        public float clinicRefill = 100f;

        [Header("Atractivo")]
        [Tooltip("A balancear: parte del atractivo que suma un animal normal (el feliz suma todo)")]
        public float normalAttractivenessFactor = 0.5f;

        [Header("Crías")]
        [Tooltip("GDD: probabilidad al día de que la hembra quede preñada si se cumple todo")]
        public float conceiveChancePerDay = 0.3f;
        [Tooltip("GDD: días seguidos felices que necesitan los dos")]
        public int happyDaysToBreed = 5;
        [Tooltip("A balancear: peso al nacer como parte del peso adulto medio")]
        public float newbornWeightFactor = 0.1f;

        [Header("Rasgos de especie")]
        [Tooltip("GDD: hiberna en invierno y come 1/4")]
        public float hibernationFoodMultiplier = 0.25f;
        [Tooltip("A balancear: cuánto más rápido baja la diversión sin el objeto que exige la especie")]
        public float missingRequirementFunMultiplier = 2f;
        [Tooltip("A balancear: cuánto bajo el umbral de \"normal\" queda la felicidad de una especie sociable sola")]
        public float sadAloneMargin = 1f;
        [Tooltip("A balancear: hora en que empieza la noche (se cuida a los nocturnos)")]
        public int nightStartHour = 20;
        [Tooltip("A balancear: hora en que termina la noche")]
        public int nightEndHour = 6;

        // Corrige valores que romperían las reglas (un intervalo en 0 cuelga la limpieza, un umbral en 0 enferma a todos).
        // Lo llama AnimalSettingsAsset.OnValidate al editar en el Inspector.
        public void Sanitize()
        {
            const float minDays = 0.01f;
            poopIntervalDays = Math.Max(minDays, poopIntervalDays);
            nightStartHour = Math.Max(0, Math.Min(23, nightStartHour));
            nightEndHour = Math.Max(0, Math.Min(23, nightEndHour));
            if (nightEndHour == nightStartHour) nightEndHour = (nightStartHour + 1) % 24; // si no, la noche no dura nada
            sadAloneMargin = Math.Max(0.01f, sadAloneMargin);
            hibernationFoodMultiplier = Math.Max(0f, hibernationFoodMultiplier);
            missingRequirementFunMultiplier = Math.Max(0f, missingRequirementFunMultiplier);
            sickAfterEmptyDays = Math.Max(minDays, sickAfterEmptyDays);
            clinicCureDays = Math.Max(minDays, clinicCureDays);
            herbsCureDays = Math.Max(0f, Math.Min(herbsCureDays, clinicCureDays));
            dirtyFromPoops = Math.Max(1, dirtyFromPoops);
            maxPoopsPerEnclosure = Math.Max(dirtyFromPoops, maxPoopsPerEnclosure);
            normalFrom = Math.Min(normalFrom, happyFrom);
            rescuedNeeds = Math.Max(0f, Math.Min(100f, rescuedNeeds));
            needsHelpBelow = Math.Max(0f, Math.Min(100f, needsHelpBelow)); // sobre 100 pediría siempre, aun con todo lleno
            normalAttractivenessFactor = Math.Max(0f, Math.Min(1f, normalAttractivenessFactor));
        }
    }
}
