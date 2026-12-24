using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RescueRanch.Core;
using RescueRanch.EditorTools;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// Las reglas de arquitectura de CLAUDE.md y docs/calidad.md, revisadas sobre el código fuente y los tipos compilados.
    public class ArchitectureTests
    {
        private const int MaxFileLines = 300;
        private const int MaxMethodLines = 40;

        // La lógica en C# puro: no conoce escenas, componentes, la UI, las vistas ni el Editor, y no lee el reloj ni la entrada de
        // Unity (es determinista: el tiempo le llega como argumento).
        private static readonly string[] LogicFolders = { "Core", "Animales", "Santuario", "Misiones", "Inventario", "Guardado", "Vecinos", "Historia", "Exploracion" };
        private static readonly string[] ForbiddenInLogic =
        {
            "MonoBehaviour", "Component", "GameObject", "Transform", "Camera", "SpriteRenderer", "SceneManager", "UnityEngine.SceneManagement",
            "UnityEngine.UIElements", "UnityEngine.UI", "TMPro", "UnityEditor", "Time", "Input", "RescueRanch.UI", "RescueRanch.View",
            "RescueRanch.Game", "RescueRanch.Playtest", "RescueRanch.Audio"
        };

        // Cada carpeta con su namespace (las carpetas van en español y los namespaces en inglés).
        private static readonly Dictionary<string, string> Namespaces = new Dictionary<string, string>
        {
            { "Scripts/Animales", "RescueRanch.Animals" }, { "Scripts/Core", "RescueRanch.Core" }, { "Scripts/Guardado", "RescueRanch.Saving" },
            { "Scripts/Historia", "RescueRanch.Story" }, { "Scripts/Exploracion", "RescueRanch.Exploration" }, { "Scripts/Inventario", "RescueRanch.Inventory" }, { "Scripts/Misiones", "RescueRanch.Missions" }, { "Scripts/Partida", "RescueRanch.Game" },
            { "Scripts/Prueba", "RescueRanch.Playtest" }, { "Scripts/Santuario", "RescueRanch.Sanctuary" }, { "Scripts/Sonido", "RescueRanch.Audio" },
            { "Scripts/UI", "RescueRanch.UI" }, { "Scripts/Vecinos", "RescueRanch.Neighbors" }, { "Scripts/Vista", "RescueRanch.View" },
            { "Editor", "RescueRanch.EditorTools" }, { "Tests/EditMode", "RescueRanch.Tests" }, { "Tests/PlayMode", "RescueRanch.Tests" }
        };

        // Estado estático que cambia, aceptado como decisión en el reporte (calidad.md): el singleton de la partida y con qué
        // se está jugando, que lo pregunta Texts en cualquier escena.
        private static readonly string[] AllowedStaticState =
        {
            "RescueRanch.Game.GameRoot.<Instance>k__BackingField", "RescueRanch.UI.ControlHints._current"
        };

        private static readonly Regex Control = new Regex(@"^(if|else|for|foreach|while|switch|catch|try|finally|using|lock|do|case|default)\b");
        private static readonly Regex SignatureEnd = new Regex(@"\)\s*(where\s+.*)?$");

        private static string ProjectRoot => Path.Combine(Application.dataPath, "_Proyecto");

        [Test]
        public void Logic_UsesNoScenesBehavioursUiOrEditor()
        {
            var found = new List<string>();
            foreach (var folder in LogicFolders)
                foreach (var file in SourceFiles(Path.Combine("Scripts", folder)))
                {
                    var code = WithoutComments(File.ReadAllText(file));
                    found.AddRange(ForbiddenInLogic.Where(word => Regex.IsMatch(code, $@"\b{Regex.Escape(word)}\b")).Select(word => $"{Name(file)}: {word}"));
                }

            Assert.IsEmpty(found, "La lógica no conoce escenas, MonoBehaviour, UI ni el Editor:\n" + string.Join("\n", found));
        }

        [Test]
        public void TheGame_DoesNotUsePlaytestCode()
        {
            var users = SourceFiles("Scripts").Where(f => !Name(f).StartsWith("Scripts/Prueba/", StringComparison.Ordinal))
                .Where(f => Regex.IsMatch(WithoutComments(File.ReadAllText(f)), @"\bPlaytest\b")).Select(Name).ToList();
            Assert.IsEmpty(users, "Scripts/Prueba es solo para probar; lo que llega al jugador va en otra carpeta:\n" + string.Join("\n", users));
        }

        [Test]
        public void Logic_HasNoComponentTypes()
        {
            var logic = typeof(GameClock).Assembly.GetTypes()
                .Where(t => t.Namespace != null && LogicFolders.Select(f => Namespaces["Scripts/" + f])
                    .Any(ns => t.Namespace == ns || t.Namespace.StartsWith(ns + ".", StringComparison.Ordinal)))
                .Where(t => typeof(Component).IsAssignableFrom(t)).Select(t => t.FullName).ToList();
            Assert.IsEmpty(logic, "Tipos de lógica que son componentes de escena: " + string.Join(", ", logic));
        }

        [Test]
        public void StaticFields_AreConstantOrReadonly()
        {
            var assemblies = new[] { typeof(GameClock).Assembly, typeof(ArtGenerator).Assembly };
            var mutable = assemblies.SelectMany(a => a.GetTypes())
                .Where(t => !t.IsDefined(typeof(CompilerGeneratedAttribute), true))
                .SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                    .Where(f => !f.IsLiteral && !f.IsInitOnly).Select(f => $"{t.FullName}.{f.Name}"))
                .Where(name => !AllowedStaticState.Contains(name)).ToList();
            Assert.IsEmpty(mutable, "Campos estáticos que cambian (calidad.md): " + string.Join(", ", mutable));
        }

        [Test]
        public void PublicStaticCollections_AreReadOnly()
        {
            // Un static readonly que entrega un arreglo o una lista deja que cualquiera cambie su contenido: se expone IReadOnlyList.
            var assemblies = new[] { typeof(GameClock).Assembly, typeof(ArtGenerator).Assembly };
            var open = assemblies.SelectMany(a => a.GetTypes())
                .SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly).Where(f => IsWritableCollection(f.FieldType))
                    .Select(f => $"{t.FullName}.{f.Name}"))
                .ToList();
            Assert.IsEmpty(open, "Colecciones estáticas públicas que se pueden modificar: " + string.Join(", ", open));
        }

        [Test]
        public void Namespaces_MatchTheirFolder()
        {
            var wrong = new List<string>();
            foreach (var pair in Namespaces)
                foreach (var file in SourceFiles(pair.Key))
                {
                    var code = File.ReadAllText(file);
                    var match = Regex.Match(code, @"^namespace\s+([\w.]+)", RegexOptions.Multiline);
                    // Solo un archivo de atributos del assembly (AnalyzerSuppressions) puede no tener namespace.
                    if (!match.Success && Regex.IsMatch(WithoutComments(code), @"\b(class|struct|enum|interface)\b")) wrong.Add($"{Name(file)}: sin namespace");
                    else if (match.Success && match.Groups[1].Value != pair.Value) wrong.Add($"{Name(file)}: {match.Groups[1].Value}, se esperaba {pair.Value}");
                }

            // Una carpeta nueva en Scripts necesita su namespace en esta lista.
            var scripts = Path.Combine(ProjectRoot, "Scripts");
            wrong.AddRange(Directory.GetDirectories(scripts).Select(d => "Scripts/" + Path.GetFileName(d)).Where(d => !Namespaces.ContainsKey(d))
                .Select(d => $"{d}: carpeta sin namespace en ArchitectureTests"));
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        [Test]
        public void Classes_FitInThreeHundredLines()
        {
            var big = ProductionFiles().Select(f => (file: f, lines: File.ReadAllLines(f).Length)).Where(x => x.lines > MaxFileLines)
                .Select(x => $"{Name(x.file)}: {x.lines}").ToList();
            Assert.IsEmpty(big, $"Clases de más de {MaxFileLines} líneas (se dividen):\n" + string.Join("\n", big));
        }

        [Test]
        public void Methods_FitInFortyLines()
        {
            var big = ProductionFiles().SelectMany(LongMethods).ToList();
            Assert.IsEmpty(big, $"Métodos de más de {MaxMethodLines} líneas entre sus llaves (se dividen):\n" + string.Join("\n", big));
        }

        [Test]
        public void MethodLength_NamesAMultiLineSignature()
        {
            var lines = new[] { "    private static int Sum(int a,", "        int b) // suma", "    {", "        return a + b;", "    }" };
            Assert.AreEqual(new[] { ("Sum", 3) }, MethodLengths(lines).Select(m => (m.name, m.lines)).ToArray());
        }

        [Test]
        public void MethodLength_CountsTheBodyOfAMethod()
        {
            var lines = new[] { "    public void Do(int x)", "    {", "        if (x > 0)", "        {", "            x++;", "        }", "    }" };
            Assert.AreEqual(new[] { ("Do", 6) }, MethodLengths(lines).Select(m => (m.name, m.lines)).ToArray(),
                "Cuenta desde la llave que abre hasta la que cierra, sin confundir el if con un método");
        }

        // Los límites de líneas valen para el código del juego y del Editor. Las pruebas quedan fuera: una prueba de estrés es una
        // sola idea aunque sea larga (decisión en el reporte del 20, tanda 2).
        private static IEnumerable<string> ProductionFiles() => SourceFiles("Scripts").Concat(SourceFiles("Editor"));

        private static IEnumerable<string> LongMethods(string file) =>
            MethodLengths(File.ReadAllLines(file)).Where(m => m.lines > MaxMethodLines).Select(m => $"{Name(file)}: {m.name} ({m.lines})");

        // Un método empieza en una línea "{" sola cuyo renglón anterior es una firma que cierra con ")"; mide hasta su "}".
        private static IEnumerable<(string name, int lines)> MethodLengths(string[] lines)
        {
            for (var i = 1; i < lines.Length; i++)
            {
                if (lines[i].Trim() != "{") continue;
                var signature = WithoutComments(lines[i - 1]).Trim();
                if (!SignatureEnd.IsMatch(signature) || Control.IsMatch(signature) || signature.Length == 0) continue;
                var depth = 0;
                var end = i;
                for (; end < lines.Length; end++)
                {
                    depth += lines[end].Count(c => c == '{') - lines[end].Count(c => c == '}');
                    if (depth == 0) break;
                }

                yield return (NameAbove(lines, i - 1), end - i + 1);
            }
        }

        // El nombre del método: en la línea de la firma o, si la firma ocupa varias, en una de las de arriba.
        private static string NameAbove(string[] lines, int last)
        {
            for (var j = last; j >= 0 && j > last - 4; j--)
            {
                var match = Regex.Match(lines[j], @"(\w+)\s*(<[^>]*>)?\s*\(");
                if (match.Success) return match.Groups[1].Value;
            }

            return "?";
        }

        private static bool IsWritableCollection(Type type) =>
            type.IsArray || (type.IsGenericType && new[] { typeof(List<>), typeof(Dictionary<,>), typeof(HashSet<>) }.Contains(type.GetGenericTypeDefinition()));

        private static IEnumerable<string> SourceFiles(string folder)
        {
            var path = Path.Combine(ProjectRoot, folder);
            return Directory.Exists(path) ? Directory.GetFiles(path, "*.cs", SearchOption.AllDirectories) : Enumerable.Empty<string>();
        }

        private static string WithoutComments(string code) => Regex.Replace(code, @"//.*$", "", RegexOptions.Multiline);

        private static string Name(string file) => file.Substring(ProjectRoot.Length + 1).Replace('\\', '/');
    }
}
