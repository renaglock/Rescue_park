using System.Collections.Generic;
using System.IO;
using RescueRanch.Core;
using RescueRanch.Sanctuary;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Crea o actualiza un asset por objeto leyendo ../docs/datos/catalogo.csv, y el catálogo que los junta.
    /// En modo batch: -executeMethod RescueRanch.EditorTools.CatalogImporter.Import
    public static class CatalogImporter
    {
        /// Carpeta de los assets de objetos.
        public const string AssetFolder = "Assets/_Proyecto/Datos/Items";
        /// El asset que junta todo el catálogo.
        public const string CatalogPath = "Assets/_Proyecto/Datos/Catalogo.asset";

        /// Importa el CSV completo; una segunda corrida actualiza sin duplicar.
        [MenuItem("Rescue Ranch/Importar catálogo")]
        public static void Import()
        {
            var csvPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "datos", "catalogo.csv"));
            var rows = CsvParser.ParseWithHeader(File.ReadAllText(csvPath));
            // Primero se valida todo, para no dejar el catálogo a medias si una fila viene mal.
            var ids = new HashSet<string>();
            foreach (var row in rows)
            {
                var id = CatalogCsv.ParseRow(row).Id;
                CatalogCsv.ParseCategory(row["categoria"]);
                CatalogCsv.ParseChargedPerCell(row["se_cobra_por"]);
                if (!ids.Add(id)) throw new InvalidDataException($"Id repetido en catalogo.csv: {id}");
            }

            var items = new List<ItemData>();
            int created = 0, updated = 0;

            foreach (var row in rows)
            {
                var assetPath = $"{AssetFolder}/{IdUtil.ToId(row["objeto"])}.asset";
                var item = AssetDatabase.LoadAssetAtPath<ItemData>(assetPath);
                if (item == null)
                {
                    item = ScriptableObject.CreateInstance<ItemData>();
                    item.ApplyCsvRow(row);
                    AssetDatabase.CreateAsset(item, assetPath);
                    created++;
                }
                else
                {
                    item.ApplyCsvRow(row);
                    EditorUtility.SetDirty(item);
                    updated++;
                }

                items.Add(item);
            }

            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ItemCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            catalog.SetItems(items);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            foreach (var guid in AssetDatabase.FindAssets("t:ItemData", new[] { AssetFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!ids.Contains(Path.GetFileNameWithoutExtension(path))) Debug.LogWarning($"[CatalogImporter] {path} ya no está en catalogo.csv");
            }

            Debug.Log($"[CatalogImporter] {created} objetos creados y {updated} actualizados desde {csvPath}");
        }
    }
}
