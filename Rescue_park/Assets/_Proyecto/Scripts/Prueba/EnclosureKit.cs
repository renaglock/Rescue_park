using System.Collections.Generic;
using RescueRanch.Animals;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.Playtest
{
    /// Lo que lleva por dentro el recinto de cada especie y en qué casilla: comedero, bebedero, lo que exige, su juguete y algo
    /// que lo calma. Lo usan el parque de muestra y el piloto automático.
    public static class EnclosureKit
    {
        private const int WideFrom = 6;

        /// El recinto más chico donde cabe la especie.
        public static string EnclosureItem(EnclosureSize size) => size switch
        {
            EnclosureSize.Medium => "RecintoMediano",
            EnclosureSize.Large => "RecintoGrande",
            EnclosureSize.Aviary => "AviarioMediano",
            _ => "RecintoPequeno"
        };

        /// Cada objeto con su casilla, contada desde la esquina de abajo a la izquierda del recinto.
        public static IEnumerable<(string itemId, Vector2Int cell)> For(SpeciesData species, ItemDefinition enclosure)
        {
            var wide = enclosure.Width >= WideFrom;
            var items = new List<string> { "Comedero", "Bebedero" };
            items.AddRange(species.RequiredItems);
            if (species.NeedsTree) items.Add(EnclosureRules.TreeItem);
            if (species.NeedsWater && !wide) items.Add(EnclosureRules.WaterItem);
            items.Add(Toy(species.Id));
            items.Add("Arbusto");
            var slots = Slots(enclosure.Width, enclosure.Height);
            for (var i = 0; i < items.Count && i < slots.Count; i++) yield return (items[i], slots[i]);
            if (!species.NeedsWater || !wide) yield break;
            // En un recinto grande el estanque es de 2×2.
            for (var x = 0; x < 2; x++)
                for (var y = 0; y < 2; y++)
                    yield return (EnclosureRules.WaterItem, new Vector2Int(enclosure.Width - 3 + x, 1 + y));
        }

        // Primero contra la cerca de atrás y después en la de adelante: el medio queda libre para que se vea a los animales.
        private static List<Vector2Int> Slots(int width, int height)
        {
            var slots = new List<Vector2Int>();
            for (var x = 0; x < width; x++)
                if (width == 3 || x == 0 || x % 2 == 1) slots.Add(new Vector2Int(x, height - 1));
            slots.Add(new Vector2Int(0, 0));
            slots.Add(new Vector2Int(width - 1, 0));
            return slots;
        }

        // catalogo.csv, "Juguetes": para quién es cada uno.
        private static string Toy(string speciesId) => speciesId switch
        {
            "Conejo" => "Tunel",
            "Erizo" => "PelotaPequena",
            "Ardilla" => "LaberintoDeRamas",
            "Tortuga" => "TroncoParaTrepar",
            "Mapache" => "CajaSorpresa",
            "ZorroRojo" => "Pelota",
            "Ciervo" => "PosteRascador",
            "PandaRojo" => "Hamaca",
            "Tucan" => "Columpio",
            "Capibara" => "PelotaFlotante",
            "Coati" => "TroncoHueco",
            "Perezoso" => "CuerdasParaColgarse",
            "Guacamayo" => "Campanas",
            "MonoCapuchino" => "RompecabezasDeComida",
            "Tapir" => "PelotaGrande",
            _ => "RamasColgantes"
        };
    }
}
