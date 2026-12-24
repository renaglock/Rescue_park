using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using RescueRanch.Animals;

namespace RescueRanch.Game
{
    /// Las reglas para ponerle nombre a un animal (gdd.md, "Ficha y reproducción de cada animal"): de 1 a 12 letras, sin repetir el
    /// de otro del santuario y sin palabras ofensivas.
    public static class AnimalNames
    {
        /// Lo más largo que puede ser.
        public const int MaxLength = 12;

        /// Si ese nombre le sirve al animal; el que ya tiene, siempre. all: todos los del santuario; banned: las palabras ofensivas,
        /// separadas por comas (con * al final, también las que empiezan así).
        public static NameError Check(string name, AnimalState animal, IEnumerable<AnimalState> all, string banned)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (all == null) throw new ArgumentNullException(nameof(all));
            var clean = Clean(name);
            var plain = Plain(clean);
            if (plain.Length == 0) return NameError.Empty;
            if (clean == animal.name) return NameError.None;
            if (clean.Length > MaxLength) return NameError.TooLong;
            if (all.Any(a => a != animal && Plain(a.name) == plain)) return NameError.Repeated;
            return IsRude(clean, banned) ? NameError.Rude : NameError.None;
        }

        /// Le pone el nombre si sirve.
        public static NameError Rename(AnimalState animal, string name, IEnumerable<AnimalState> all, string banned)
        {
            var error = Check(name, animal, all, banned);
            if (error == NameError.None) animal.name = Clean(name);
            return error;
        }

        /// Ideas de la lista (separada por comas) que nadie usa. seed cambia cuáles salen.
        public static List<string> Ideas(string names, IEnumerable<AnimalState> all, int count, int seed)
        {
            var used = new HashSet<string>(all.Select(a => Plain(a.name)));
            var free = Split(names).Where(n => !used.Contains(Plain(n))).ToList();
            var ideas = new List<string>();
            for (var i = 0; i < Math.Min(count, free.Count); i++) ideas.Add(free[(Math.Abs(seed) + i) % free.Count]);
            return ideas;
        }

        // Palabra por palabra, para no rechazar a Penélope; y todo junto, por «p u t a».
        private static bool IsRude(string name, string banned)
        {
            var words = name.Split(' ').Append(name).Select(w => Plain(w, true)).ToList();
            return Split(banned).Any(b =>
            {
                var root = Plain(b, true);
                return words.Any(w => b.EndsWith('*') ? w.StartsWith(root, StringComparison.Ordinal) : w == root || w == root + "s");
            });
        }

        // Sin espacios de más ni < >, que en los letreros son etiquetas de formato.
        private static string Clean(string name) => string.Join(" ", (name ?? "").Split(new[] { ' ', '\t', '\n', '\r', '<', '>' }, StringSplitOptions.RemoveEmptyEntries));

        private static IEnumerable<string> Split(string list) => list.Split(',').Select(n => n.Trim()).Where(n => n.Length > 0);

        // Sin tildes, espacios ni mayúsculas, para comparar: «Piñón» y «pinon» son el mismo nombre. keepEnye: ahí la ñ sí importa.
        private static string Plain(string text, bool keepEnye = false)
        {
            var plain = new StringBuilder();
            var source = (text ?? "").Normalize(NormalizationForm.FormC).ToLowerInvariant();
            foreach (var c in (keepEnye ? source.Replace("ñ", "nn") : source).Normalize(NormalizationForm.FormD))
                if (char.IsLetterOrDigit(c) && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) plain.Append(c);
            return plain.ToString();
        }
    }
}
