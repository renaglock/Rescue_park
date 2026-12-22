using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Una pista por tocar en LMMS. El proyecto se lee una sola vez: si el usuario lo guarda de nuevo mientras suena, la huella sigue
    /// siendo la de lo que se tocó, y la próxima vez se toca otra vez.
    public sealed class LmmsJob
    {
        // Súbelo cuando el código cambie lo que hace con el sonido (Fit, ForRendering): todo se vuelve a tocar.
        private const int Version = 3;

        public Score Score { get; }
        public XDocument Project { get; }
        /// Si el proyecto es del usuario: entonces se respeta su mezcla.
        public bool IsOwn { get; }
        /// Todo lo que cambia el sonido, resumido: si no cambió, no hay que tocar la pista de nuevo.
        public string Print { get; }
        /// Una pista del usuario que suena en un solo archivo se toca entera: así suenan también las pistas que haya agregado.
        public bool IsWhole => IsOwn && !Score.Stems;

        private LmmsJob(Score score, XDocument project, bool isOwn, string print)
        {
            Score = score;
            Project = project;
            IsOwn = isOwn;
            Print = print;
        }

        /// El proyecto del usuario, si guardó uno en finals; si no, el de la partitura, con todas las capas al mismo volumen.
        public static LmmsJob Of(Score score, string finals, MusicTargets targets, string soundFontPrint)
        {
            var own = NewestProject(finals, score.Name);
            var project = own == null ? LmmsProject.Write(score, _ => 1) : LmmsProject.Load(own);
            var volumes = string.Join(" ", score.Layers.Select(l => l.Volume.ToString(CultureInfo.InvariantCulture)));
            var all = FormattableString.Invariant($"{Version} {project}{JsonUtility.ToJson(targets)}{volumes} {score.Loops} {score.Stems} {score.Tempo} {score.Steps} {soundFontPrint}");
            return new LmmsJob(score, project, own != null, Hash(Encoding.UTF8.GetBytes(all)));
        }

        /// El proyecto guardado con ese nombre; si está en los dos formatos, el más nuevo.
        public static string NewestProject(string folder, string name) =>
            new[] { ".mmp", ".mmpz" }.Select(e => Path.Combine(folder, name + e)).Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();

        /// Los proyectos de la carpeta que el juego no va a usar, y por qué.
        public static IEnumerable<string> Ignored(string folder, IReadOnlyList<Score> scores)
        {
            foreach (var file in Projects(folder))
            {
                var name = Path.GetFileNameWithoutExtension(file);
                if (scores.All(s => s.Name != name)) yield return $"{file}: ninguna partitura se llama \"{name}\"";
                else if (NewestProject(folder, name) != file) yield return $"{file}: hay otro más nuevo con el mismo nombre";
            }
        }

        /// Los proyectos de la carpeta con cambios del usuario que el juego no va a usar, porque no están en finals. Uno que no se
        /// puede leer se nombra y no detiene a los demás.
        public static IEnumerable<string> Forgotten(string folder, string finals) =>
            Projects(folder).Where(f => NewestProject(finals, Path.GetFileNameWithoutExtension(f)) == null).Select(file =>
            {
                try
                {
                    return LmmsProject.IsSavedByUser(LmmsProject.Load(file))
                        ? $"{file} tiene cambios tuyos, pero el juego no los usa: ábrelo y guárdalo con Archivo > Guardar como… en {finals}, con el mismo nombre" : null;
                }
                catch (Exception error) when (MusicGenerator.IsFileError(error))
                {
                    return $"No se puede leer {file}: {error.Message}";
                }
            }).Where(warning => warning != null);

        // Solo .mmp y .mmpz: LMMS deja al lado copias .bak, que no son proyectos del usuario.
        private static IEnumerable<string> Projects(string folder) => Directory.Exists(folder)
            ? Directory.GetFiles(folder).Where(f => f.EndsWith(".mmp", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".mmpz", StringComparison.OrdinalIgnoreCase)) : Enumerable.Empty<string>();

        /// La huella de un archivo o de un texto.
        public static string Hash(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
        }
    }
}
