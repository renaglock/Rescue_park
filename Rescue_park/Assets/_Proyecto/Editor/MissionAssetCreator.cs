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

        /// Crea las que faltan. A las que existen solo les llena el nombre del animal y los diálogos que estén vacíos: lo demás se
        /// edita en el Inspector.
        [MenuItem("Rescue Ranch/Crear misiones")]
        public static void Create()
        {
            foreach (var mission in MissionData.CreateDefaults())
            {
                var path = $"{Folder}/{mission.name}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<MissionData>(path);
                if (existing == null)
                {
                    AssetDatabase.CreateAsset(mission, path);
                    Debug.Log($"[MissionAssetCreator] Creada {path}");
                    existing = mission;
                }

                Complete(existing, mission);
                if (existing != mission) Object.DestroyImmediate(mission);
            }

            AssetDatabase.SaveAssets();
        }

        private static void Complete(MissionData asset, MissionData defaults)
        {
            var so = new SerializedObject(asset);
            if (string.IsNullOrEmpty(asset.AnimalName))
            {
                so.FindProperty("_animalName").stringValue = defaults.AnimalName;
                so.FindProperty("_animalSex").intValue = (int)defaults.AnimalSex;
            }

            foreach (var moment in new[] { "letter", "find", "free", "home" })
            {
                var story = so.FindProperty($"_{moment}Story");
                if (story.objectReferenceValue == null) story.objectReferenceValue = StoryAssetCreator.Mission(asset.Number, moment);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
