using RescueRanch.Sanctuary;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Crea Datos/AjustesEconomia.asset si no existe. Si existe, lo vuelve a guardar sin cambiar sus valores,
    /// para que aparezcan los campos nuevos con su valor inicial. En modo batch:
    /// -executeMethod RescueRanch.EditorTools.EconomySettingsAssetCreator.Create
    public static class EconomySettingsAssetCreator
    {
        /// Dónde viven los ajustes de la economía.
        public const string AssetPath = "Assets/_Proyecto/Datos/AjustesEconomia.asset";

        /// Crea o actualiza el asset.
        [MenuItem("Rescue Ranch/Crear ajustes de economía")]
        public static void Create()
        {
            var existing = AssetDatabase.LoadAssetAtPath<EconomySettingsAsset>(AssetPath);
            if (existing != null)
            {
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssets();
                Debug.Log($"[EconomySettingsAssetCreator] Actualizado {AssetPath}");
                return;
            }

            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<EconomySettingsAsset>(), AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[EconomySettingsAssetCreator] Creado {AssetPath}");
        }
    }
}
