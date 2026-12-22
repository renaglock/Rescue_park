using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using RescueRanch.Audio;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace RescueRanch.EditorTools
{
    /// Ida y vuelta con LMMS. Rescue Ranch > Renderizar música en LMMS escribe cada partitura como proyecto en
    /// herramientas/musica/lmms/generado, la toca y la deja en Audio/Musica/Final. Lo que el usuario guarda en lmms/final con el
    /// mismo nombre gana siempre y nunca se pisa.
    public static class LmmsBridge
    {
        private const string Title = "Retocar en LMMS";
        // Con cada uno en su propio proceso, cuatro a la vez no se estorban.
        private const int AtOnce = 4;
        private const double OggQuality = 0.5;
        private const string PrintFile = "huella.txt";

        private static string ProjectsFolder => Path.Combine(MusicScores.MusicFolder, "lmms");
        /// Los proyectos que escribe el código.
        public static string GeneratedFolder => Path.Combine(ProjectsFolder, "generado");
        /// Donde el usuario guarda lo retocado: esto manda y va en git.
        public static string FinalsFolder => Path.Combine(ProjectsFolder, "final");
        /// Los borradores que se abren para retocar (fuera de git).
        public static string DraftsFolder => Path.Combine(ProjectsFolder, "retoques");
        // Las capas como salen de LMMS (fuera de git).
        private static string RawFolder => Path.Combine(MusicScores.MusicFolder, "crudo");
        private static string SoundFont => Path.Combine(MusicScores.MusicFolder, "soundfonts", LmmsProject.SoundFontName);

        /// Toca de nuevo las pistas que cambiaron. En modo batch: -executeMethod RescueRanch.EditorTools.LmmsBridge.RenderAll
        [MenuItem("Rescue Ranch/Renderizar música en LMMS")]
        public static void RenderAll()
        {
            var exe = FindExe(out var missing);
            if (exe == null)
            {
                Debug.LogWarning($"[LMMS] {missing} El juego sigue con la música que ya tiene.");
                return;
            }

            var (targets, scores, soundFontPrint) = (MusicGenerator.Targets(), MusicScores.LoadAll(), LmmsJob.Hash(File.ReadAllBytes(SoundFont)));
            WarnForgotten(scores);
            var jobs = new List<LmmsJob>();
            MusicGenerator.ForEach("Leyendo proyectos", scores, score =>
            {
                var job = LmmsJob.Of(score, FinalsFolder, targets, soundFontPrint);
                var problem = job.IsOwn ? LmmsProject.Mismatch(job.Project, score) : null;
                if (problem != null) Warn(score, problem);
                else if (!IsFresh(job)) jobs.Add(job);
            });
            var problems = new ConcurrentDictionary<string, string>();
            EditorUtility.DisplayProgressBar("LMMS", $"Tocando {jobs.Count} pistas", 0.3f);
            Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = AtOnce }, job => problems[job.Score.Name] = Render(exe, job));
            MusicGenerator.ForEach("Importando de LMMS", jobs.Select(j => j.Score).ToList(), score =>
            {
                var problem = problems[score.Name] ?? Import(jobs.First(j => j.Score == score), Path.GetDirectoryName(exe), targets);
                if (problem != null) Warn(score, problem);
            });
            MusicLibraryBuilder.Connect();
        }

        /// Abre en LMMS la pista elegida en Datos/Musica.
        [MenuItem("Rescue Ranch/Retocar en LMMS")]
        public static void Retouch()
        {
            var track = Selection.activeObject as MusicTrack;
            var score = track == null ? null : MusicScores.LoadAll().FirstOrDefault(s => s.Name == track.name);
            var exe = FindExe(out var missing);
            if (score == null || exe == null)
            {
                EditorUtility.DisplayDialog(Title, score == null ? $"Elige primero una pista en la ventana Project, en {MusicLibraryBuilder.TracksFolder}." : missing, "Entendido");
                return;
            }

            var file = LmmsJob.NewestProject(FinalsFolder, score.Name);
            if (file == null)
            {
                Directory.CreateDirectory(FinalsFolder);
                file = Draft(score);
                EditorUtility.DisplayDialog(Title, $"Se abre un borrador de {score.Title}. Al terminar:\n\n1. En LMMS elige Archivo > Guardar como…\n2. Guárdalo como "
                    + $"{Path.Combine(FinalsFolder, score.Name + ".mmp")}\n3. En Unity elige Rescue Ranch > Renderizar música en LMMS.\n\nCon Ctrl+S queda solo en el borrador y el juego no lo usa.", "Abrir");
            }
            else if (LmmsProject.Load(file).Descendants("sf2player").Any(p => LmmsProject.UsesOurSoundFont(p) && !File.Exists((string)p.Attribute("src"))))
                EditorUtility.DisplayDialog(Title, "Este proyecto se guardó en otro PC y no va a encontrar sus sonidos. En LMMS, en cada instrumento Sf2 Player, elige el "
                    + $"archivo {SoundFont}.\n\nEl render de Unity lo encuentra solo.", "Abrir");

            Process.Start(new ProcessStartInfo(exe, $"\"{file}\"") { UseShellExecute = false });
            Debug.Log($"[LMMS] Abierto {file}");
        }

        /// Escribe lmms/plantilla.mmp: todas las capas del parque, sin notas, para empezar una pista desde cero.
        [MenuItem("Rescue Ranch/Escribir plantilla de LMMS")]
        public static void WriteTemplate()
        {
            var score = MusicScores.LoadAll().First(s => s.Name == "parque_dia");
            foreach (var layer in score.Layers) layer.Notes.Clear();
            Directory.CreateDirectory(ProjectsFolder);
            var file = Path.Combine(ProjectsFolder, "plantilla.mmp");
            if (KeepsUserChanges(file, "La plantilla tiene cambios tuyos.", "Dejar la mía")) return;
            LmmsProject.Write(score, _ => 1).Save(file);
        }

        // El borrador de la pista: uno nuevo, o el que el usuario dejó a medias si quiere seguirlo.
        private static string Draft(Score score)
        {
            Directory.CreateDirectory(DraftsFolder);
            var file = Path.Combine(DraftsFolder, score.Name + ".mmp");
            if (KeepsUserChanges(file, "Ya tienes un borrador de esta pista con cambios tuyos.", "Seguir con el borrador")) return file;
            // El generado viene mezclado como suena en el juego; si la partitura cambió desde entonces, sus notas ya no son esas.
            var generated = Path.Combine(GeneratedFolder, score.Name + ".mmp");
            var project = File.Exists(generated) ? LmmsProject.Load(generated) : null;
            if (project == null || !LmmsProject.HasTheNotesOf(project, score)) project = LmmsProject.Write(score, take => MusicFiles.Takes(score).First(t => t.Name == take).Layer.Volume);
            foreach (var player in project.Descendants("sf2player")) player.SetAttributeValue("src", SoundFont.Replace('\\', '/'));
            project.Save(file);
            return file;
        }

        // Si hay un archivo guardado por el usuario y prefiere conservarlo. Esc y cerrar la ventana cuentan como el segundo botón: por
        // eso ese es el que no borra nada. En modo batch no se puede preguntar, y no se borra.
        private static bool KeepsUserChanges(string file, string what, string keep) =>
            File.Exists(file) && LmmsProject.IsSavedByUser(LmmsProject.Load(file))
            && (Application.isBatchMode || !EditorUtility.DisplayDialog(Title, what + " Si empiezas de nuevo, se pierden.", "Empezar de nuevo", keep));

        private static void WarnForgotten(IReadOnlyList<Score> scores)
        {
            foreach (var ignored in LmmsJob.Ignored(FinalsFolder, scores)) Debug.LogWarning($"[LMMS] No se usa {ignored}");
            foreach (var forgotten in new[] { DraftsFolder, GeneratedFolder }.SelectMany(folder => LmmsJob.Forgotten(folder, FinalsFolder)))
                Debug.LogWarning($"[LMMS] {forgotten}");
        }

        // Corre en otro hilo: aquí no se puede tocar nada de Unity.
        private static string Render(string exe, LmmsJob job)
        {
            try
            {
                return LmmsRenderer.Render(exe, LmmsProject.ForRendering(job.Project, SoundFont, job.IsWhole), Path.Combine(RawFolder, job.Score.Name), job.IsWhole);
            }
            catch (Exception error) when (MusicGenerator.IsFileError(error))
            {
                return error.Message;
            }
        }

        // Arma los archivos del juego con lo que tocó LMMS. Devuelve por qué no sirven, o null.
        private static string Import(LmmsJob job, string lmms, MusicTargets targets)
        {
            var (score, folder) = (job.Score, Path.Combine(RawFolder, job.Score.Name));
            MusicBuild build;
            if (job.IsWhole) build = MusicFiles.FromMix(score, SynthVoices.Rate, targets.LufsOf(score), LmmsRenderer.Read(LmmsRenderer.FileOf(folder, MusicFiles.MixName), score));
            else
            {
                var silent = MusicFiles.Takes(score).FirstOrDefault(t => LmmsRenderer.FileOf(folder, t.Name) == null);
                if (silent != null) return $"LMMS no tocó la pista \"{silent.Name}\": puede estar en silencio o con otro nombre en el proyecto";
                foreach (var extra in LmmsRenderer.ExtraTracks(folder, score))
                    Debug.LogWarning($"[LMMS] {score.Name}: la pista \"{extra}\" no va al juego, porque el parque prende sus capas una por una. Súmala como capa en su partitura.");
                build = MusicFiles.Build(score, SynthVoices.Rate, targets.LufsOf(score), take => LmmsRenderer.Read(LmmsRenderer.FileOf(folder, take.Name), score), !job.IsOwn);
            }

            var report = MusicGenerator.Review(build, SynthVoices.Rate, targets, "lmms");
            // Lo retocado por el usuario entra igual: los avisos quedan en la consola y decide él.
            if (report.Problems.Count > 0 && !job.IsOwn) return "no pasa los controles";
            var final = $"{MusicGenerator.FinalFolder}/{score.Name}";
            // La huella va al final: sin ella, una importación que quedó a medias se repite.
            Directory.CreateDirectory(final);
            File.Delete($"{final}/{PrintFile}");
            MusicGenerator.Save(final, build.Files, (path, audio) => WriteOgg(path + ".ogg", audio, lmms));
            if (!job.IsOwn) WriteProject(score, build.Gains);
            File.WriteAllText($"{final}/{PrintFile}", job.Print);
            return null;
        }

        private static void WriteOgg(string path, float[][] audio, string lmms)
        {
            Ogg.Write(path, audio, SynthVoices.Rate, OggQuality, lmms);
            var written = Ogg.Read(path, out _, lmms);
            if (written.Length != audio.Length || written[0].Length != audio[0].Length) throw new IOException($"{Path.GetFileName(path)} no quedó con el largo exacto");
        }

        // El proyecto que queda para el usuario ya viene mezclado, como suena en el juego.
        private static void WriteProject(Score score, IReadOnlyDictionary<string, double> gains)
        {
            var loudest = gains.Values.Max();
            Directory.CreateDirectory(GeneratedFolder);
            var file = Path.Combine(GeneratedFolder, score.Name + ".mmp");
            // Si el usuario guardó aquí por error, no se pisa: WarnForgotten le dice dónde va.
            if (File.Exists(file) && LmmsProject.IsSavedByUser(LmmsProject.Load(file))) return;
            LmmsProject.Write(score, take => Math.Round(gains[take] / loudest, 4)).Save(file);
        }

        private static bool IsFresh(LmmsJob job)
        {
            var folder = $"{MusicGenerator.FinalFolder}/{job.Score.Name}";
            return File.Exists($"{folder}/{PrintFile}") && File.ReadAllText($"{folder}/{PrintFile}").Trim() == job.Print && MusicFiles.FindFolder(job.Score, folder) != null;
        }

        private static void Warn(Score score, string problem) => Debug.LogWarning($"[LMMS] {score.Name}: {problem}. Se queda la versión anterior.");

        // Dónde está LMMS en este PC; si falta algo, null y qué hacer.
        private static string FindExe(out string missing)
        {
            var exe = File.Exists(ToolPaths.LocalFile) ? ToolPaths.Load().lmms : null;
            missing = !File.Exists(exe) ? $"No encuentro LMMS en \"{exe}\". Instálalo y pon su ruta en {ToolPaths.LocalFile} (se crea copiando rutas.ejemplo.json)."
                : !File.Exists(SoundFont) ? "Falta el SoundFont: corre herramientas/musica/bajar_soundfont.ps1." : null;
            return missing == null ? exe : null;
        }
    }
}
