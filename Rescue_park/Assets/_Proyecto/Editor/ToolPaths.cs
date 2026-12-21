using System;
using System.IO;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Las rutas de los programas de este PC (Unity, Pixelorama, LMMS y ffmpeg). Viven en herramientas/rutas.local.json,
    /// fuera de git: cada uno copia herramientas/rutas.ejemplo.json con sus rutas y no toca nada más.
    [Serializable]
    public class ToolPaths
    {
        // Una ruta vacía quiere decir que el programa no está instalado.
        public string unity;
        public string pixelorama;
        public string lmms;
        public string ffmpeg;

        /// herramientas/rutas.local.json, junto al proyecto de Unity.
        public static string LocalFile => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "herramientas", "rutas.local.json"));

        /// Las rutas de este PC; si falta el archivo, el error dice cómo crearlo.
        public static ToolPaths Load() => Load(LocalFile);

        /// Las rutas guardadas en file.
        public static ToolPaths Load(string file)
        {
            if (!File.Exists(file))
                throw new FileNotFoundException($"Falta {file}. Copia herramientas/rutas.ejemplo.json con el nombre rutas.local.json y "
                    + "pon ahí las rutas de los programas de tu PC. Ese archivo no se sube a git.", file);
            return JsonUtility.FromJson<ToolPaths>(File.ReadAllText(file)) ?? new ToolPaths();
        }
    }
}
