using System;
using System.Collections.Generic;
using System.Text;

namespace RescueRanch.Core
{
    // Lector de CSV (RFC 4180): comas, campos entre comillas y "" como comilla escapada.
    public static class CsvParser
    {
        public static List<string[]> Parse(string text)
        {
            var rows = new List<string[]>();
            var fields = new List<string>();
            var field = new StringBuilder();
            var inQuotes = false;

            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (inQuotes)
                {
                    if (c != '"') field.Append(c);
                    else if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                    else inQuotes = false;
                }
                else if (c == '"') inQuotes = true;
                else if (c == ',') { fields.Add(field.ToString()); field.Clear(); }
                else if (c == '\n' || c == '\r')
                {
                    if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                    EndRow(rows, fields, field);
                }
                else field.Append(c);
            }

            EndRow(rows, fields, field);
            return rows;
        }

        // Cada fila como diccionario columna → valor, usando la primera fila como encabezado.
        public static List<Dictionary<string, string>> ParseWithHeader(string text)
        {
            var rows = Parse(text);
            var result = new List<Dictionary<string, string>>();
            if (rows.Count == 0) return result;
            var header = rows[0];
            for (var r = 1; r < rows.Count; r++)
            {
                if (rows[r].Length != header.Length)
                    throw new FormatException($"La fila {r + 1} tiene {rows[r].Length} columnas y el encabezado {header.Length}");
                var row = new Dictionary<string, string>();
                for (var c = 0; c < header.Length; c++) row[header[c].Trim()] = rows[r][c].Trim();
                result.Add(row);
            }

            return result;
        }

        private static void EndRow(List<string[]> rows, List<string> fields, StringBuilder field)
        {
            fields.Add(field.ToString());
            field.Clear();
            // Una línea vacía no es una fila.
            if (fields.Count > 1 || fields[0].Length > 0) rows.Add(fields.ToArray());
            fields.Clear();
        }
    }
}
