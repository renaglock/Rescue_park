using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace RescueRanch.EditorTools
{
    /// Toca un proyecto con LMMS por línea de comandos, una pista por archivo. Usa una configuración propia en una carpeta
    /// temporal: la del usuario no se toca.
    public static class LmmsRenderer
    {
        private const int TimeoutMs = 600000;
        // FluidSynth avisa esto cada vez que se cierra un instrumento; el sonido sale bien.
        private const string KnownNoise = "fluid_synth_sfont_unref";
        // La barra de avance: "|-----   |  35%  | (1/3)", a veces cortada en dos líneas.
        private static readonly Regex Progress = new Regex(@"^(\||\(\d+/\d+\)$)");

        /// Toca el proyecto y deja en output una WAV por pista o, con whole, una sola con la canción entera. Devuelve qué falló, o null.
        public static string Render(string exe, XDocument project, string output, bool whole)
        {
            var folder = Path.Combine(Path.GetTempPath(), "rescue-ranch-lmms", Path.GetRandomFileName());
            Directory.CreateDirectory(folder);
            // LMMS no crea la carpeta de salida: sin ella, falla.
            Directory.CreateDirectory(output);
            foreach (var old in Directory.GetFiles(output, "*.wav")) File.Delete(old);
            try
            {
                var (file, config) = (Path.Combine(folder, "pista.mmp"), Path.Combine(folder, "config.xml"));
                project.Save(file);
                new XDocument(new XElement("lmms", new XAttribute("version", "1.2.2"), new XAttribute("configversion", 1),
                    new XElement("paths", new XAttribute("workingdir", folder.Replace('\\', '/') + "/")))).Save(config);
                var (command, target) = whole ? ("render", Path.Combine(output, MusicFiles.MixName + ".wav")) : ("rendertracks", output);
                return Run(exe, $"--config \"{config}\" {command} \"{file}\" --format wav --output \"{target}\"");
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        /// El archivo de una toma en la carpeta de un render, o null.
        public static string FileOf(string folder, string take) => Directory.GetFiles(folder, "*.wav").FirstOrDefault(f => TrackOf(f) == take);

        /// Las pistas del render que no son una toma de la partitura.
        public static IEnumerable<string> ExtraTracks(string folder, Score score) =>
            Directory.GetFiles(folder, "*.wav").Select(TrackOf).Except(MusicFiles.Takes(score).Select(t => t.Name));

        /// Lo que sonó en un archivo del render, sin el compás que ForRendering agrega al comienzo.
        public static float[][] Read(string file, Score score)
        {
            var channels = Wav.Decode(File.ReadAllBytes(file), out var rate);
            if (rate != SynthVoices.Rate) throw new InvalidDataException($"LMMS exportó a {rate} Hz y tiene que ser a {SynthVoices.Rate}");
            var bar = (int)Math.Round(score.Seconds / score.Bars * rate);
            if (channels[0].Length < bar + score.Samples(rate)) throw new InvalidDataException($"{Path.GetFileName(file)} dura menos que la partitura");
            return channels.Select(c => c.Skip(bar).ToArray()).ToArray();
        }

        // LMMS le pone por delante el número de la pista: 3_bajo.wav.
        private static string TrackOf(string file)
        {
            var name = Path.GetFileNameWithoutExtension(file);
            return name.Substring(name.IndexOf('_') + 1);
        }

        private static string Run(string exe, string arguments)
        {
            var errors = new List<string>();
            using var process = new Process { StartInfo = new ProcessStartInfo(exe, arguments) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true } };
            process.ErrorDataReceived += (_, e) =>
            {
                var line = e.Data?.Trim();
                if (string.IsNullOrEmpty(line) || Progress.IsMatch(line) || line.Contains(KnownNoise)) return;
                lock (errors) errors.Add(line);
            };
            // La salida normal se lee para que LMMS no se quede esperando, y no se guarda.
            process.OutputDataReceived += (_, _) => { };
            process.Start();
            process.BeginErrorReadLine();
            process.BeginOutputReadLine();
            if (!process.WaitForExit(TimeoutMs))
            {
                process.Kill();
                // Sin esperar, sus archivos siguen tomados y no se puede borrar la carpeta.
                process.WaitForExit();
                return $"LMMS no terminó en {TimeoutMs / 60000} minutos";
            }

            process.WaitForExit();
            if (errors.Count > 0) return "LMMS avisó: " + string.Join(" / ", errors.Distinct().Take(5));
            return process.ExitCode == 0 ? null : $"LMMS terminó con código {process.ExitCode}";
        }
    }
}
