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
    // Arma desde cero las escenas de prueba: Prueba.unity (el parque de muestra, con todas las especies y monedas ilimitadas) y
    // PruebaDiaUno.unity (una partida nueva, que también juega el piloto automático). En modo batch:
    // -executeMethod RescueRanch.EditorTools.TestSceneBuilder.Build
    public static class TestSceneBuilder
    {
        public const string ScenePath = "Assets/_Proyecto/Escenas/Prueba.unity";
        public const string DayOnePath = "Assets/_Proyecto/Escenas/PruebaDiaUno.unity";
        public const string ControlsPath = "Assets/_Proyecto/Settings/Controles.inputactions";

        [MenuItem("Rescue Ranch/Armar escena de prueba")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildScene(DayOnePath, true);
            BuildScene(ScenePath, true, true);
        }

        /// Arma el parque en path. Con debug agrega el panel de depuración (F3); la escena Santuario del juego va sin él.
        /// samplePark: empieza en el parque de muestra en vez del día 1.
        public static void BuildScene(string path, bool debug, bool samplePark = false)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
            if (controls == null) throw new FileNotFoundException("Faltan los controles", ControlsPath);

            var light = SceneParts.GlobalLight();
            var art = LoadArt();
            var feel = Feel();
            var sounds = Sounds();
            var bush = Prop("Arbusto de bayas", art, art.Get("objetos/objetos", "arbusto_bayas"), new Vector3(9.5f, 5.2f));
            var bed = Prop("Cama", art, art.Get("objetos/cama", "cama"), new Vector3(9.5f, 2.2f));
            var player = CreatePlayer(art, feel, sounds);
            var camera = CreateCamera(player, feel);

            var park = new GameObject("Parque");
            var controller = park.AddComponent<TestSceneController>();
            ConnectController(controller, controls, player, bed, bush, samplePark);
            AddParkViews(park, controller, art, feel, sounds);

            var dayLight = light.gameObject.AddComponent<DayLightView>();
            Set(dayLight, "_scene", controller);
            Set(dayLight, "_light", light);
            var editMode = AddEditMode(park, controller, camera, art);
            if (debug) AddDebug(park, controller, editMode);
            var mover = player.gameObject.AddComponent<PlayerMover>();
            Set(mover, "_scene", controller);
            Set(mover, "_feel", feel);
            AddUi(controller, editMode, art, sounds);
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"[TestSceneBuilder] Escena guardada en {path}");
        }

        private static EditModeController AddEditMode(GameObject park, TestSceneController controller, Camera camera, ArtLibrary art)
        {
            var editMode = park.AddComponent<EditModeController>();
            Set(editMode, "_scene", controller);
            Set(editMode, "_camera", camera);
            Set(editMode, "_follow", camera.GetComponent<CameraFollow>());
            Set(editMode, "_fit", camera.GetComponent<PixelPerfectFit>());
            var preview = new GameObject("Vista previa").AddComponent<PlacementPreview>();
            preview.transform.SetParent(park.transform, false);
            Set(preview, "_art", art);
            Set(editMode, "_preview", preview);
            return editMode;
        }

        // La música, el piloto automático y el panel de depuración.
        private static void AddDebug(GameObject park, TestSceneController controller, EditModeController editMode)
        {
            var music = Music(new GameObject("Música"));
            Set(controller, "_music", music);
            var room = music.gameObject.AddComponent<MusicRoom>();
            Set(room, "_music", music);
            Set(room, "_scene", controller);
            var hud = park.AddComponent<DebugHud>();
            Set(hud, "_musicRoom", room);
            Set(hud, "_scene", controller);
            Set(hud, "_editMode", editMode);
            var pilot = park.AddComponent<AutopilotRunner>();
            Set(pilot, "_scene", controller);
            Set(hud, "_autopilot", pilot);
        }

        /// Arte/Arte.asset; lo genera si falta.
        public static ArtLibrary LoadArt()
        {
            var art = AssetDatabase.LoadAssetAtPath<ArtLibrary>(ArtGenerator.LibraryPath);
            if (art != null) return art;
            ArtGenerator.Generate();
            return AssetDatabase.LoadAssetAtPath<ArtLibrary>(ArtGenerator.LibraryPath);
        }

        private static Transform CreatePlayer(ArtLibrary art, FeelSettings feel, RescueRanch.Audio.SoundPlayer sounds)
        {
            var player = new GameObject("Jugador").transform;
            player.position = new Vector3(6f, 3f);
            Set(player.gameObject.AddComponent<CharacterView>(), "_art", art);
            var playerFeel = player.gameObject.AddComponent<PlayerFeel>();
            Set(playerFeel, "_art", art);
            Set(playerFeel, "_feel", feel);
            Set(playerFeel, "_sounds", sounds);
            return player;
        }

        private static Camera CreateCamera(Transform player, FeelSettings feel)
        {
            var camera = SceneParts.PixelCamera(player.position);
            var follow = camera.gameObject.AddComponent<CameraFollow>();
            Set(follow, "_target", player);
            Set(follow, "_feel", feel);
            return camera;
        }

        private static void ConnectController(TestSceneController controller, InputActionAsset controls, Transform player, Transform bed,
            Transform bush, bool samplePark)
        {
            var settings = AssetDatabase.LoadAssetAtPath<AnimalSettingsAsset>(AnimalSettingsAssetCreator.AssetPath);
            var so = new SerializedObject(controller);
            so.FindProperty("_controls").objectReferenceValue = controls;
            so.FindProperty("_samplePark").boolValue = samplePark;
            SetArray(so.FindProperty("_species"), Species());
            so.FindProperty("_animalSettings").objectReferenceValue = settings;
            so.FindProperty("_economySettings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EconomySettingsAsset>(EconomySettingsAssetCreator.AssetPath);
            so.FindProperty("_levels").objectReferenceValue = AssetDatabase.LoadAssetAtPath<LevelTable>(LevelTableCreator.AssetPath);
            so.FindProperty("_player").objectReferenceValue = player;
            so.FindProperty("_bed").objectReferenceValue = bed;
            so.FindProperty("_berryBush").objectReferenceValue = bush;
            SetArray(so.FindProperty("_missions"), Missions());
            SetArray(so.FindProperty("_neighbors"), Neighbors());
            so.FindProperty("_catalog").objectReferenceValue = Catalog();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // El suelo, los objetos y los visitantes del parque, conectados al controlador.
        private static void AddParkViews(GameObject park, TestSceneController controller, ArtLibrary art, FeelSettings feel, RescueRanch.Audio.SoundPlayer sounds)
        {
            var ground = park.AddComponent<ParkGroundView>();
            var objects = park.AddComponent<ParkObjectsView>();
            var animals = park.AddComponent<AnimalsView>();
            var visitors = park.AddComponent<VisitorCrowdView>();
            foreach (var view in new Object[] { ground, objects, animals, visitors }) Set(view, "_art", art);
            Set(objects, "_feel", feel);
            Set(objects, "_sounds", sounds);
            Set(animals, "_feel", feel);
            Set(animals, "_sounds", sounds);
            Set(visitors, "_feel", feel);
            Set(controller, "_animals", animals);
            Set(controller, "_ground", ground);
            Set(controller, "_objects", objects);
            Set(controller, "_visitors", visitors);
        }

        // La UI del juego: el HUD, el panel del modo edición y el recuento del día.
        private static void AddUi(TestSceneController controller, EditModeController editMode, ArtLibrary art, RescueRanch.Audio.SoundPlayer sounds)
        {
            var ui = new GameObject("UI");
            var panel = UiBuilder.Panel();
            var hudDocument = UiBuilder.Document(ui.transform, panel, "Hud.uxml", 0);
            var gameHud = hudDocument.gameObject.AddComponent<RescueRanch.UI.HudView>();
            Set(gameHud, "_art", art);
            var editDocument = UiBuilder.Document(ui.transform, panel, "Edicion.uxml", 5);
            var editView = editDocument.gameObject.AddComponent<RescueRanch.UI.EditView>();
            Set(editView, "_art", art);
            var editPanel = ui.AddComponent<EditPanel>();
            Set(editPanel, "_scene", controller);
            Set(editPanel, "_editMode", editMode);
            Set(editPanel, "_view", editView);
            var summaryDocument = UiBuilder.Document(ui.transform, panel, "Recuento.uxml", 10);
            var summary = summaryDocument.gameObject.AddComponent<RescueRanch.UI.SummaryView>();
            UiBuilder.Layout(ui, panel, sounds, hudDocument, editDocument, summaryDocument);
            Set(controller, "_sounds", sounds);
            Set(controller, "_hud", gameHud);
            Set(controller, "_summary", summary);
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

        public const string FeelPath = "Assets/_Proyecto/Datos/Sensaciones.asset";

        /// Los ajustes de sensación (Datos/Sensaciones.asset); lo crea con los valores por defecto si falta.
        public static FeelSettings Feel()
        {
            var feel = AssetDatabase.LoadAssetAtPath<FeelSettings>(FeelPath);
            if (feel != null) return feel;
            feel = ScriptableObject.CreateInstance<FeelSettings>();
            AssetDatabase.CreateAsset(feel, FeelPath);
            AssetDatabase.SaveAssets();
            return feel;
        }

        /// Un objeto "Sonido" con el SoundPlayer de la escena, por el grupo Efectos del mezclador.
        public static RescueRanch.Audio.SoundPlayer Sounds()
        {
            if (SoundGenerator.Mixer() == null || SoundGenerator.Clips().Any(c => c == null)) SoundGenerator.Generate();
            var go = new GameObject("Sonido");
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = SoundGenerator.Group("Efectos");
            var player = go.AddComponent<RescueRanch.Audio.SoundPlayer>();
            var so = new SerializedObject(player);
            SetArray(so.FindProperty("_clips"), SoundGenerator.Clips());
            so.ApplyModifiedPropertiesWithoutUndo();
            return player;
        }

        /// La música del juego sobre ese objeto, con la biblioteca de Datos/Musica.asset (la genera si falta).
        public static RescueRanch.Game.GameMusic Music(GameObject host)
        {
            var library = AssetDatabase.LoadAssetAtPath<RescueRanch.Audio.MusicLibrary>(MusicLibraryBuilder.LibraryPath);
            if (library == null)
            {
                MusicGenerator.Generate();
                library = AssetDatabase.LoadAssetAtPath<RescueRanch.Audio.MusicLibrary>(MusicLibraryBuilder.LibraryPath);
            }

            var manager = host.AddComponent<RescueRanch.Audio.MusicManager>();
            Set(manager, "_library", library);
            Set(manager, "_group", SoundGenerator.Group("Música"));
            return host.AddComponent<RescueRanch.Game.GameMusic>();
        }

        /// Las 16 especies.
        public static Object[] Species()
        {
            var species = AssetDatabase.FindAssets("t:SpeciesData", new[] { SpeciesImporter.AssetFolder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<SpeciesData>(AssetDatabase.GUIDToAssetPath(guid))).ToArray<Object>();
            return species.Length > 0 ? species : throw new FileNotFoundException("Faltan las especies: corre antes Rescue Ranch > Importar especies");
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
