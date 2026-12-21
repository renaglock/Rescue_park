using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace RescueRanch.EditorTools
{
    /// Ida y vuelta con Pixelorama. Rescue Ranch > Retocar en Pixelorama escribe la hoja elegida en herramientas/arte/retoques
    /// y la abre; lo que se guarda en herramientas/arte/pixelorama con la misma ruta pasa a Arte/Final con Generar arte, y ahí
    /// gana siempre sobre lo generado.
    public static class PixeloramaBridge
    {
        private const int ExportTimeoutMs = 60000;
        private const string PaletteName = "Rescue Ranch";
        private const string Title = "Retocar en Pixelorama";

        /// Donde se deja el borrador para retocar (fuera de git).
        public static string DraftsFolder => Path.Combine(ArtGenerator.ArtFolder, "retoques");
        /// Donde el usuario guarda lo retocado: esto manda y va en git.
        public static string FinalsFolder => Path.Combine(ArtGenerator.ArtFolder, "pixelorama");

        [MenuItem("Rescue Ranch/Retocar en Pixelorama")]
        public static void Retouch()
        {
            var name = SelectedSheet();
            if (name == null) return;
            var exe = FindExe(out var missing);
            if (exe == null)
            {
                EditorUtility.DisplayDialog(Title, missing, "Entendido");
                return;
            }

            var file = Path.GetFullPath(Path.Combine(FinalsFolder, name + ".pxo"));
            if (!File.Exists(file))
            {
                if (File.Exists(FinalPng(name)))
                {
                    EditorUtility.DisplayDialog(Title, $"Esta hoja ya tiene un PNG en {FinalPng(name)}, pero no su .pxo. Un borrador nuevo partiría del dibujo "
                        + "generado y al final pisaría ese PNG. Abre el PNG directamente en Pixelorama, o muévelo a otra carpeta y vuelve a intentar.", "Entendido");
                    return;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(file));
                EditorUtility.DisplayDialog(Title, $"Se abre un borrador de {name}. Al terminar de pintar:\n\n1. En Pixelorama elige Archivo > Guardar como…\n"
                    + $"2. Guárdalo como {file}\n3. En Unity elige Rescue Ranch > Generar arte.\n\nCon Ctrl+S queda solo en el borrador y el juego no lo usa.", "Abrir");
                file = Draft(name);
            }

            WritePalette();
            Process.Start(new ProcessStartInfo(exe, $"\"{file}\"") { UseShellExecute = false });
            Debug.Log($"[Pixelorama] Abierto {file}. La paleta del juego se llama \"{PaletteName}\".");
        }

        /// Exporta a Arte/Final todo lo retocado. Lo que no calza con su hoja avisa y no se copia: el PNG que había sigue sirviendo.
        public static void ExportAll(IReadOnlyList<PixelSheet> sheets, IReadOnlyDictionary<char, Color32> palette)
        {
            foreach (var draft in ForgottenDrafts())
                Debug.LogWarning($"[Pixelorama] {draft} tiene cambios tuyos, pero el juego no usa los borradores: ábrelo y guárdalo con Archivo > Guardar como… en {FinalsFolder}, con la misma ruta");
            if (!Directory.Exists(FinalsFolder)) return;
            var files = Directory.GetFiles(FinalsFolder, "*.pxo", SearchOption.AllDirectories);
            if (files.Length == 0) return;
            var exe = FindExe(out var missing);
            if (exe == null)
            {
                Debug.LogWarning($"[Pixelorama] {missing} Se usan los PNG que ya están en {ArtGenerator.FinalFolder}.");
                return;
            }

            try
            {
                for (var i = 0; i < files.Length; i++)
                {
                    var name = SheetName(FinalsFolder, files[i]);
                    EditorUtility.DisplayProgressBar("Exportando de Pixelorama", name, i / (float)files.Length);
                    var problem = Import(exe, files[i], sheets.FirstOrDefault(s => s.Name == name), palette, FinalPng(name));
                    if (problem != null) Debug.LogWarning($"[Pixelorama] {name}: {problem}");
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        /// Exporta un .pxo y lo copia a output solo si calza con su hoja. Devuelve qué tiene mal, o null.
        public static string Import(string exe, string pxo, PixelSheet sheet, IReadOnlyDictionary<char, Color32> palette, string output)
        {
            if (sheet == null) return "no hay una hoja con ese nombre en herramientas/arte/sprites, así que el juego no lo usa";
            var problem = PxoFile.Mismatch(File.ReadAllBytes(pxo), sheet);
            if (problem != null) return problem;
            if (!File.Exists(output) || File.GetLastWriteTimeUtc(output) < File.GetLastWriteTimeUtc(pxo))
            {
                // Se exporta afuera de Assets: lo que Pixelorama deje de más, o a medias, nunca llega al proyecto.
                var folder = Path.Combine(Path.GetTempPath(), "rescue-ranch-pxo", Path.GetRandomFileName());
                Directory.CreateDirectory(folder);
                try
                {
                    var fresh = Path.Combine(folder, "hoja.png");
                    problem = Export(exe, pxo, fresh) ?? SizeProblem(File.ReadAllBytes(fresh), sheet);
                    if (problem != null) return problem;
                    Directory.CreateDirectory(Path.GetDirectoryName(output));
                    File.WriteAllBytes(output, File.ReadAllBytes(fresh));
                }
                finally
                {
                    Directory.Delete(folder, true);
                }
            }

            return ColorProblem(File.ReadAllBytes(output), palette);
        }

        /// Exporta un .pxo a una hoja PNG con Pixelorama; devuelve null si salió bien, o qué falló. La carpeta de output tiene que
        /// ser temporal: ahí queda también la configuración de esta corrida.
        public static string Export(string exe, string pxo, string output)
        {
            var info = new ProcessStartInfo(exe, $"--headless --quit -- \"{pxo}\" --export --spritesheet --scale 1 --output \"{output}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            // Con su propia carpeta de datos, no llena los archivos recientes ni cambia la carpeta por defecto del usuario.
            info.EnvironmentVariables["APPDATA"] = Path.Combine(Path.GetDirectoryName(output), "datos");
            using var process = new Process { StartInfo = info };
            // Las dos salidas se leen a la vez y se descartan: leer una tras otra puede trabar a Pixelorama si la otra se llena.
            process.OutputDataReceived += (_, __) => { };
            process.ErrorDataReceived += (_, __) => { };
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            if (!process.WaitForExit(ExportTimeoutMs))
            {
                process.Kill();
                process.WaitForExit();
                return "Pixelorama tardó más de un minuto en exportarlo y se cerró";
            }

            return File.Exists(output) ? null : "Pixelorama no lo exportó: en Archivo > Exportar, deja una sola hoja (sin separar las capas) y guárdalo de nuevo";
        }

        /// Si el PNG no mide lo mismo que su hoja, cuánto mide cada uno; null si calza.
        public static string SizeProblem(byte[] png, PixelSheet sheet) => Read(png, texture =>
            texture.width == sheet.Width && texture.height == sheet.Height
                ? null
                : $"mide {texture.width}×{texture.height} y la hoja {sheet.Width}×{sheet.Height}, así que no se copió");

        /// Cuántos píxeles no son de la paleta del juego; null si ninguno.
        public static string ColorProblem(byte[] png, IReadOnlyDictionary<char, Color32> palette) => Read(png, texture =>
        {
            var colors = palette.Values.Select(c => (c.r, c.g, c.b)).ToHashSet();
            var wrong = texture.GetPixels32().Count(p => p.a != 0 && (p.a != 255 || !colors.Contains((p.r, p.g, p.b))));
            return wrong == 0 ? null : $"{wrong} píxeles con un color fuera de la paleta \"{PaletteName}\" o semitransparentes";
        });

        /// Copia la paleta del juego a la carpeta de paletas de Pixelorama.
        public static void WritePalette()
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Pixelorama", "Palettes");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, PaletteName + ".json"), PxoFile.Palette(ArtGenerator.LoadPalette()));
        }

        // El borrador de la hoja: uno nuevo, o el que el usuario dejó a medias si quiere seguirlo.
        private static string Draft(string name)
        {
            var path = Path.GetFullPath(Path.Combine(DraftsFolder, name + ".pxo"));
            // Esc y cerrar la ventana cuentan como el segundo botón: por eso ese es el que no borra nada.
            if (File.Exists(path) && PxoFile.SavedByUser(File.ReadAllBytes(path))
                && !EditorUtility.DisplayDialog(Title, "Ya tienes un borrador de esta hoja con cambios tuyos. Si empiezas de nuevo, esos cambios se pierden.", "Empezar de nuevo", "Seguir con el borrador"))
                return path;
            var palette = ArtGenerator.LoadPalette();
            var sheet = PixelSheet.Parse(File.ReadAllText(Path.Combine(ArtGenerator.SpritesFolder, name + ".txt")), palette);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, PxoFile.Write(sheet, palette));
            return path;
        }

        // Borradores que el usuario guardó con Ctrl+S y nunca pasó a la carpeta que usa el juego.
        private static IEnumerable<string> ForgottenDrafts() => !Directory.Exists(DraftsFolder)
            ? Enumerable.Empty<string>()
            : Directory.GetFiles(DraftsFolder, "*.pxo", SearchOption.AllDirectories)
                .Where(f => !File.Exists(Path.Combine(FinalsFolder, Path.GetRelativePath(DraftsFolder, f))) && PxoFile.SavedByUser(File.ReadAllBytes(f)));

        // La ruta de Pixelorama en este PC; si no está, null y qué hacer.
        private static string FindExe(out string missing)
        {
            var exe = File.Exists(ToolPaths.LocalFile) ? ToolPaths.Load().pixelorama : null;
            missing = File.Exists(exe) ? null : $"No encuentro Pixelorama en \"{exe}\". Instálalo y pon su ruta en {ToolPaths.LocalFile} (se crea copiando rutas.ejemplo.json).";
            return missing == null ? exe : null;
        }

        private static string FinalPng(string name) => Path.Combine(ArtGenerator.FinalFolder, name + ".png").Replace('\\', '/');

        private static string SheetName(string folder, string file) => Path.ChangeExtension(Path.GetRelativePath(folder, file), null).Replace('\\', '/');

        // La hoja del PNG elegido en la ventana Project o, si no hay, la que se elija en el diálogo.
        private static string SelectedSheet()
        {
            var selected = AssetDatabase.GetAssetPath(Selection.activeObject);
            foreach (var folder in new[] { ArtGenerator.GeneratedFolder, ArtGenerator.FinalFolder })
            {
                if (!selected.StartsWith(folder + "/") || !selected.EndsWith(".png")) continue;
                var name = SheetName(folder, selected);
                if (File.Exists(Path.Combine(ArtGenerator.SpritesFolder, name + ".txt"))) return name;
                EditorUtility.DisplayDialog(Title, $"{name} es la variante de una estación: sale sola de la hoja base, cambiándole los colores. Elige la hoja base.", "Entendido");
                return null;
            }

            var file = EditorUtility.OpenFilePanel("¿Qué hoja quieres retocar?", ArtGenerator.SpritesFolder, "txt");
            return string.IsNullOrEmpty(file) ? null : SheetName(ArtGenerator.SpritesFolder, file);
        }

        private static string Read(byte[] png, Func<Texture2D, string> check)
        {
            var texture = new Texture2D(2, 2);
            try
            {
                return texture.LoadImage(png) ? check(texture) : "no es un PNG que se pueda leer";
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }
    }
}
