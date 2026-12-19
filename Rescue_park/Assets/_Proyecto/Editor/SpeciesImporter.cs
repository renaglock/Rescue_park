using System.IO;
using RescueRanch.Animals;
using RescueRanch.Core;
using UnityEditor;
using UnityEngine;

// El namespace no es RescueRanch.Editor para no tapar a la clase UnityEditor.Editor.
namespace RescueRanch.EditorTools
{
    // Crea o actualiza un asset por especie leyendo ../docs/datos/especies.csv.
    // En modo batch: -executeMethod RescueRanch.EditorTools.SpeciesImporter.Import
    public static class SpeciesImporter
    {
        public const string AssetFolder = "Assets/_Proyecto/Datos/Especies";

        [MenuItem("Rescue Ranch/Importar especies")]
        public static void Import()
        {
            var csvPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "datos", "especies.csv"));
            var rows = CsvParser.ParseWithHeader(File.ReadAllText(csvPath));
            int created = 0, updated = 0;

            foreach (var row in rows)
            {
                var assetPath = $"{AssetFolder}/{IdUtil.ToId(row["especie"])}.asset";
                var species = AssetDatabase.LoadAssetAtPath<SpeciesData>(assetPath);
                if (species == null)
                {
                    species = ScriptableObject.CreateInstance<SpeciesData>();
                    species.ApplyCsvRow(row);
                    AssetDatabase.CreateAsset(species, assetPath);
                    created++;
                }
                else
                {
                    species.ApplyCsvRow(row);
                    EditorUtility.SetDirty(species);
                    updated++;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[SpeciesImporter] {created} especies creadas y {updated} actualizadas desde {csvPath}");
        }
    }
}
