using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using RescueRanch.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace RescueRanch.EditorTools
{
    /// Genera los efectos de sonido (Synth) como WAV en Audio/Efectos y arma el mezclador Audio/Mezclador.mixer con los
    /// grupos Música, Efectos y Ambiente y sus volúmenes expuestos. En modo batch:
    /// -executeMethod RescueRanch.EditorTools.SoundGenerator.Generate
    public static class SoundGenerator
    {
        public const string Folder = "Assets/_Proyecto/Audio";
        public const string EffectsFolder = Folder + "/Efectos";
        /// La voz de cada especie, en un archivo con su id: una especie nueva solo agrega el suyo.
        public const string VoicesFolder = Folder + "/Voces";
        public const string MixerPath = Folder + "/Mezclador.mixer";
        public static readonly IReadOnlyList<string> Groups = new[] { "Música", "Efectos", "Ambiente" };

        /// El archivo de cada Sfx, en el orden del enum.
        public static readonly IReadOnlyList<string> Files = new[] { "pasos", "pop", "moneda", "comer", "clic", "quitar", "no_se_puede", "deshacer" };

        /// Los sonidos de las escenas de la historia, que no son efectos de Sfx.
        public static readonly IReadOnlyList<string> StoryFiles = new[] { "viento", "camion", "candado" };

        [MenuItem("Rescue Ranch/Generar sonidos")]
        public static void Generate()
        {
            Directory.CreateDirectory(EffectsFolder);
            var sounds = new Func<float[]>[] { Synth.Step, Synth.Pop, Synth.Coin, Synth.Eat, Synth.Click, Synth.Remove, Synth.Error, Synth.Undo };
            for (var i = 0; i < Files.Count; i++) File.WriteAllBytes($"{EffectsFolder}/{Files[i]}.wav", Wav.Encode(sounds[i](), Synth.Rate));
            sounds = new Func<float[]>[] { Synth.Wind, Synth.Truck, Synth.Padlock };
            for (var i = 0; i < StoryFiles.Count; i++) File.WriteAllBytes($"{EffectsFolder}/{StoryFiles[i]}.wav", Wav.Encode(sounds[i](), Synth.Rate));
            foreach (var ambience in SynthNature.Ambiences) File.WriteAllBytes($"{EffectsFolder}/{ambience.Key}.wav", Wav.Encode(ambience.Value(), Synth.Rate));
            Directory.CreateDirectory(VoicesFolder);
            foreach (var voice in SynthNature.Voices) File.WriteAllBytes($"{VoicesFolder}/{voice.Key}.wav", Wav.Encode(voice.Value(), Synth.Rate));
            AssetDatabase.Refresh();
            if (AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath) == null) BuildMixer();
            Debug.Log($"[SoundGenerator] {Files.Count + StoryFiles.Count + SynthNature.Ambiences.Count} sonidos en {EffectsFolder}, {SynthNature.Voices.Count} voces y el mezclador en {MixerPath}");
        }

        /// Los clips en el orden de Sfx.
        public static AudioClip[] Clips() => Files.Select(f => AssetDatabase.LoadAssetAtPath<AudioClip>($"{EffectsFolder}/{f}.wav")).ToArray();

        /// Las voces que hay en su carpeta.
        public static AudioClip[] VoiceClips() => !AssetDatabase.IsValidFolder(VoicesFolder) ? Array.Empty<AudioClip>()
            : AssetDatabase.FindAssets("t:AudioClip", new[] { VoicesFolder }).Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).ToArray();

        /// Un sonido suelto de la carpeta de efectos (la historia y los ambientes); los genera si falta.
        public static AudioClip StoryClip(string name)
        {
            var path = $"{EffectsFolder}/{name}.wav";
            if (AssetDatabase.LoadAssetAtPath<AudioClip>(path) == null) Generate();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        public static AudioMixer Mixer() => AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);

        public static AudioMixerGroup Group(string name) => Mixer().FindMatchingGroups(name).First(g => g.name == name);

        // Unity no tiene una API pública para crear mezcladores: se usa la del Editor (AudioMixerController) por reflexión.
        // shortcut: si una versión nueva de Unity cambia esos nombres, esto falla con un error claro; entonces el mezclador se
        // arma a mano (Create > Audio Mixer) con los mismos grupos y parámetros.
        private static void BuildMixer()
        {
            var editor = typeof(Editor).Assembly;
            var controllerType = editor.GetType("UnityEditor.Audio.AudioMixerController", true);
            var groupType = editor.GetType("UnityEditor.Audio.AudioMixerGroupController", true);
            var pathType = editor.GetType("UnityEditor.Audio.AudioGroupParameterPath", true);
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
            var mixer = controllerType.GetMethod("CreateMixerControllerAtPath", flags).Invoke(null, new object[] { MixerPath });
            var master = controllerType.GetProperty("masterGroup", flags).GetValue(mixer);
            var expose = controllerType.GetMethod("AddExposedParameter", flags);
            var volumeGuid = groupType.GetMethod("GetGUIDForVolume", flags);
            var names = new List<(object guid, string name)>();

            void Expose(object group, string parameter)
            {
                var guid = volumeGuid.Invoke(group, null);
                expose.Invoke(mixer, new[] { Activator.CreateInstance(pathType, group, guid) });
                names.Add((guid, parameter));
            }

            Expose(master, AudioVolumes.Parameter("vol-general"));
            var sliders = new[] { "vol-musica", "vol-efectos", "vol-ambiente" };
            for (var i = 0; i < Groups.Count; i++)
            {
                var group = controllerType.GetMethod("CreateNewGroup", flags).Invoke(mixer, new object[] { Groups[i], false });
                controllerType.GetMethod("AddChildToParent", flags).Invoke(mixer, new[] { group, master });
                Expose(group, AudioVolumes.Parameter(sliders[i]));
            }

            RenameExposed(controllerType.GetProperty("exposedParameters", flags), mixer, names);
            EditorUtility.SetDirty((UnityEngine.Object)mixer);
            AssetDatabase.SaveAssets();
        }

        // Los parámetros nacen con nombres de relleno: se les pone el de AudioVolumes.
        private static void RenameExposed(PropertyInfo exposedProperty, object mixer, List<(object guid, string name)> names)
        {
            var exposed = (Array)exposedProperty.GetValue(mixer);
            var paramType = exposed.GetType().GetElementType();
            for (var i = 0; i < exposed.Length; i++)
            {
                var item = exposed.GetValue(i);
                var guid = paramType.GetField("guid").GetValue(item);
                var match = names.First(n => n.guid.Equals(guid));
                paramType.GetField("name").SetValue(item, match.name);
                exposed.SetValue(item, i);
            }

            exposedProperty.SetValue(mixer, exposed);
        }
    }
}
