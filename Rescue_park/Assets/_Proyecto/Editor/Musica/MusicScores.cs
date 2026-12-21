using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Las partituras de herramientas/musica/partituras. Rescue Ranch > Exportar partituras a MIDI las deja en
    /// herramientas/musica/midi.
    public static class MusicScores
    {
        /// herramientas/musica, fuera del proyecto de Unity.
        public static string MusicFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "herramientas", "musica"));

        /// Todas las partituras, por nombre.
        public static List<Score> LoadAll()
        {
            var patterns = AccompanimentPattern.ParseAll(File.ReadAllText(Path.Combine(MusicFolder, "patrones.txt")));
            return Directory.GetFiles(Path.Combine(MusicFolder, "partituras"), "*.txt")
                .OrderBy(f => f, System.StringComparer.Ordinal)
                .Select(f => ScoreParser.Parse(Path.GetFileNameWithoutExtension(f), File.ReadAllText(f), patterns))
                .ToList();
        }

        [MenuItem("Rescue Ranch/Exportar partituras a MIDI")]
        public static void ExportMidi()
        {
            var folder = Path.Combine(MusicFolder, "midi");
            Directory.CreateDirectory(folder);
            var scores = LoadAll();
            var good = 0;
            foreach (var score in scores)
            {
                var problems = ScoreChecks.Problems(score).ToList();
                foreach (var problem in problems) Debug.LogWarning($"[Música] {score.Name}: {problem}");
                // El MIDI anterior sirve más que uno con problemas: se deja como estaba.
                if (problems.Count > 0) continue;
                File.WriteAllBytes(Path.Combine(folder, score.Name + ".mid"), MidiFile.Write(score));
                good++;
            }

            Debug.Log($"[Música] {good} de {scores.Count} partituras en {folder}");
        }
    }
}
