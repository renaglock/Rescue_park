using RescueRanch.Sanctuary;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Crea Datos/Niveles.asset con los valores de economia.csv si no existe. En modo batch:
    /// -executeMethod RescueRanch.EditorTools.LevelTableCreator.Create
    public static class LevelTableCreator
    {
        /// Dónde vive la tabla de niveles.
        public const string AssetPath = "Assets/_Proyecto/Datos/Niveles.asset";

        /// Crea el asset; si ya existe, no lo toca (sus valores se editan en el Inspector).
        [MenuItem("Rescue Ranch/Crear niveles")]
        public static void Create()
        {
            if (AssetDatabase.LoadAssetAtPath<LevelTable>(AssetPath) != null)
            {
                Debug.Log($"[LevelTableCreator] Ya existe {AssetPath}");
                return;
            }

            AssetDatabase.CreateAsset(LevelTable.CreateDefault(), AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[LevelTableCreator] Creado {AssetPath}");
        }
    }
}
