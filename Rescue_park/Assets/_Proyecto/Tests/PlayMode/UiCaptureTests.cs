using System.Collections;
using NUnit.Framework;
using RescueRanch.Game;
using RescueRanch.Saving;
using RescueRanch.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace RescueRanch.Tests
{
    /// Capturas de las pantallas de UI Toolkit (tarea 5) para compararlas con docs/maquetas. Quedan en Logs/capturas/ui/.
    [Category("Capturas")]
    public class UiCaptureTests
    {
        private const string Task = "ui";

        [UnityTest]
        public IEnumerator HudAndSummary_Captured()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/PruebaDiaUno.unity");
            for (var i = 0; i < 10; i++) yield return null;
            var scene = Object.FindAnyObjectByType<SanctuaryController>();
            yield return Captures.Take(Task, "hud");
            scene.Sleep();
            yield return null;
            yield return Captures.Take(Task, "hud_aviso");
            scene.Session.Tick(scene.Session.Clock.SecondsUntil(scene.Session.Content.Economy.sleepFromHour));
            Assert.AreEqual(Game.SleepResult.Slept, scene.Sleep());
            yield return new WaitForSecondsRealtime(SummaryView.EntrySeconds / 2f);
            yield return Captures.Take(Task, "recuento_entrando");
            yield return new WaitForSecondsRealtime(SummaryView.EntrySeconds);
            yield return Captures.Take(Task, "recuento");
        }

        [UnityTest]
        public IEnumerator MenuAndOptions_Captured()
        {
#if UNITY_EDITOR
            yield return null;
            var scene = SceneManager.CreateScene("Menu de prueba");
            SceneManager.SetActiveScene(scene);
            // Sin restos de otras pruebas (la escena de prueba trae su propio HUD).
            for (var i = SceneManager.sceneCount - 1; i >= 0; i--)
                if (SceneManager.GetSceneAt(i) != scene) yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Proyecto/UI/Panel.asset");
            var menu = Document(panel, "Menu.uxml", 0).gameObject.AddComponent<MenuView>();
            var options = Document(panel, "Opciones.uxml", 10).gameObject.AddComponent<OptionsView>();
            var layout = new GameObject("Layout");
            layout.SetActive(false);
            var view = layout.AddComponent<ScreenLayoutView>();
            var so = new SerializedObject(view);
            so.FindProperty("_settings").objectReferenceValue = panel;
            var docs = so.FindProperty("_documents");
            docs.arraySize = 2;
            docs.GetArrayElementAtIndex(0).objectReferenceValue = menu.GetComponent<UIDocument>();
            docs.GetArrayElementAtIndex(1).objectReferenceValue = options.GetComponent<UIDocument>();
            so.ApplyModifiedPropertiesWithoutUndo();
            layout.SetActive(true);

            menu.Show(MenuModel.From(null, false));
            yield return Captures.Take(Task, "menu_primera");
            var saved = new SaveData { day = 14, level = 4 };
            for (var i = 0; i < 16; i++) saved.animals.Add(new Animals.AnimalState());
            menu.Show(MenuModel.From(saved, false));
            yield return Captures.Take(Task, "menu");
            options.SetVisible(true);
            yield return Captures.Take(Task, "opciones");
            yield return SceneManager.UnloadSceneAsync(scene);
#else
            Assert.Ignore("Solo corre en el Editor");
            yield break;
#endif
        }

#if UNITY_EDITOR
        private static UIDocument Document(PanelSettings panel, string uxml, int order)
        {
            var document = new GameObject(uxml).AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.sortingOrder = order;
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Proyecto/UI/" + uxml);
            return document;
        }
#endif
    }
}
