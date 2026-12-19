using RescueRanch.Missions;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Crea las 6 misiones del GDD en Datos/Misiones si no existen. En modo batch:
    /// -executeMethod RescueRanch.EditorTools.MissionAssetCreator.Create
    public static class MissionAssetCreator
    {
        /// Dónde viven las misiones.
        public const string Folder = "Assets/_Proyecto/Datos/Misiones";

        /// Crea las que faltan; las que existen no se tocan (sus valores se editan en el Inspector).
        [MenuItem("Rescue Ranch/Crear misiones")]
        public static void Create()
        {
            foreach (var mission in MissionData.CreateDefaults())
            {
                var path = $"{Folder}/{mission.name}.asset";
                if (AssetDatabase.LoadAssetAtPath<MissionData>(path) != null)
                {
                    Object.DestroyImmediate(mission);
                    continue;
                }

                AssetDatabase.CreateAsset(mission, path);
                Debug.Log($"[MissionAssetCreator] Creada {path}");
            }

            AssetDatabase.SaveAssets();
        }
    }
}
