using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Arma las versiones de prueba fuera del repo, en la carpeta Builds junto a la del repo. Primero
    /// construye el contenido de Addressables, que Localization usa para las tablas. En modo batch:
    /// -buildTarget Win64 -executeMethod RescueRanch.EditorTools.GameBuilder.BuildWindows (o -buildTarget WebGL y BuildWeb, o -buildTarget Android y BuildAndroid)
    public static class GameBuilder
    {
        /// La carpeta de las builds: hermana de la carpeta del repo.
        public static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "Builds"));

        [MenuItem("Rescue Ranch/Builds/Windows (desarrollo)")]
        public static void BuildWindows() =>
            Build(BuildTarget.StandaloneWindows64, Path.Combine(Root, "Windows", "RescueRanch.exe"), BuildOptions.Development);

        [MenuItem("Rescue Ranch/Builds/Web")]
        public static void BuildWeb() => Build(BuildTarget.WebGL, Path.Combine(Root, "Web"), BuildOptions.None);

        [MenuItem("Rescue Ranch/Builds/Android (APK de prueba)")]
        public static void BuildAndroid()
        {
            Directory.CreateDirectory(Path.Combine(Root, "Android"));
            EditorUserBuildSettings.buildAppBundle = false;
            Build(BuildTarget.Android, Path.Combine(Root, "Android", "RescueRanch.apk"), BuildOptions.Development);
        }

        // Addressables arma los textos para la plataforma activa: con otra, la build sale sin ningún texto.
        private static void ActivatePlatform(BuildTarget target)
        {
            if (EditorUserBuildSettings.activeBuildTarget == target) return;
            // Unity no deja cambiar de plataforma en modo batch
            if (Application.isBatchMode) throw new InvalidOperationException($"Agrega -buildTarget {(target == BuildTarget.StandaloneWindows64 ? "Win64" : target.ToString())} al comando");
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(target), target))
                throw new InvalidOperationException($"No se pudo cambiar a {target}: revisa que su módulo esté instalado en Unity Hub");
        }

        private static void Build(BuildTarget target, string path, BuildOptions options)
        {
            var started = DateTime.Now;
            ActivatePlatform(target);
            AddressableAssetSettings.BuildPlayerContent(out var content);
            if (!string.IsNullOrEmpty(content.Error)) throw new InvalidOperationException($"Addressables: {content.Error}");
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) throw new InvalidOperationException("No hay escenas: corre Rescue Ranch > Armar escenas del juego");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes, locationPathName = path, target = target, options = options });
            var summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"La build de {target} terminó en {summary.result} con {summary.totalErrors} errores");
            Debug.Log($"[GameBuilder] {target} en {path}: {summary.totalSize / (1024f * 1024f):0.0} MB, {(DateTime.Now - started).TotalSeconds:0} s");
        }
    }
}
