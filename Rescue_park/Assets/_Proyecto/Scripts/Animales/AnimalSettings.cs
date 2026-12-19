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

        [Header("Limpieza (a balancear)")]
        [Tooltip("Días de juego entre una hez y la siguiente; el ordenado tarda el doble (GDD)")]
        public float poopIntervalDays = 0.25f;
        [Tooltip("Desde cuántas heces el recinto cuenta como sucio")]
        public int dirtyFromPoops = 3;
        [Tooltip("Tope de heces por recinto, para no llenar la pantalla")]
        public int maxPoopsPerEnclosure = 20;
    }
}
