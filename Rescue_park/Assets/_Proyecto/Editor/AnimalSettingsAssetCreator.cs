using RescueRanch.Animals;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    // Crea Datos/AjustesAnimales.asset si no existe. En modo batch:
    // -executeMethod RescueRanch.EditorTools.AnimalSettingsAssetCreator.Create
    public static class AnimalSettingsAssetCreator
    {
        public const string AssetPath = "Assets/_Proyecto/Datos/AjustesAnimales.asset";

        [MenuItem("Rescue Ranch/Crear ajustes de animales")]
        public static void Create()
        {
            if (AssetDatabase.LoadAssetAtPath<AnimalSettingsAsset>(AssetPath) != null)
            {
                Debug.Log($"[AnimalSettingsAssetCreator] Ya existe {AssetPath}; no se toca");
                return;
            }

            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<AnimalSettingsAsset>(), AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[AnimalSettingsAssetCreator] Creado {AssetPath}");
        }
    }
}
