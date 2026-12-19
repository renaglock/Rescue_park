using System;
using System.Collections.Generic;
using System.Globalization;
using RescueRanch.Core;

namespace RescueRanch.Sanctuary
{
    // Lee docs/datos/catalogo.csv y arma las definiciones de objetos.
    public static class CatalogCsv
    {
        public static List<ItemDefinition> Parse(string csvText)
        {
            var items = new List<ItemDefinition>();
            foreach (var row in CsvParser.ParseWithHeader(csvText))
            {
                var name = row["objeto"];
                var (width, height) = ParseSize(row["tamano"]);
                items.Add(new ItemDefinition(
                    IdUtil.ToId(name),
                    int.Parse(row["costo"], CultureInfo.InvariantCulture),
                    float.Parse(row["atractivo"], CultureInfo.InvariantCulture),
                    width,
                    height,
                    KindOf(name, row["uso_o_regla"]),
                    row["uso_o_regla"].Contains("cuenta como camino")));
            }

            return items;
        }

        // "2x1" → ancho 2, alto 1.
        public static (int width, int height) ParseSize(string size)
        {
            var parts = size.ToLowerInvariant().Split('x');
            if (parts.Length != 2 || !int.TryParse(parts[0], out var w) || !int.TryParse(parts[1], out var h))
                throw new FormatException($"Tamaño inválido: '{size}'");
            return (w, h);
        }

        // shortcut: el tipo sale del nombre porque el CSV no tiene esa columna; pasarlo a un campo cuando exista el ScriptableObject de objetos.
        private static ItemKind KindOf(string name, string rule)
        {
            if (rule.Contains("sobre el agua")) return ItemKind.Bridge;
            if (name == "Arroyo" || name == "Estanque") return ItemKind.Water;
            if (name.StartsWith("Camino", StringComparison.Ordinal)) return ItemKind.Path;
            if (name.StartsWith("Recinto", StringComparison.Ordinal) || name.StartsWith("Aviario", StringComparison.Ordinal)) return ItemKind.Enclosure;
            return ItemKind.Object;
        }
    }
}
