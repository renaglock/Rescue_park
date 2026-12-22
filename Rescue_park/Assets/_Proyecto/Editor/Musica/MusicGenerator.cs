using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Xml;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Rescue Ranch > Generar música toca con el sintetizador propio las partituras que todavía no tienen versión de LMMS, y
    /// deja todo conectado. En modo batch: -executeMethod RescueRanch.EditorTools.MusicGenerator.Generate
    public static class MusicGenerator
    {
        public const string Folder = "Assets/_Proyecto/Audio/Musica";
        /// Lo que toca el sintetizador (fuera de git: se regenera).
        public const string GeneratedFolder = Folder + "/Generado";
        /// Lo que toca LMMS, retocado o no por el usuario. Gana siempre.
        public const string FinalFolder = Folder + "/Final";
        private const string TargetsPath = "Assets/_Proyecto/Editor/Musica/MetasMusica.asset";

        /// Los espectrogramas y el informe.
        public static string LogsFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "musica"));

        /// Toca lo que falta y conecta la biblioteca.
        [MenuItem("Rescue Ranch/Generar música")]
        public static void Generate()
        {
            var targets = Targets();
            var scores = MusicScores.LoadAll().Where(s => MusicFiles.FindFolder(s, $"{FinalFolder}/{s.Name}") == null).ToList();
            ForEach("Generando música", scores, score =>
            {
                var build = MusicFiles.Build(score, SynthVoices.Rate, targets.LufsOf(score), take => MusicSynth.Render(score, take.Layer, take.Instrument));
                Review(build, SynthVoices.Rate, targets, "generado");
                Save($"{GeneratedFolder}/{score.Name}", build.Files, (path, audio) => File.WriteAllBytes(path + ".wav", Wav.Encode(audio, SynthVoices.Rate)));
            });
            MusicLibraryBuilder.Connect();
        }

        /// Las metas; si el asset no existe, lo crea.
        public static MusicTargets Targets()
        {
            var targets = AssetDatabase.LoadAssetAtPath<MusicTargets>(TargetsPath);
            if (targets != null) return targets;
            targets = ScriptableObject.CreateInstance<MusicTargets>();
            AssetDatabase.CreateAsset(targets, TargetsPath);
            return targets;
        }

        /// Revisa una pista armada (AudioChecks) y deja su espectrograma en Logs/musica. Los problemas quedan en la consola.
        public static AudioChecks.Report Review(MusicBuild build, int rate, MusicTargets targets, string version)
        {
            var report = AudioChecks.Check(build, rate, targets);
            var name = build.Score.Name;
            Directory.CreateDirectory(LogsFolder);
            File.WriteAllBytes(Path.Combine(LogsFolder, $"{name}_{version}.png"), Spectrogram.Png(build.FullMix, rate));
            var notes = report.NotesFound.HasValue ? report.NotesFound.Value.ToString("P0") : "sin medir";
            var melody = report.MelodyLift.HasValue ? $"{report.MelodyLift.Value:+0.0;-0.0} LU" : "sin medir";
            Debug.Log($"[Música] {name} ({version}): {report.Lufs:0.0} LUFS, pico {report.TruePeak:0.0} dBTP, unión {report.Seam:0.0}, notas {notes}, melodía {melody}");
            foreach (var problem in report.Problems) Debug.LogWarning($"[Música] {name} ({version}): {problem}");
            return report;
        }

        /// Deja en la carpeta los archivos de la pista, y borra los que ya no son de ella. Se escriben primero afuera: si uno falla, la
        /// versión que había queda entera.
        public static void Save(string folder, IReadOnlyList<MusicFile> files, Action<string, float[][]> write)
        {
            var temporary = Path.Combine(Path.GetTempPath(), "rescue-ranch-musica", Path.GetRandomFileName());
            Directory.CreateDirectory(temporary);
            try
            {
                foreach (var file in files) write(Path.Combine(temporary, file.Name), MusicMix.ForUnity(file.Audio));
                Directory.CreateDirectory(folder);
                var written = Directory.GetFiles(temporary);
                foreach (var old in Directory.GetFiles(folder).Where(f => MusicFiles.Extensions.Contains(Path.GetExtension(f))))
                    if (written.All(f => Path.GetFileName(f) != Path.GetFileName(old))) AssetDatabase.DeleteAsset(old.Replace('\\', '/'));
                foreach (var file in written) File.Copy(file, $"{folder}/{Path.GetFileName(file)}", true);
            }
            finally
            {
                Directory.Delete(temporary, true);
            }
        }

        /// Los errores de un archivo que falta, está tomado o viene dañado: solo afectan a su pista. Los demás son errores del código.
        public static bool IsFileError(Exception error) =>
            error is IOException || error is UnauthorizedAccessException || error is InvalidDataException || error is XmlException || error is FormatException || error is Win32Exception;

        /// Hace algo con cada partitura, con su barra de avance. Si una falla, avisa y sigue con las demás.
        public static void ForEach(string title, IReadOnlyList<Score> scores, Action<Score> action)
        {
            try
            {
                for (var i = 0; i < scores.Count; i++)
                {
                    EditorUtility.DisplayProgressBar(title, scores[i].Title, i / (float)scores.Count);
                    try
                    {
                        action(scores[i]);
                    }
                    catch (Exception error) when (IsFileError(error))
                    {
                        Debug.LogError($"[Música] {scores[i].Name}: {error.Message}");
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }
    }
}
