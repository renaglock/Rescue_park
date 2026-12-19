using RescueRanch.Neighbors;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Crea Rosa, Ana y Tito en Datos/Vecinos si no existen. En modo batch:
    /// -executeMethod RescueRanch.EditorTools.NeighborAssetCreator.Create
    public static class NeighborAssetCreator
    {
        /// Dónde viven los vecinos.
        public const string Folder = "Assets/_Proyecto/Datos/Vecinos";

        /// Crea los que faltan; los que existen no se tocan (sus valores se editan en el Inspector).
        [MenuItem("Rescue Ranch/Crear vecinos")]
        public static void Create()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Proyecto/Datos", "Vecinos");
            foreach (var neighbor in NeighborData.CreateDefaults())
            {
                var path = $"{Folder}/{neighbor.name}.asset";
                if (AssetDatabase.LoadAssetAtPath<NeighborData>(path) != null)
                {
                    Object.DestroyImmediate(neighbor);
                    continue;
                }

                AssetDatabase.CreateAsset(neighbor, path);
                Debug.Log($"[NeighborAssetCreator] Creado {path}");
            }

            AssetDatabase.SaveAssets();
        }
    }
}
