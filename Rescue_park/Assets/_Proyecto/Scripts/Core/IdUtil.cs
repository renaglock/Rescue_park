using System.Globalization;
using System.Text;

namespace RescueRanch.Core
{
    public static class IdUtil
    {
        // "Zorro rojo" → "ZorroRojo": id estable en ASCII para assets, guardado y claves de Localization.
        public static string ToId(string name)
        {
            var id = new StringBuilder();
            var upperNext = true;
            foreach (var c in name.Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                if (!char.IsLetterOrDigit(c)) { upperNext = true; continue; }
                id.Append(upperNext ? char.ToUpperInvariant(c) : c);
                upperNext = false;
            }

            return id.ToString();
        }
    }
}
