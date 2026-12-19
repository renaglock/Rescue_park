using System;
using RescueRanch.Inventory;
using UnityEngine;

namespace RescueRanch.Neighbors
{
    /// Un encargo de un vecino (GDD, "Encargos de los vecinos").
    [Serializable]
    public struct Errand
    {
        public ErrandKind kind;
        [Tooltip("Solo para traer cosas")]
        public Forage forage;
        [Tooltip("Cuántas cosas trae o cuántas veces hace la acción")]
        public int amount;
        [Tooltip("Clave del texto en Localization (el texto sale del GDD y del guion)")]
        public string textKey;

        public Errand(ErrandKind kind, Forage forage, int amount, string textKey)
        {
            this.kind = kind;
            this.forage = forage;
            this.amount = amount;
            this.textKey = textKey;
        }
    }
}
