using System.IO;
using RescueRanch.Game;
using RescueRanch.Playtest;
using RescueRanch.UI;
using RescueRanch.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRanch.EditorTools
{
    /// Arma Bosque.unity: el mapa de Datos/Mapas/Bosque.txt, el jugador, Rosa, la cámara y la UI. La llama GameScenesBuilder.
    public static class ForestSceneBuilder
    {
        public const string ScenePath = GameScenesBuilder.Folder + "/" + GameRoot.ForestScene + ".unity";
        private const string MapPath = "Assets/_Proyecto/Datos/Mapas/Bosque.txt";

        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(TestSceneBuilder.ControlsPath);
            var map = AssetDatabase.LoadAssetAtPath<TextAsset>(MapPath);
            if (map == null) throw new FileNotFoundException("Falta el mapa del bosque", MapPath);
            var (art, feel, sounds) = (TestSceneBuilder.LoadArt(), TestSceneBuilder.Feel(), TestSceneBuilder.Sounds());
            var light = SceneParts.GlobalLight();
            var dayLight = light.gameObject.AddComponent<DayLightView>();
            TestSceneBuilder.Set(dayLight, "_light", light);
            var player = SceneParts.Player(art, feel, sounds);
            var mover = player.gameObject.AddComponent<PlayerMover>();
            TestSceneBuilder.Set(mover, "_controls", controls);
            TestSceneBuilder.Set(mover, "_feel", feel);
            SceneParts.FollowCamera(player, feel);

            var forest = new GameObject("Bosque");
            var view = forest.AddComponent<FieldMapView>();
            TestSceneBuilder.Set(view, "_art", art);
            var controller = forest.AddComponent<ForestController>();
            var so = new SerializedObject(controller);
            SceneParts.Content(so.FindProperty("_content"));
            so.ApplyModifiedPropertiesWithoutUndo();
            foreach (var (field, value) in new (string, Object)[]
                     {
                         ("_controls", controls), ("_mapText", map), ("_art", art), ("_feel", feel), ("_sounds", sounds), ("_mapView", view), ("_player", mover),
                         ("_rosa", SceneParts.Person("Rosa", art, "personajes/rosa", Vector3.zero)), ("_dayLight", dayLight)
                     }) TestSceneBuilder.Set(controller, field, value);
            AddUi(controller, controls);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void AddUi(ForestController controller, InputActionAsset controls)
        {
            var ui = new GameObject("UI");
            var panel = UiBuilder.Panel();
            var art = TestSceneBuilder.LoadArt();
            var hudDocument = UiBuilder.Document(ui.transform, panel, "Hud.uxml", 0);
            var hud = hudDocument.gameObject.AddComponent<HudView>();
            TestSceneBuilder.Set(hud, "_art", art);
            var fieldDocument = UiBuilder.Document(ui.transform, panel, "Campo.uxml", 5);
            var field = fieldDocument.gameObject.AddComponent<FieldView>();
            TestSceneBuilder.Set(field, "_art", art);
            var dialog = UiBuilder.Dialog(ui.transform, panel, controls, out var dialogDocument, hudDocument, fieldDocument);
            UiBuilder.Layout(ui, panel, Object.FindAnyObjectByType<Audio.SoundPlayer>(), hudDocument, fieldDocument, dialogDocument);
            TestSceneBuilder.Set(controller, "_hud", hud);
            TestSceneBuilder.Set(controller, "_field", field);
            TestSceneBuilder.Set(controller, "_dialog", dialog);
        }
    }
}
