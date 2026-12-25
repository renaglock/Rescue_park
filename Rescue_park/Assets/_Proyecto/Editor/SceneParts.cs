using System.IO;
using System.Linq;
using RescueRanch.Animals;
using RescueRanch.Game;
using RescueRanch.Missions;
using RescueRanch.Sanctuary;
using RescueRanch.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RescueRanch.EditorTools
{
    /// Las piezas que comparten las escenas (la luz, la cámara, el jugador, el sonido) y los assets que se conectan en ellas.
    public static class SceneParts
    {
        public const string ControlsPath = "Assets/_Proyecto/Settings/Controles.inputactions";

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
            content.FindPropertyRelative("_catalog").objectReferenceValue = Catalog();
            SetArray(content.FindPropertyRelative("_species"), Species());
            content.FindPropertyRelative("_animalSettings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AnimalSettingsAsset>(AnimalSettingsAssetCreator.AssetPath);
            content.FindPropertyRelative("_economySettings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EconomySettingsAsset>(EconomySettingsAssetCreator.AssetPath);
            content.FindPropertyRelative("_levels").objectReferenceValue = AssetDatabase.LoadAssetAtPath<LevelTable>(LevelTableCreator.AssetPath);
            SetArray(content.FindPropertyRelative("_missions"), Missions());
            SetArray(content.FindPropertyRelative("_neighbors"), Neighbors());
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
            Set(player.gameObject.AddComponent<CharacterView>(), "_art", art);
            var playerFeel = player.gameObject.AddComponent<PlayerFeel>();
            Set(playerFeel, "_art", art);
            Set(playerFeel, "_feel", feel);
            Set(playerFeel, "_sounds", sounds);
            var trail = player.gameObject.AddComponent<SnowTrail>();
            Set(trail, "_art", art);
            Set(trail, "_feel", feel);
            return player;
        }

        /// La cámara que sigue al jugador.
        public static Camera FollowCamera(Transform player, FeelSettings feel)
        {
            var camera = PixelCamera(player.position);
            var follow = camera.gameObject.AddComponent<CameraFollow>();
            Set(follow, "_target", player);
            Set(follow, "_feel", feel);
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

        /// Arte/Arte.asset; lo genera si falta.
        public static ArtLibrary LoadArt()
        {
            var art = AssetDatabase.LoadAssetAtPath<ArtLibrary>(ArtGenerator.LibraryPath);
            if (art != null) return art;
            ArtGenerator.Generate();
            return AssetDatabase.LoadAssetAtPath<ArtLibrary>(ArtGenerator.LibraryPath);
        }

        /// Un objeto fijo de la escena (la cama, el arbusto de bayas) con su sombra, ordenado por su Y.
        public static Transform Prop(string name, ArtLibrary art, Sprite sprite, Vector3 position)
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

        /// Un objeto fijo que cambia de dibujo con la estación. shadow: su sombra, si no es la ovalada chica.
        public static SeasonalProp Seasonal(string name, ArtLibrary art, string sheet, string frame, Vector3 position, string shadow = null)
        {
            var prop = Prop(name, art, art.Get(sheet, frame), position);
            if (shadow != null)
            {
                Object.DestroyImmediate(prop.Find("Sombra").gameObject);
                SpriteSort.AddShadow(prop, art.Get("efectos/" + shadow, shadow));
            }

            var seasonal = prop.gameObject.AddComponent<SeasonalProp>();
            var so = new SerializedObject(seasonal);
            so.FindProperty("_art").objectReferenceValue = art;
            so.FindProperty("_renderer").objectReferenceValue = prop.Find("Sprite").GetComponent<SpriteRenderer>();
            so.FindProperty("_sheet").stringValue = sheet;
            so.FindProperty("_frame").stringValue = frame;
            so.ApplyModifiedPropertiesWithoutUndo();
            return seasonal;
        }

        /// La flecha que guía el primer día.
        public static GuideArrow Arrow(ArtLibrary art, FeelSettings feel)
        {
            var arrow = new GameObject("Flecha").AddComponent<GuideArrow>();
            Set(arrow, "_art", art);
            Set(arrow, "_feel", feel);
            return arrow;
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
            if (SoundGenerator.Mixer() == null || SoundGenerator.Clips().Any(c => c == null) || SoundGenerator.VoiceClips().Length < SynthNature.Voices.Count) SoundGenerator.Generate();
            var go = new GameObject("Sonido");
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = SoundGenerator.Group("Efectos");
            var player = go.AddComponent<RescueRanch.Audio.SoundPlayer>();
            var so = new SerializedObject(player);
            SetArray(so.FindProperty("_clips"), SoundGenerator.Clips());
            SetArray(so.FindProperty("_voices"), SoundGenerator.VoiceClips());
            so.ApplyModifiedPropertiesWithoutUndo();
            return player;
        }

        /// Los pájaros, los grillos, el viento y el agua, como los oye el jugador.
        public static RescueRanch.Audio.Ambience Ambience(Transform listener)
        {
            var ambience = new GameObject("Ambiente").AddComponent<RescueRanch.Audio.Ambience>();
            foreach (var (field, value) in new (string, Object)[]
                     {
                         ("_birds", SoundGenerator.StoryClip("pajaros")), ("_crickets", SoundGenerator.StoryClip("grillos")),
                         ("_wind", SoundGenerator.StoryClip("viento")), ("_water", SoundGenerator.StoryClip("agua")),
                         ("_group", SoundGenerator.Group("Ambiente")), ("_listener", listener)
                     }) Set(ambience, field, value);
            return ambience;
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

        /// El catálogo importado.
        public static ItemCatalog Catalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogImporter.CatalogPath);
            if (catalog == null) throw new FileNotFoundException("Falta el catálogo: corre antes Rescue Ranch > Importar catálogo", CatalogImporter.CatalogPath);
            return catalog;
        }

        /// Conecta una lista de referencias.
        public static void SetArray(SerializedProperty property, Object[] values)
        {
            property.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        /// Conecta una referencia privada de un componente.
        public static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
