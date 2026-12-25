using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace RescueRanch.EditorTools
{
    /// Arma Localization: los ajustes del proyecto, el idioma español y la tabla UI con los textos de
    /// Settings/Localization/textos_ui.tsv (la tabla se precarga, así los textos están listos sin esperas, también en la Web), y las caras de los diálogos.
    /// En modo batch: -executeMethod RescueRanch.EditorTools.LocalizationBuilder.Build
    public static class LocalizationBuilder
    {
        public const string Folder = "Assets/_Proyecto/Settings/Localization";
        public const string SourcePath = Folder + "/textos_ui.tsv";
        public const string TableName = "UI";
        public const string LocaleCode = "es";

        [MenuItem("Rescue Ranch/Armar Localization")]
        public static void Build()
        {
            var settings = Settings();
            // El juego empieza en español aunque el sistema esté en otro idioma: es el único idioma por ahora.
            foreach (var selector in settings.GetStartupLocaleSelectors().OfType<SpecificLocaleSelector>()) selector.LocaleId = new LocaleIdentifier(LocaleCode);
            EditorUtility.SetDirty(settings);

            var locale = Spanish();
            var collection = LocalizationEditorSettings.GetStringTableCollection(TableName);
            if (collection == null) collection = LocalizationEditorSettings.CreateStringTableCollection(TableName, Folder);
            var table = collection.GetTable(locale.Identifier) as UnityEngine.Localization.Tables.StringTable;
            if (table == null) table = collection.AddNewTable(locale.Identifier) as UnityEngine.Localization.Tables.StringTable;
            RemoveOld(collection);
            var count = Fill(table);

            collection.SetPreloadTableFlag(true);
            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(table.SharedData);
            EditorUtility.SetDirty(collection);
            StoryAssetCreator.RefreshFaces();
            AssetDatabase.SaveAssets();
            Debug.Log($"[LocalizationBuilder] Tabla {TableName} ({LocaleCode}) con {count} textos");
        }

        // Los ajustes de Localization del proyecto; si no hay, los crea en la carpeta de Settings.
        private static LocalizationSettings Settings()
        {
            var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            if (settings != null) return settings;
            settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>($"{Folder}/Localization Settings.asset");
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                AssetDatabase.CreateAsset(settings, $"{Folder}/Localization Settings.asset");
            }

            LocalizationEditorSettings.ActiveLocalizationSettings = settings;
            return settings;
        }

        private static Locale Spanish()
        {
            var locale = LocalizationEditorSettings.GetLocales().FirstOrDefault(l => l.Identifier.Code == LocaleCode);
            if (locale != null) return locale;
            locale = Locale.CreateLocale(LocaleCode);
            AssetDatabase.CreateAsset(locale, $"{Folder}/Español ({LocaleCode}).asset");
            LocalizationEditorSettings.AddLocale(locale);
            return locale;
        }

        // Una clave que ya no está en el TSV se va de la tabla.
        private static void RemoveOld(StringTableCollection collection)
        {
            var keys = File.ReadAllLines(SourcePath).Select(l => l.Split('\t')[0]).ToHashSet();
            foreach (var key in collection.SharedData.Entries.Select(e => e.Key).Where(k => !keys.Contains(k)).ToList()) collection.RemoveEntry(key);
        }

        // Copia textos_ui.tsv a la tabla (clave<TAB>texto y, si lo dice un vecino, <TAB>su cara; # comenta). Devuelve cuántos textos tiene.
        private static int Fill(UnityEngine.Localization.Tables.StringTable table)
        {
            var count = 0;
            foreach (var line in File.ReadAllLines(SourcePath).Where(l => l.Length > 0 && !l.StartsWith('#')))
            {
                var parts = line.Split('\t');
                if (parts.Length < 2 || parts.Length > 3) throw new InvalidDataException($"{SourcePath}: la línea \"{line}\" no es clave<TAB>texto, con o sin su cara");
                var entry = table.GetEntry(parts[0]) ?? table.AddEntry(parts[0], parts[1]);
                entry.Value = parts[1];
                count++;
            }

            return count;
        }
    }
}
