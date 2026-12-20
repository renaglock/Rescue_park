using System.IO;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Missions;
using RescueRanch.Playtest;
using RescueRanch.Sanctuary;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace RescueRanch.EditorTools
{
    // Arma Escenas/Prueba.unity desde cero: cámara Pixel Perfect que sigue al personaje, luz global,
    // la grilla de prueba con el conejo y el modo edición. En modo batch:
    // -executeMethod RescueRanch.EditorTools.TestSceneBuilder.Build
    public static class TestSceneBuilder
    {
        public const string ScenePath = "Assets/_Proyecto/Escenas/Prueba.unity";
        public const string ControlsPath = "Assets/_Proyecto/Settings/Controles.inputactions";

        [MenuItem("Rescue Ranch/Armar escena de prueba")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
            if (controls == null) throw new FileNotFoundException("Faltan los controles", ControlsPath);

            var light = new GameObject("Luz global").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            var bush = Square("Arbusto de bayas", new Color32(70, 120, 60, 255), ParkView.ObjectOrder, new Vector3(9.5f, 5.5f), new Vector3(1f, 1f, 1f));
            var bed = Square("Cama", new Color32(170, 60, 70, 255), ParkView.ObjectOrder, new Vector3(9.5f, 2.5f), new Vector3(1f, 1.5f, 1f));

            var player = Square("Jugador", new Color32(236, 120, 72, 255), ParkView.PlayerOrder, new Vector3(6f, 3f), new Vector3(0.75f, 1.25f, 1f));
            var rabbit = Square("Conejo", new Color32(245, 240, 230, 255), ParkView.AnimalOrder, Vector3.zero, new Vector3(0.75f, 0.75f, 1f));

            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraGo.transform.position = new Vector3(player.position.x, player.position.y, -10f);
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 180f / 16f / 2f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(40, 44, 52, 255);
            cameraGo.AddComponent<AudioListener>();
            cameraGo.AddComponent<UniversalAdditionalCameraData>();
            // Los mismos valores que la Main Camera de SampleScene (CLAUDE.md: no se cambian).
            var pixelPerfect = cameraGo.AddComponent<PixelPerfectCamera>();
            pixelPerfect.assetsPPU = 16;
            pixelPerfect.refResolutionX = 320;
            pixelPerfect.refResolutionY = 180;
            pixelPerfect.cropFrame = PixelPerfectCamera.CropFrame.Letterbox;
            pixelPerfect.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            // Muestra más parque en las pantallas alargadas en vez de franjas (PixelFit).
            cameraGo.AddComponent<RescueRanch.View.PixelPerfectFit>();
            Set(cameraGo.AddComponent<CameraFollow>(), "_target", player);

            var park = new GameObject("Parque");
            var controller = park.AddComponent<TestSceneController>();
            var settings = AssetDatabase.LoadAssetAtPath<AnimalSettingsAsset>(AnimalSettingsAssetCreator.AssetPath);
            var species = AssetDatabase.LoadAssetAtPath<SpeciesData>($"{SpeciesImporter.AssetFolder}/Conejo.asset");
            var so = new SerializedObject(controller);
            so.FindProperty("_controls").objectReferenceValue = controls;
            so.FindProperty("_rabbitSpecies").objectReferenceValue = species;
            so.FindProperty("_animalSettings").objectReferenceValue = settings;
            so.FindProperty("_economySettings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EconomySettingsAsset>(EconomySettingsAssetCreator.AssetPath);
            so.FindProperty("_levels").objectReferenceValue = AssetDatabase.LoadAssetAtPath<LevelTable>(LevelTableCreator.AssetPath);
            so.FindProperty("_player").objectReferenceValue = player;
            so.FindProperty("_rabbit").objectReferenceValue = rabbit;
            so.FindProperty("_bed").objectReferenceValue = bed;
            so.FindProperty("_berryBush").objectReferenceValue = bush;
            MissionAssetCreator.Create();
            var missions = so.FindProperty("_missions");
            var missionAssets = AssetDatabase.FindAssets("t:MissionData", new[] { MissionAssetCreator.Folder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<MissionData>(AssetDatabase.GUIDToAssetPath(guid))).OrderBy(m => m.Number).ToList();
            missions.arraySize = missionAssets.Count;
            for (var i = 0; i < missionAssets.Count; i++) missions.GetArrayElementAtIndex(i).objectReferenceValue = missionAssets[i];
            NeighborAssetCreator.Create();
            var neighbors = so.FindProperty("_neighbors");
            var neighborAssets = AssetDatabase.FindAssets("t:NeighborData", new[] { NeighborAssetCreator.Folder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<RescueRanch.Neighbors.NeighborData>(AssetDatabase.GUIDToAssetPath(guid))).ToList();
            neighbors.arraySize = neighborAssets.Count;
            for (var i = 0; i < neighborAssets.Count; i++) neighbors.GetArrayElementAtIndex(i).objectReferenceValue = neighborAssets[i];
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogImporter.CatalogPath);
            if (catalog == null) throw new FileNotFoundException("Falta el catálogo: corre antes Rescue Ranch > Importar catálogo", CatalogImporter.CatalogPath);
            so.FindProperty("_catalog").objectReferenceValue = catalog;
            so.ApplyModifiedPropertiesWithoutUndo();

            Set(park.AddComponent<ParkView>(), "_scene", controller);
            Set(park.AddComponent<VisitorView>(), "_scene", controller);
            var dayLight = light.gameObject.AddComponent<DayLightView>();
            Set(dayLight, "_scene", controller);
            Set(dayLight, "_light", light);
            var editMode = park.AddComponent<EditModeController>();
            Set(editMode, "_scene", controller);
            Set(editMode, "_camera", camera);
            var hud = park.AddComponent<DebugHud>();
            Set(hud, "_scene", controller);
            Set(hud, "_editMode", editMode);
            Set(player.gameObject.AddComponent<PlayerMover>(), "_scene", controller);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[TestSceneBuilder] Escena guardada en {ScenePath}");
        }

        private static Transform Square(string name, Color color, int order, Vector3 position, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.transform.localScale = scale;
            // El sprite se genera al jugar (PixelSquare); aquí solo queda el renderer con su color.
            go.AddComponent<SpriteRenderer>().sortingOrder = order;
            var so = new SerializedObject(go.AddComponent<SquareSprite>());
            so.FindProperty("_color").colorValue = color;
            so.ApplyModifiedPropertiesWithoutUndo();
            return go.transform;
        }

        private static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
