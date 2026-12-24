using System.IO;
using RescueRanch.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.EditorTools
{
    /// Piezas de UI Toolkit para los armadores de escenas: el PanelSettings con el tema del juego y los documentos de cada
    /// pantalla (UI/*.uxml).
    public static class UiBuilder
    {
        public const string Folder = "Assets/_Proyecto/UI";
        public const string PanelPath = Folder + "/Panel.asset";

        /// El PanelSettings del juego con Tema.tss; lo crea si falta.
        public static PanelSettings Panel()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(settings, PanelPath);
            }

            settings.themeStyleSheet = Load<ThemeStyleSheet>("Tema.tss");
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.referenceResolution = ScreenLayout.PcReference;
            settings.match = 0.5f;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            return settings;
        }

        /// Un hijo de parent con un UIDocument que muestra UI/<uxml>. sortingOrder más alto queda encima.
        public static UIDocument Document(Transform parent, PanelSettings settings, string uxml, int sortingOrder)
        {
            var go = new GameObject(Path.GetFileNameWithoutExtension(uxml));
            go.transform.SetParent(parent, false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = settings;
            document.visualTreeAsset = Load<VisualTreeAsset>(uxml);
            document.sortingOrder = sortingOrder;
            return document;
        }

        /// El cuadro de diálogo de las conversaciones, encima de todo lo demás. hidden: lo que se esconde mientras tanto.
        public static RescueRanch.Game.DialogPlayer Dialog(Transform parent, PanelSettings settings, UnityEngine.InputSystem.InputActionAsset controls, out UIDocument document,
            params UIDocument[] hidden)
        {
            document = Document(parent, settings, "Historia.uxml", 20);
            var dialog = document.gameObject.AddComponent<RescueRanch.Game.DialogPlayer>();
            TestSceneBuilder.Set(dialog, "_view", document.gameObject.AddComponent<StoryDialogView>());
            TestSceneBuilder.Set(dialog, "_controls", controls);
            var so = new SerializedObject(dialog);
            TestSceneBuilder.SetArray(so.FindProperty("_hidden"), hidden);
            so.ApplyModifiedPropertiesWithoutUndo();
            return dialog;
        }

        /// El ScreenLayoutView que pasa los documentos a la versión de PC o de móvil, y el clic de sus botones.
        public static void Layout(GameObject host, PanelSettings settings, RescueRanch.Audio.SoundPlayer sounds, params UIDocument[] documents)
        {
            var so = new SerializedObject(host.AddComponent<ScreenLayoutView>());
            so.FindProperty("_settings").objectReferenceValue = settings;
            TestSceneBuilder.SetArray(so.FindProperty("_documents"), documents);
            so.ApplyModifiedPropertiesWithoutUndo();
            so = new SerializedObject(host.AddComponent<UiSounds>());
            so.FindProperty("_sounds").objectReferenceValue = sounds;
            TestSceneBuilder.SetArray(so.FindProperty("_documents"), documents);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T Load<T>(string file) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>($"{Folder}/{file}");
            if (asset == null) throw new FileNotFoundException($"Falta {Folder}/{file}");
            return asset;
        }
    }
}
