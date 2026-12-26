using System.Collections.Generic;
using System.IO;
using System.Linq;
using RescueRanch.Story;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Crea los diálogos de las misiones del bosque (Datos/Historia/Mision*.asset) y Datos/Historia/Prologo.asset, la escena «Veinte años antes» de docs/guion.md (decisión 22), si no existe. Las capas
    /// son las hojas prologo/* que dibuja herramientas/arte/dibujar/prologo.py, y PANELS de ese archivo es la misma composición.
    public static class StoryAssetCreator
    {
        public const string Folder = "Assets/_Proyecto/Datos/Historia";
        public const string ProloguePath = Folder + "/Prologo.asset";

        private const float Sky = 1f;
        private const float Far = 0.5f;
        private const float Ground = 0f;

        /// El prólogo; lo crea si falta. El que existe no se toca: sus valores se editan en el Inspector.
        public static StoryData Prologue()
        {
            var story = AssetDatabase.LoadAssetAtPath<StoryData>(ProloguePath);
            if (story != null) return story;
            story = ScriptableObject.CreateInstance<StoryData>();
            story.music = "aurora_prologo";
            story.ambience = SoundGenerator.StoryClip("viento");
            story.panels = new[] { Truck(), Gate(), Padlock(), Key(), Sunset(), YearsLater() };
            AssetDatabase.CreateAsset(story, ProloguePath);
            AssetDatabase.SaveAssets();
            return story;
        }

        // Quién dice cada globo de las misiones, en orden: r Rosa, c la carta de Rosa, a Ana, t Tito, v un visitante. Los textos son
        // mision_<número>_<momento>_<globo>.
        private static readonly Dictionary<string, string> MissionLines = new Dictionary<string, string>
        {
            { "1_letter", "rrrrrrrr" }, { "1_find", "rr" }, { "1_free", "rrr" }, { "1_home", "rrr" },
            { "1_no_pen", "rr" }, { "1_cared", "r" }, { "1_visitors", "vrrr" }, { "1_night", "rr" },
            { "2_letter", "c" }, { "2_find", "rr" }, { "2_free", "rrrr" }, { "2_home", "aaaa" },
            { "3_letter", "c" }, { "3_find", "r" }, { "3_free", "rrrrr" }, { "3_home", "ttttr" }
        };

        /// La conversación de una misión en ese momento (letter, find, free, home o los del primer día: cared, visitors y night); la
        /// crea si falta. null si no tiene.
        public static StoryData Mission(int number, string moment)
        {
            if (!MissionLines.TryGetValue($"{number}_{moment}", out var speakers)) return null;
            var path = $"{Folder}/Mision{number}_{moment}.asset";
            var story = AssetDatabase.LoadAssetAtPath<StoryData>(path);
            if (story != null) return story;
            story = ScriptableObject.CreateInstance<StoryData>();
            story.fadeSeconds = 0f;
            story.panels = new[]
            {
                new StoryPanel { lines = speakers.Select((who, i) => new StoryLine { speakerKey = Speaker(who), textKey = $"mision_{number}_{moment}_{i + 1}" }).ToArray() }
            };
            AssetDatabase.CreateAsset(story, path);
            RefreshFaces();
            return story;
        }

        /// Pone al día, en todas las escenas, la cara con que se dice cada línea: la tercera columna de textos_ui.tsv. Las que no la tienen no llevan retrato.
        public static void RefreshFaces()
        {
            var faces = File.ReadAllLines(LocalizationBuilder.SourcePath).Where(l => !l.StartsWith('#')).Select(l => l.Split('\t')).Where(p => p.Length == 3).ToDictionary(p => p[0], p => p[2]);
            foreach (var id in AssetDatabase.FindAssets("t:StoryData", new[] { Folder }))
            {
                var story = AssetDatabase.LoadAssetAtPath<StoryData>(AssetDatabase.GUIDToAssetPath(id));
                foreach (var line in story.panels.SelectMany(p => p.lines)) line.expression = faces.TryGetValue(line.textKey, out var face) ? face : "";
                EditorUtility.SetDirty(story);
            }
        }

        private static string Speaker(char who) => who switch
        {
            'c' => "persona_carta",
            'a' => "persona_ana",
            't' => "persona_tito",
            'v' => "persona_visitante",
            _ => "persona_rosa"
        };

        // 1. El camión con jaulas se aleja por el camino de tierra.
        private static StoryPanel Truck() => new StoryPanel
        {
            seconds = 7.5f,
            sound = SoundGenerator.StoryClip("camion"),
            cameraFrom = new Vector2(-10f, 0f),
            cameraTo = new Vector2(10f, 0f),
            panSeconds = 7.5f,
            layers = new[]
            {
                Still("camion_fondo", "0", 0, 0, Sky), Still("sol", "0", 92, -6, Sky), Still("camion_suelo", "0", 0, 0, Ground),
                Moving(Animated("polvo", "polvo", 5f, -122, -66), 208, -66, 0f, 7.5f),
                Moving(Animated("camion", "rueda", 8f, -30, -48), 300, -48, 0f, 7.5f)
            }
        };

        // 2. Las dos siluetas junto a la reja, a contraluz.
        private static StoryPanel Gate() => new StoryPanel
        {
            linesAfter = 1.2f,
            cameraFrom = new Vector2(-8f, -22f),
            cameraTo = new Vector2(8f, -22f),
            panSeconds = 14f,
            layers = new[]
            {
                Still("reja_fondo", "0", 0, 0, Sky), Still("sol", "0", 14, 12, Sky), Still("reja_suelo", "0", 0, 0, Ground),
                Still("reja", "sin_candado", -48, -14, Ground), Animated("mayor", "viento", 1.5f, 40, -32), Animated("joven", "viento", 1.2f, 76, -32)
            },
            lines = new[] { Young("prologo_1"), Old("prologo_2"), Young("prologo_3") }
        };

        // 3. De cerca: la mano empuja el candado hasta que cierra, y ahí se corta la música (docs/musica.md).
        private static StoryPanel Padlock() => new StoryPanel
        {
            linesAfter = 2.8f,
            sound = SoundGenerator.StoryClip("candado"),
            cueAt = 1.7f,
            cutsMusic = true,
            cameraFrom = new Vector2(0f, -14f),
            layers = new[]
            {
                Still("candado_fondo", "0", 0, 0, Sky), Still("sol", "0", 62, 26, Sky), Still("candado_barras", "0", 0, 0, Ground),
                Still("candado_cadena", "0", 0, 0, Ground), Still("mano_izquierda", "0", 0, 0, Ground),
                Moving(Still("mano_derecha", "0", 0, -9, Ground), 0, 0, 1.5f, 0.2f)
            },
            lines = new[] { Old("prologo_4"), Young("prologo_5") }
        };

        // 4. De cerca: la llave colgando del cuello de la joven.
        private static StoryPanel Key() => new StoryPanel
        {
            linesAfter = 1.2f,
            cameraFrom = new Vector2(0f, -8f),
            cameraTo = new Vector2(0f, -16f),
            panSeconds = 6f,
            layers = new[]
            {
                Still("llave_fondo", "0", 0, 0, Far), Still("llave_joven", "0", 0, 0, Ground), Animated("llave", "mece", 2.5f, 0, 0)
            },
            lines = new[] { Old("prologo_6") }
        };

        // 5. El sol se esconde tras el volcán.
        private static StoryPanel Sunset() => new StoryPanel
        {
            seconds = 6.5f,
            layers = new[]
            {
                Still("ocaso_fondo", "0", 0, 0, Sky), Moving(Still("sol", "0", 32, 38, Sky), 26, -6, 0.6f, 5.4f), Still("ocaso_volcan", "0", 0, 0, Ground),
                Animated("ocaso_reflejo", "baja", 1.2f, 32, -60), Still("ocaso_siluetas", "0", -4, -51, Ground)
            }
        };

        // 6. «Veinte años después», sobre negro.
        private static StoryPanel YearsLater() => new StoryPanel { seconds = 3f, captionKey = "prologo_despues" };

        private static StoryLayer Still(string sheet, string frame, int x, int y, float parallax) =>
            new StoryLayer { sheet = $"prologo/{sheet}", frame = frame, from = new Vector2(x, y), parallax = parallax };

        private static StoryLayer Animated(string sheet, string frame, float fps, int x, int y)
        {
            var layer = Still(sheet, frame, x, y, Ground);
            layer.fps = fps;
            return layer;
        }

        private static StoryLayer Moving(StoryLayer layer, int x, int y, float start, float seconds)
        {
            (layer.to, layer.moveStart, layer.moveSeconds) = (new Vector2(x, y), start, seconds);
            return layer;
        }

        private static StoryLine Young(string text) => new StoryLine { speakerKey = "persona_mujer_joven", textKey = text };

        private static StoryLine Old(string text) => new StoryLine { speakerKey = "persona_mujer_mayor", textKey = text };
    }
}
