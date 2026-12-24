using RescueRanch.Game;
using RescueRanch.Playtest;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Arma las escenas de prueba, que son el santuario con el panel de depuración: Prueba.unity (el parque de muestra, con todas
    /// las especies y monedas ilimitadas) y PruebaDiaUno.unity (una partida nueva, que también juega el piloto automático). En
    /// modo batch: -executeMethod RescueRanch.EditorTools.TestSceneBuilder.Build
    public static class TestSceneBuilder
    {
        public const string ScenePath = GameScenesBuilder.Folder + "/Prueba.unity";
        public const string DayOnePath = GameScenesBuilder.Folder + "/PruebaDiaUno.unity";

        [MenuItem("Rescue Ranch/Armar escena de prueba")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SanctuarySceneBuilder.BuildScene(DayOnePath, (controller, editMode) => AddDebug(controller, editMode));
            SanctuarySceneBuilder.BuildScene(ScenePath, (controller, editMode) =>
            {
                var sample = AddSample(controller, false);
                SceneParts.Set(AddDebug(controller, editMode), "_sample", sample);
            });
        }

        /// Al abrir la escena sola, empieza en el parque de muestra. Para el bosque, con sus misiones y rescates por hacer.
        public static SampleSession AddSample(MonoBehaviour controller, bool forForest)
        {
            var sample = controller.gameObject.AddComponent<SampleSession>();
            var so = new SerializedObject(sample);
            so.FindProperty("_forForest").boolValue = forForest;
            so.ApplyModifiedPropertiesWithoutUndo();
            SceneParts.Set(controller, "_source", sample);
            return sample;
        }

        // La música, el piloto automático y el panel de depuración.
        private static DebugHud AddDebug(SanctuaryController controller, EditModeController editMode)
        {
            var music = SceneParts.Music(new GameObject("Música"));
            SceneParts.Set(controller, "_music", music);
            var room = music.gameObject.AddComponent<MusicRoom>();
            SceneParts.Set(room, "_music", music);
            SceneParts.Set(room, "_scene", controller);
            var hud = controller.gameObject.AddComponent<DebugHud>();
            SceneParts.Set(hud, "_musicRoom", room);
            SceneParts.Set(hud, "_scene", controller);
            SceneParts.Set(hud, "_editMode", editMode);
            var pilot = controller.gameObject.AddComponent<AutopilotRunner>();
            SceneParts.Set(pilot, "_scene", controller);
            SceneParts.Set(hud, "_autopilot", pilot);
            return hud;
        }
    }
}
