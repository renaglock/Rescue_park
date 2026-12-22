using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Game;
using RescueRanch.Sanctuary;
using RescueRanch.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.EditorTools
{
    /// Arma las escenas del juego y las pone en Build Settings, en orden: Boot (GameRoot y el fundido), MenuPrincipal y
    /// Santuario (el parque de la escena de prueba, sin el panel de depuración). En modo batch:
    /// -executeMethod RescueRanch.EditorTools.GameScenesBuilder.Build
    public static class GameScenesBuilder
    {
        public const string Folder = "Assets/_Proyecto/Escenas";
        public const string BootPath = Folder + "/Boot.unity";
        public const string MenuPath = Folder + "/" + GameRoot.MenuScene + ".unity";
        public const string SanctuaryPath = Folder + "/" + GameRoot.SanctuaryScene + ".unity";

        [MenuItem("Rescue Ranch/Armar escenas del juego")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildBoot();
            BuildMenu();
            TestSceneBuilder.BuildScene(SanctuaryPath, false);
            EditorBuildSettings.scenes = new[] { BootPath, MenuPath, SanctuaryPath }.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[GameScenesBuilder] Boot, MenuPrincipal y Santuario armadas y en Build Settings");
        }

        // Cada escena carga el PanelSettings después de NewScene: abrir una escena descarga los assets que nada usa, y una
        // referencia de antes queda vacía.
        private static void BuildBoot()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var panel = UiBuilder.Panel();
            Camera("Cámara de Boot");
            var go = new GameObject("GameRoot");
            var root = go.AddComponent<GameRoot>();
            var so = new SerializedObject(root);
            so.FindProperty("_catalog").objectReferenceValue = TestSceneBuilder.Catalog();
            var species = AssetDatabase.FindAssets("t:SpeciesData", new[] { SpeciesImporter.AssetFolder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<SpeciesData>(AssetDatabase.GUIDToAssetPath(guid))).ToArray<Object>();
            if (species.Length == 0) throw new System.InvalidOperationException("Faltan las especies: corre antes Rescue Ranch > Importar especies");
            TestSceneBuilder.SetArray(so.FindProperty("_species"), species);
            so.FindProperty("_animalSettings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AnimalSettingsAsset>(AnimalSettingsAssetCreator.AssetPath);
            so.FindProperty("_economySettings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EconomySettingsAsset>(EconomySettingsAssetCreator.AssetPath);
            so.FindProperty("_levels").objectReferenceValue = AssetDatabase.LoadAssetAtPath<LevelTable>(LevelTableCreator.AssetPath);
            TestSceneBuilder.SetArray(so.FindProperty("_missions"), TestSceneBuilder.Missions());
            TestSceneBuilder.SetArray(so.FindProperty("_neighbors"), TestSceneBuilder.Neighbors());
            so.FindProperty("_mixer").objectReferenceValue = SoundGenerator.Mixer();
            // El que escucha va aquí y no en las cámaras: así no se corta el sonido entre una escena y otra.
            go.AddComponent<AudioListener>();
            so.FindProperty("_music").objectReferenceValue = TestSceneBuilder.Music(go);
            // El fundido va encima de todas las pantallas.
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.sortingOrder = 1000;
            so.FindProperty("_fader").objectReferenceValue = go.AddComponent<SceneFader>();
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, BootPath);
        }

        private static void BuildMenu()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var panel = UiBuilder.Panel();
            Camera("Main Camera").tag = "MainCamera";
            var ui = new GameObject("UI");
            var menuDocument = UiBuilder.Document(ui.transform, panel, "Menu.uxml", 0);
            var optionsDocument = UiBuilder.Document(ui.transform, panel, "Opciones.uxml", 10);
            UiBuilder.Layout(ui, panel, TestSceneBuilder.Sounds(), menuDocument, optionsDocument);
            var controller = ui.AddComponent<MainMenuController>();
            TestSceneBuilder.Set(controller, "_mixer", SoundGenerator.Mixer());
            TestSceneBuilder.Set(controller, "_menu", menuDocument.gameObject.AddComponent<MenuView>());
            TestSceneBuilder.Set(controller, "_options", optionsDocument.gameObject.AddComponent<OptionsView>());
            EditorSceneManager.SaveScene(scene, MenuPath);
        }

        private static GameObject Camera(string name)
        {
            var go = new GameObject(name);
            var camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.orthographic = true;
            return go;
        }
    }
}
