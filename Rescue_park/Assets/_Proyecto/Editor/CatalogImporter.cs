using System.Collections.Generic;
using System.IO;
using System.Linq;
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
            var ids = ValidateRows(rows);
            var gifts = CreateGifts(ids);
            var items = new List<ItemData>();
            var (created, updated) = ImportRows(rows, items);
            created += ImportGifts(gifts, ids, items);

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

        // Primero se valida todo, para no dejar el catálogo a medias si una fila viene mal. Devuelve los ids.
        private static HashSet<string> ValidateRows(IEnumerable<Dictionary<string, string>> rows)
        {
            var ids = new HashSet<string>();
            foreach (var row in rows)
            {
                var id = CatalogCsv.ParseRow(row).Id;
                CatalogCsv.ParseCategory(row["categoria"]);
                CatalogCsv.ParseChargedPerCell(row["se_cobra_por"]);
                if (!ids.Add(id)) throw new InvalidDataException($"Id repetido en catalogo.csv: {id}");
            }

            return ids;
        }

        // Los regalos se crean recién aquí, para no dejar instancias sueltas si una fila viene mal.
        private static List<ItemData> CreateGifts(HashSet<string> ids)
        {
            var gifts = ItemData.CreateGifts();
            var clash = gifts.Where(g => ids.Contains(g.Id)).Select(g => g.Id).FirstOrDefault();
            if (clash == null) return gifts;
            foreach (var gift in gifts) UnityEngine.Object.DestroyImmediate(gift);
            throw new InvalidDataException($"El regalo {clash} choca con un objeto de catalogo.csv");
        }

        private static (int created, int updated) ImportRows(IEnumerable<Dictionary<string, string>> rows, List<ItemData> items)
        {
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

            return (created, updated);
        }

        // Los regalos de amistad no están en el CSV: se crean una vez y después se ajustan en el Inspector (decisiones.md, 12).
        private static int ImportGifts(List<ItemData> gifts, HashSet<string> ids, List<ItemData> items)
        {
            var created = 0;
            foreach (var gift in gifts)
            {
                ids.Add(gift.Id);
                var assetPath = $"{AssetFolder}/{gift.Id}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<ItemData>(assetPath);
                if (existing == null)
                {
                    AssetDatabase.CreateAsset(gift, assetPath);
                    created++;
                    existing = gift;
                }
                else UnityEngine.Object.DestroyImmediate(gift);

                items.Add(existing);
            }

            return created;
        }
    }
}
