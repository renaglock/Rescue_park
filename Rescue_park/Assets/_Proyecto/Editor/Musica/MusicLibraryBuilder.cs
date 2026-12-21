using System.Collections.Generic;
using System.IO;
using System.Linq;
using RescueRanch.Audio;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Conecta los audios con el juego: un MusicTrack por partitura en Datos/Musica y la lista en Datos/Musica.asset. De cada
    /// pista usa la versión de LMMS (Final) y, si no hay, la del sintetizador (Generado).
    public static class MusicLibraryBuilder
    {
        public const string LibraryPath = "Assets/_Proyecto/Datos/Musica.asset";
        public const string TracksFolder = "Assets/_Proyecto/Datos/Musica";

        /// Rehace la biblioteca con los audios que hay. La pista que no tiene los suyos completos queda como estaba.
        [MenuItem("Rescue Ranch/Conectar música")]
        public static void Connect()
        {
            AssetDatabase.Refresh();
            Directory.CreateDirectory(TracksFolder);
            var tracks = new List<MusicTrack>();
            foreach (var score in MusicScores.LoadAll())
            {
                var path = $"{TracksFolder}/{score.Name}.asset";
                var folder = MusicFiles.FindFolder(score, $"{MusicGenerator.FinalFolder}/{score.Name}", $"{MusicGenerator.GeneratedFolder}/{score.Name}");
                if (folder == null)
                {
                    Debug.LogWarning($"[Música] {score.Name}: le faltan audios. Usa Rescue Ranch > Generar música.");
                    var old = AssetDatabase.LoadAssetAtPath<MusicTrack>(path);
                    if (old != null) tracks.Add(old);
                    continue;
                }

                var track = LoadOrCreate<MusicTrack>(path);
                track.Set(score.Title, score.Tempo, score.BeatsPerBar, score.BeatUnit, score.Loops, Layers(score, folder));
                EditorUtility.SetDirty(track);
                tracks.Add(track);
            }

            var library = LoadOrCreate<MusicLibrary>(LibraryPath);
            library.Set(tracks);
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Música] {tracks.Count} pistas conectadas en {LibraryPath}");
        }

        private static List<MusicLayer> Layers(Score score, string folder) => score.Stems
            ? score.Layers.Select(layer => new MusicLayer(layer.Name, layer.Level, MusicFiles.Takes(score).Where(t => t.Layer == layer).Select(t => Clip(folder, t.Name)).ToArray())).ToList()
            : new List<MusicLayer> { new MusicLayer(MusicFiles.MixName, 1, new[] { Clip(folder, MusicFiles.MixName) }) };

        private static AudioClip Clip(string folder, string name) =>
            MusicFiles.Extensions.Select(e => AssetDatabase.LoadAssetAtPath<AudioClip>($"{folder}/{name}{e}")).FirstOrDefault(c => c != null);

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
