using System.IO;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Missions;
using RescueRanch.Playtest;
using RescueRanch.Sanctuary;
using RescueRanch.View;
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
            BuildScene(ScenePath, true);
        }

        /// Arma el parque en path. Con debug agrega el panel de depuración (F3); la escena Santuario del juego va sin él.
        public static void BuildScene(string path, bool debug)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
            if (controls == null) throw new FileNotFoundException("Faltan los controles", ControlsPath);

            var light = new GameObject("Luz global").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            var art = AssetDatabase.LoadAssetAtPath<ArtLibrary>(ArtGenerator.LibraryPath);
            if (art == null)
            {
                ArtGenerator.Generate();
                art = AssetDatabase.LoadAssetAtPath<ArtLibrary>(ArtGenerator.LibraryPath);
            }

            var bush = Prop("Arbusto de bayas", art, art.Get("objetos/objetos", "arbusto_bayas"), new Vector3(9.5f, 5.2f));
            var bed = Prop("Cama", art, art.Get("objetos/cama", "cama"), new Vector3(9.5f, 2.2f));

            var player = new GameObject("Jugador").transform;
            player.position = new Vector3(6f, 3f);
            Set(player.gameObject.AddComponent<CharacterView>(), "_art", art);
            var rabbit = new GameObject("Conejo").transform;
            Set(rabbit.gameObject.AddComponent<AnimalView>(), "_art", art);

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
            SetArray(so.FindProperty("_missions"), Missions());
            SetArray(so.FindProperty("_neighbors"), Neighbors());
            so.FindProperty("_catalog").objectReferenceValue = Catalog();
            var ground = park.AddComponent<ParkGroundView>();
            var objects = park.AddComponent<ParkObjectsView>();
            var visitors = park.AddComponent<VisitorCrowdView>();
            foreach (var view in new Object[] { ground, objects, visitors }) Set(view, "_art", art);
            so.FindProperty("_ground").objectReferenceValue = ground;
            so.FindProperty("_objects").objectReferenceValue = objects;
            so.FindProperty("_visitors").objectReferenceValue = visitors;
            so.ApplyModifiedPropertiesWithoutUndo();

            var dayLight = light.gameObject.AddComponent<DayLightView>();
            Set(dayLight, "_scene", controller);
            Set(dayLight, "_light", light);
            var editMode = park.AddComponent<EditModeController>();
            Set(editMode, "_scene", controller);
            Set(editMode, "_camera", camera);
            if (debug)
            {
                var hud = park.AddComponent<DebugHud>();
                Set(hud, "_scene", controller);
                Set(hud, "_editMode", editMode);
            }

            Set(player.gameObject.AddComponent<PlayerMover>(), "_scene", controller);

            // La UI del juego: el HUD y el recuento del día.
            var ui = new GameObject("UI");
            var panel = UiBuilder.Panel();
            var hudDocument = UiBuilder.Document(ui.transform, panel, "Hud.uxml", 0);
            var gameHud = hudDocument.gameObject.AddComponent<RescueRanch.UI.HudView>();
            Set(gameHud, "_art", art);
            var summaryDocument = UiBuilder.Document(ui.transform, panel, "Recuento.uxml", 10);
            var summary = summaryDocument.gameObject.AddComponent<RescueRanch.UI.SummaryView>();
            UiBuilder.Layout(ui, panel, hudDocument, summaryDocument);
            Set(controller, "_hud", gameHud);
            Set(controller, "_summary", summary);

            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"[TestSceneBuilder] Escena guardada en {path}");
        }

        // Un objeto fijo de la escena (la cama, el arbusto de bayas) con su sombra, ordenado por su Y.
        private static Transform Prop(string name, ArtLibrary art, Sprite sprite, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            SpriteSort.AddShadow(go.transform, art, false);
            var renderer = new GameObject("Sprite").AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(go.transform, false);
            renderer.sprite = sprite;
            renderer.sortingOrder = SpriteSort.ForY(position.y);
            return go.transform;
        }

        /// Las misiones, en orden (las crea si faltan).
        public static Object[] Missions()
        {
            MissionAssetCreator.Create();
            return AssetDatabase.FindAssets("t:MissionData", new[] { MissionAssetCreator.Folder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<MissionData>(AssetDatabase.GUIDToAssetPath(guid))).OrderBy(m => m.Number).ToArray<Object>();
        }

        /// Los vecinos (los crea si faltan).
        public static Object[] Neighbors()
        {
            NeighborAssetCreator.Create();
            return AssetDatabase.FindAssets("t:NeighborData", new[] { NeighborAssetCreator.Folder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<RescueRanch.Neighbors.NeighborData>(AssetDatabase.GUIDToAssetPath(guid))).ToArray<Object>();
        }

        public static ItemCatalog Catalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogImporter.CatalogPath);
            if (catalog == null) throw new FileNotFoundException("Falta el catálogo: corre antes Rescue Ranch > Importar catálogo", CatalogImporter.CatalogPath);
            return catalog;
        }

        public static void SetArray(SerializedProperty property, Object[] values)
        {
            property.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        public static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
