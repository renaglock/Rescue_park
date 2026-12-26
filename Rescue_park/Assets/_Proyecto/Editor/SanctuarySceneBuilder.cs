using System.IO;
using RescueRanch.Game;
using RescueRanch.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRanch.EditorTools
{
    /// Arma la escena del santuario: el parque, el jugador, la cámara, la salida al bosque y la UI. La usan GameScenesBuilder y, con
    /// el panel de depuración encima, TestSceneBuilder.
    public static class SanctuarySceneBuilder
    {
        /// Arma el parque y lo guarda en path. addExtras recibe el parque ya conectado, antes de guardar.
        public static void BuildScene(string path, System.Action<SanctuaryController, EditModeController> addExtras = null)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(SceneParts.ControlsPath);
            if (controls == null) throw new FileNotFoundException("Faltan los controles", SceneParts.ControlsPath);

            var light = SceneParts.GlobalLight();
            var art = SceneParts.LoadArt();
            var feel = SceneParts.Feel();
            var sounds = SceneParts.Sounds();
            var player = SceneParts.Player(art, feel, sounds);
            player.position = new Vector3(2f, -0.9f);
            var camera = SceneParts.FollowCamera(player, feel);

            var park = new GameObject("Parque");
            var controller = park.AddComponent<SanctuaryController>();
            ConnectController(controller, controls, player);
            AddParkViews(park, controller, art, feel, sounds);
            var bed = AddYard(controller, art);

            var dayLight = light.gameObject.AddComponent<DayLightView>();
            SceneParts.Set(dayLight, "_light", light);
            SceneParts.Set(controller, "_dayLight", dayLight);
            var editMode = AddEditMode(park, controller, camera, art);
            SceneParts.Set(editMode, "_sounds", sounds);
            SceneParts.Set(controller, "_ambience", SceneParts.Ambience(player));
            var mover = player.gameObject.AddComponent<PlayerMover>();
            SceneParts.Set(mover, "_controls", controls);
            SceneParts.Set(mover, "_feel", feel);
            var gate = AddGate(controller, editMode, art);
            AddUi(controller, editMode, art, sounds, gate, controls);
            AddRosa(controller, editMode, gate, art, feel, bed);
            addExtras?.Invoke(controller, editMode);
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"[SanctuarySceneBuilder] Escena guardada en {path}");
        }

        private static EditModeController AddEditMode(GameObject park, SanctuaryController controller, Camera camera, ArtLibrary art)
        {
            var editMode = park.AddComponent<EditModeController>();
            SceneParts.Set(editMode, "_scene", controller);
            SceneParts.Set(editMode, "_camera", camera);
            SceneParts.Set(editMode, "_follow", camera.GetComponent<CameraFollow>());
            SceneParts.Set(editMode, "_fit", camera.GetComponent<PixelPerfectFit>());
            var preview = new GameObject("Vista previa").AddComponent<PlacementPreview>();
            preview.transform.SetParent(park.transform, false);
            SceneParts.Set(preview, "_art", art);
            SceneParts.Set(editMode, "_preview", preview);
            return editMode;
        }

        private static void ConnectController(SanctuaryController controller, InputActionAsset controls, Transform player)
        {
            var so = new SerializedObject(controller);
            so.FindProperty("_controls").objectReferenceValue = controls;
            SceneParts.Content(so.FindProperty("_content"));
            so.FindProperty("_player").objectReferenceValue = player;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // El suelo, los objetos y los visitantes del parque, conectados al controlador.
        private static void AddParkViews(GameObject park, SanctuaryController controller, ArtLibrary art, FeelSettings feel, RescueRanch.Audio.SoundPlayer sounds)
        {
            var ground = park.AddComponent<ParkGroundView>();
            var objects = park.AddComponent<ParkObjectsView>();
            var animals = park.AddComponent<AnimalsView>();
            var visitors = park.AddComponent<VisitorCrowdView>();
            foreach (var view in new Object[] { ground, objects, animals, visitors }) SceneParts.Set(view, "_art", art);
            SceneParts.Set(objects, "_feel", feel);
            SceneParts.Set(animals, "_feel", feel);
            SceneParts.Set(animals, "_sounds", sounds);
            SceneParts.Set(visitors, "_feel", feel);
            SceneParts.Set(controller, "_animals", animals);
            SceneParts.Set(controller, "_ground", ground);
            SceneParts.Set(controller, "_objects", objects);
            SceneParts.Set(controller, "_visitors", visitors);
        }

        // El patio, debajo de la grilla: nada se construye encima. La reja vieja del prólogo, el arbusto de bayas y dónde se duerme.
        private static Transform AddYard(SanctuaryController controller, ArtLibrary art)
        {
            var oldGate = SceneParts.Seasonal("Reja vieja", art, "objetos/reja_vieja", "reja_vieja", new Vector3(6f, -2.9f), "sombra_reja");
            var bush = SceneParts.Seasonal("Arbusto de bayas", art, "objetos/objetos", "arbusto_bayas", new Vector3(12.8f, -2.7f));
            var bed = new GameObject("Cama").transform;
            bed.position = new Vector3(10.5f, -2.6f);
            var yard = new GameObject("Patio").AddComponent<YardView>();
            var so = new SerializedObject(yard);
            so.FindProperty("_art").objectReferenceValue = art;
            so.FindProperty("_home").objectReferenceValue = bed;
            SceneParts.SetArray(so.FindProperty("_props"), new Object[] { oldGate, bush });
            so.ApplyModifiedPropertiesWithoutUndo();
            foreach (var (field, value) in new (string, Object)[] { ("_yard", yard), ("_oldGate", oldGate.transform), ("_berryBush", bush.transform), ("_bed", bed) })
                SceneParts.Set(controller, field, value);
            return bed;
        }

        // Rosa y su guía del primer día.
        private static void AddRosa(SanctuaryController controller, EditModeController editMode, ForestGate gate, ArtLibrary art, FeelSettings feel, Transform bed)
        {
            var guide = gate.gameObject.AddComponent<RosaGuide>();
            var gateFields = new SerializedObject(gate);
            foreach (var (field, value) in new (string, Object)[]
                     {
                         ("_scene", controller), ("_editMode", editMode), ("_gate", gate), ("_animals", controller.GetComponent<AnimalsView>()),
                         ("_hud", Object.FindAnyObjectByType<RescueRanch.UI.HudView>()), ("_dialog", Object.FindAnyObjectByType<DialogPlayer>()),
                         ("_rosa", SceneParts.Person("Rosa", art, "personajes/rosa", new Vector3(3.3f, -2.4f))), ("_arrow", SceneParts.Arrow(art, feel)), ("_feel", feel), ("_home", bed),
                         ("_sign", gateFields.FindProperty("_sign").objectReferenceValue), ("_box", gateFields.FindProperty("_box").objectReferenceValue)
                     }) SceneParts.Set(guide, field, value);
            var so = new SerializedObject(guide);
            var moments = so.FindProperty("_moments");
            var names = new[] { "no_pen", "cared", "visitors", "night" };
            moments.arraySize = names.Length;
            for (var i = 0; i < names.Length; i++)
            {
                moments.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue = names[i];
                moments.GetArrayElementAtIndex(i).FindPropertyRelative("story").objectReferenceValue = StoryAssetCreator.Mission(FirstDay.Mission, names[i]);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            SceneParts.Set(controller, "_rosa", guide);
        }

        // La salida al bosque, abajo junto a la entrada: el letrero y la caja de transporte.
        private static ForestGate AddGate(SanctuaryController controller, EditModeController editMode, ArtLibrary art)
        {
            var gate = new GameObject("Salida al bosque").AddComponent<ForestGate>();
            SceneParts.Set(gate, "_scene", controller);
            SceneParts.Set(gate, "_editMode", editMode);
            SceneParts.Set(gate, "_art", art);
            var sign = SceneParts.Seasonal("Letrero del bosque", art, "objetos/letrero", "letrero", new Vector3(1.8f, -2.9f));
            SceneParts.Set(gate, "_sign", sign.transform);
            // El patio le cambia el dibujo con la estación, como a la reja y al arbusto.
            var yard = new SerializedObject(Object.FindAnyObjectByType<YardView>());
            var props = yard.FindProperty("_props");
            props.arraySize++;
            props.GetArrayElementAtIndex(props.arraySize - 1).objectReferenceValue = sign;
            var box = SceneParts.Prop("Caja de transporte", art, art.Get("objetos/rescate", "caja"), new Vector3(2.9f, -1.1f));
            yard.FindProperty("_box").objectReferenceValue = box;
            yard.ApplyModifiedPropertiesWithoutUndo();
            SceneParts.Set(gate, "_box", box);
            SceneParts.Set(gate, "_yard", yard.targetObject);
            SceneParts.Set(controller, "_gate", gate);
            return gate;
        }

        // La ficha de los animales y la ventana de su nombre.
        private static UnityEngine.UIElements.UIDocument AddCard(Transform ui, UnityEngine.UIElements.PanelSettings panel, SanctuaryController controller, RescueRanch.UI.HudView hud,
            ArtLibrary art, InputActionAsset controls, out UnityEngine.UIElements.UIDocument namingDocument)
        {
            var document = UiBuilder.Document(ui, panel, "Ficha.uxml", 12);
            var card = document.gameObject.AddComponent<RescueRanch.UI.AnimalCardView>();
            var inspector = document.gameObject.AddComponent<AnimalInspector>();
            foreach (var (field, value) in new (string, Object)[]
                     {
                         ("_scene", controller), ("_animals", controller.GetComponent<AnimalsView>()), ("_card", card), ("_hud", hud), ("_art", art), ("_controls", controls),
                         ("_naming", UiBuilder.Naming(ui, panel, controls, art, out namingDocument))
                     }) SceneParts.Set(inspector, field, value);
            SceneParts.Set(controller, "_inspector", inspector);
            return document;
        }

        // La UI del juego: el HUD, el panel del modo edición, el recuento del día y los diálogos.
        private static void AddUi(SanctuaryController controller, EditModeController editMode, ArtLibrary art, RescueRanch.Audio.SoundPlayer sounds, ForestGate gate,
            InputActionAsset controls)
        {
            var ui = new GameObject("UI");
            var panel = UiBuilder.Panel();
            var hudDocument = UiBuilder.Document(ui.transform, panel, "Hud.uxml", 0);
            var gameHud = hudDocument.gameObject.AddComponent<RescueRanch.UI.HudView>();
            SceneParts.Set(gameHud, "_art", art);
            UiBuilder.HudTouch(hudDocument);
            var editDocument = UiBuilder.Document(ui.transform, panel, "Edicion.uxml", 5);
            var editView = editDocument.gameObject.AddComponent<RescueRanch.UI.EditView>();
            SceneParts.Set(editView, "_art", art);
            UiBuilder.Touch(editDocument, ("colocar", "<Gamepad>/buttonSouth"), ("mover", "<Gamepad>/rightStickPress"), ("quitar", "<Gamepad>/buttonWest"));
            var editPanel = ui.AddComponent<EditPanel>();
            SceneParts.Set(editPanel, "_scene", controller);
            SceneParts.Set(editPanel, "_editMode", editMode);
            SceneParts.Set(editPanel, "_view", editView);
            var summaryDocument = UiBuilder.Document(ui.transform, panel, "Recuento.uxml", 10);
            var summary = summaryDocument.gameObject.AddComponent<RescueRanch.UI.SummaryView>();
            var dialog = UiBuilder.Dialog(ui.transform, panel, controls, art, out var dialogDocument, hudDocument);
            SceneParts.Set(gate, "_dialog", dialog);
            var cardDocument = AddCard(ui.transform, panel, controller, gameHud, art, controls, out var namingDocument);
            UiBuilder.Layout(ui, panel, sounds, hudDocument, editDocument, summaryDocument, dialogDocument, cardDocument, namingDocument);
            SceneParts.Set(controller, "_sounds", sounds);
            SceneParts.Set(controller, "_hud", gameHud);
            SceneParts.Set(controller, "_summary", summary);
        }
    }
}
