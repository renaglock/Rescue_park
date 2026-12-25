using System.IO;
using RescueRanch.Game;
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
            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(SceneParts.ControlsPath);
            var map = AssetDatabase.LoadAssetAtPath<TextAsset>(MapPath);
            if (map == null) throw new FileNotFoundException("Falta el mapa del bosque", MapPath);
            var (art, feel, sounds) = (SceneParts.LoadArt(), SceneParts.Feel(), SceneParts.Sounds());
            var light = SceneParts.GlobalLight();
            var dayLight = light.gameObject.AddComponent<DayLightView>();
            SceneParts.Set(dayLight, "_light", light);
            var player = SceneParts.Player(art, feel, sounds);
            var mover = player.gameObject.AddComponent<PlayerMover>();
            SceneParts.Set(mover, "_controls", controls);
            SceneParts.Set(mover, "_feel", feel);
            SceneParts.FollowCamera(player, feel);

            var forest = new GameObject("Bosque");
            var view = forest.AddComponent<FieldMapView>();
            foreach (var (field, value) in new (string, Object)[] { ("_art", art), ("_feel", feel), ("_player", player) }) SceneParts.Set(view, field, value);
            var forage = forest.AddComponent<ForageView>();
            SceneParts.Set(forage, "_map", view);
            SceneParts.Set(forage, "_art", art);
            var sites = forest.AddComponent<RescueSites>();
            var rosa = SceneParts.Person("Rosa", art, "personajes/rosa", Vector3.zero);
            foreach (var (field, value) in new (string, Object)[] { ("_view", view), ("_art", art), ("_feel", feel), ("_sounds", sounds), ("_rosa", rosa) })
                SceneParts.Set(sites, field, value);
            var controller = forest.AddComponent<ForestController>();
            var so = new SerializedObject(controller);
            SceneParts.Content(so.FindProperty("_content"));
            so.ApplyModifiedPropertiesWithoutUndo();
            foreach (var (field, value) in new (string, Object)[]
                     {
                         ("_controls", controls), ("_mapText", map), ("_sounds", sounds), ("_mapView", view), ("_player", mover), ("_dayLight", dayLight),
                         ("_forageView", forage), ("_sites", sites), ("_ambience", SceneParts.Ambience(player))
                     }) SceneParts.Set(controller, field, value);
            SceneParts.Set(controller, "_arrow", SceneParts.Arrow(art, feel));
            TestSceneBuilder.AddSample(controller, true);
            AddUi(controller, controls);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void AddUi(ForestController controller, InputActionAsset controls)
        {
            var ui = new GameObject("UI");
            var panel = UiBuilder.Panel();
            var art = SceneParts.LoadArt();
            var hudDocument = UiBuilder.Document(ui.transform, panel, "Hud.uxml", 0);
            var hud = hudDocument.gameObject.AddComponent<HudView>();
            SceneParts.Set(hud, "_art", art);
            UiBuilder.HudTouch(hudDocument);
            var fieldDocument = UiBuilder.Document(ui.transform, panel, "Campo.uxml", 5);
            var field = fieldDocument.gameObject.AddComponent<FieldView>();
            SceneParts.Set(field, "_art", art);
            var dialog = UiBuilder.Dialog(ui.transform, panel, controls, art, out var dialogDocument, hudDocument, fieldDocument);
            var naming = UiBuilder.Naming(ui.transform, panel, controls, art, out var namingDocument);
            UiBuilder.Layout(ui, panel, Object.FindAnyObjectByType<Audio.SoundPlayer>(), hudDocument, fieldDocument, dialogDocument, namingDocument);
            SceneParts.Set(controller, "_naming", naming);
            SceneParts.Set(controller, "_hud", hud);
            SceneParts.Set(controller, "_field", field);
            SceneParts.Set(controller, "_dialog", dialog);
        }
    }
}
