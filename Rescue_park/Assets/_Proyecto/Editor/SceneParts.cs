using RescueRanch.Animals;
using RescueRanch.Playtest;
using RescueRanch.Sanctuary;
using RescueRanch.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RescueRanch.EditorTools
{
    /// Las piezas que comparten todas las escenas con pixel art: la luz y la cámara.
    public static class SceneParts
    {
        /// La luz pareja que necesitan los sprites para verse.
        public static Light2D GlobalLight()
        {
            var light = new GameObject("Luz global").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            return light;
        }

        /// Llena un GameContentAssets con los assets de Datos.
        public static void Content(SerializedProperty content)
        {
            content.FindPropertyRelative("_catalog").objectReferenceValue = TestSceneBuilder.Catalog();
            TestSceneBuilder.SetArray(content.FindPropertyRelative("_species"), TestSceneBuilder.Species());
            content.FindPropertyRelative("_animalSettings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AnimalSettingsAsset>(AnimalSettingsAssetCreator.AssetPath);
            content.FindPropertyRelative("_economySettings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EconomySettingsAsset>(EconomySettingsAssetCreator.AssetPath);
            content.FindPropertyRelative("_levels").objectReferenceValue = AssetDatabase.LoadAssetAtPath<LevelTable>(LevelTableCreator.AssetPath);
            TestSceneBuilder.SetArray(content.FindPropertyRelative("_missions"), TestSceneBuilder.Missions());
            TestSceneBuilder.SetArray(content.FindPropertyRelative("_neighbors"), TestSceneBuilder.Neighbors());
        }

        /// Un personaje parado en ese lugar.
        public static CharacterView Person(string name, ArtLibrary art, string sheet, Vector3 position)
        {
            var person = new GameObject(name).AddComponent<CharacterView>();
            person.transform.position = position;
            var so = new SerializedObject(person);
            so.FindProperty("_art").objectReferenceValue = art;
            so.FindProperty("_sheet").stringValue = sheet;
            so.ApplyModifiedPropertiesWithoutUndo();
            return person;
        }

        /// El jugador, con su dibujo, su polvo y sus pasos.
        public static Transform Player(ArtLibrary art, FeelSettings feel, RescueRanch.Audio.SoundPlayer sounds)
        {
            var player = new GameObject("Jugador").transform;
            player.position = new Vector3(6f, 3f);
            TestSceneBuilder.Set(player.gameObject.AddComponent<CharacterView>(), "_art", art);
            var playerFeel = player.gameObject.AddComponent<PlayerFeel>();
            TestSceneBuilder.Set(playerFeel, "_art", art);
            TestSceneBuilder.Set(playerFeel, "_feel", feel);
            TestSceneBuilder.Set(playerFeel, "_sounds", sounds);
            return player;
        }

        /// La cámara que sigue al jugador.
        public static Camera FollowCamera(Transform player, FeelSettings feel)
        {
            var camera = PixelCamera(player.position);
            var follow = camera.gameObject.AddComponent<CameraFollow>();
            TestSceneBuilder.Set(follow, "_target", player);
            TestSceneBuilder.Set(follow, "_feel", feel);
            return camera;
        }

        /// La Main Camera del juego, con la Pixel Perfect Camera.
        public static Camera PixelCamera(Vector3 position)
        {
            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraGo.transform.position = new Vector3(position.x, position.y, -10f);
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 180f / 16f / 2f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(40, 44, 52, 255);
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
            return camera;
        }
    }
}
