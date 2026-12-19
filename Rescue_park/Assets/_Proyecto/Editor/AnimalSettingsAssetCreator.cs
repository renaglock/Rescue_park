using RescueRanch.Animals;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    // Crea Datos/AjustesAnimales.asset si no existe. Si existe, lo vuelve a guardar sin cambiar sus valores,
    // para que aparezcan los campos nuevos con su valor inicial. En modo batch:
    // -executeMethod RescueRanch.EditorTools.AnimalSettingsAssetCreator.Create
    public static class AnimalSettingsAssetCreator
    {
        public const string AssetPath = "Assets/_Proyecto/Datos/AjustesAnimales.asset";

        [MenuItem("Rescue Ranch/Crear ajustes de animales")]
        public static void Create()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimalSettingsAsset>(AssetPath);
            if (existing != null)
            {
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssets();
                Debug.Log($"[AnimalSettingsAssetCreator] Actualizado {AssetPath}");
                return;
            }

            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<AnimalSettingsAsset>(), AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[AnimalSettingsAssetCreator] Creado {AssetPath}");
        }
    }
}
