using System;
using System.Collections.Generic;
using System.Globalization;
using RescueRanch.Core;

namespace RescueRanch.Sanctuary
{
    /// Lee docs/datos/catalogo.csv y arma las definiciones de objetos.
    public static class CatalogCsv
    {
        /// Todas las filas del CSV como definiciones.
        public static List<ItemDefinition> Parse(string csvText)
        {
            var items = new List<ItemDefinition>();
            foreach (var row in CsvParser.ParseWithHeader(csvText)) items.Add(ParseRow(row));
            return items;
        }

        /// Una fila del CSV como definición. Las reglas que salen del texto (puente, camino, una por parque) viven aquí.
        public static ItemDefinition ParseRow(IReadOnlyDictionary<string, string> row)
        {
            var name = row["objeto"];
            var rule = row["uso_o_regla"];
            var (width, height) = ParseSize(row["tamano"]);
            return new ItemDefinition(
                IdUtil.ToId(name),
                int.Parse(row["costo"], CultureInfo.InvariantCulture),
                float.Parse(row["atractivo"], CultureInfo.InvariantCulture),
                width,
                height,
                KindOf(name, rule),
                // shortcut: la entrada decorada cuenta como camino por decisiones.md, 16 y no por el CSV; sale si el CSV lo agrega.
                rule.Contains("cuenta como camino") || IdUtil.ToId(name) == EntranceRules.DecoratedEntranceItem,
                rule.Contains("Una por parque") ? 1 : 0,
                int.Parse(row["nivel"], CultureInfo.InvariantCulture),
                EnclosureSizeOf(name),
                CapacityOf(rule),
                ParseCategory(row["categoria"]));
        }

        // "Recinto pequeño" → Small; "Aviario mediano" → Aviary.
        private static RescueRanch.Animals.EnclosureSize EnclosureSizeOf(string name)
        {
            if (name.StartsWith("Aviario", StringComparison.Ordinal)) return RescueRanch.Animals.EnclosureSize.Aviary;
            if (name.EndsWith("mediano", StringComparison.Ordinal)) return RescueRanch.Animals.EnclosureSize.Medium;
            if (name.EndsWith("grande", StringComparison.Ordinal)) return RescueRanch.Animals.EnclosureSize.Large;
            return RescueRanch.Animals.EnclosureSize.Small;
        }

        // "Hasta 3 animales" / "hasta 5 aves" → 3 / 5; sin "hasta N", 0.
        private static int CapacityOf(string rule)
        {
            var match = System.Text.RegularExpressions.Regex.Match(rule, @"[Hh]asta (\d+) (animales|aves)");
            return match.Success ? int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
        }

        /// "Caminos y agua" → PathsAndWater, y así con las 7 categorías.
        public static ItemCategory ParseCategory(string text)
        {
            switch (text)
            {
                case "Caminos y agua": return ItemCategory.PathsAndWater;
                case "Naturaleza": return ItemCategory.Nature;
                case "Recintos y cuidado": return ItemCategory.EnclosuresAndCare;
                case "Juguetes": return ItemCategory.Toys;
                case "Servicios": return ItemCategory.Services;
                case "Negocios": return ItemCategory.Businesses;
                case "Decoración": return ItemCategory.Decoration;
                default: throw new FormatException($"Categoría no reconocida: '{text}'");
            }
        }

        /// "Casilla" → se pinta casilla por casilla; "Objeto" → se coloca entero.
        public static bool ParseChargedPerCell(string text)
        {
            if (text == "Casilla") return true;
            if (text == "Objeto") return false;
            throw new FormatException($"Se cobra por no reconocido: '{text}'");
        }

        // "2x1" → ancho 2, alto 1.
        public static (int width, int height) ParseSize(string size)
        {
            var parts = size.ToLowerInvariant().Split('x');
            if (parts.Length != 2 || !int.TryParse(parts[0], out var w) || !int.TryParse(parts[1], out var h))
                throw new FormatException($"Tamaño inválido: '{size}'");
            return (w, h);
        }

        // El tipo sale del nombre y del texto de la regla porque el CSV no tiene esa columna; el asset lo guarda en un campo editable.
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
