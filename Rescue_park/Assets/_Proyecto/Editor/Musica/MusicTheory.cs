using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RescueRanch.EditorTools
{
    /// Notas, tonos y acordes de las partituras. Los nombres de las notas van en cifrado (F#4) y los tonos en español (Re mayor).
    public static class MusicTheory
    {
        private static readonly Dictionary<char, int> Letters = new Dictionary<char, int> { ['C'] = 0, ['D'] = 2, ['E'] = 4, ['F'] = 5, ['G'] = 7, ['A'] = 9, ['B'] = 11 };
        private static readonly Dictionary<string, int> Tonics = new Dictionary<string, int>
        {
            ["Do"] = 0, ["Re"] = 2, ["Mi"] = 4, ["Fa"] = 5, ["Sol"] = 7, ["La"] = 9, ["Si"] = 11
        };

        private static readonly Dictionary<string, int[]> Qualities = new Dictionary<string, int[]>
        {
            [""] = new[] { 0, 4, 7 }, ["m"] = new[] { 0, 3, 7 }, ["7"] = new[] { 0, 4, 7, 10 }, ["m7"] = new[] { 0, 3, 7, 10 },
            ["maj7"] = new[] { 0, 4, 7, 11 }, ["sus4"] = new[] { 0, 5, 7 }, ["6"] = new[] { 0, 4, 7, 9 }, ["add9"] = new[] { 0, 4, 7, 2 }, ["dim"] = new[] { 0, 3, 6 }
        };

        /// El número MIDI de una nota en cifrado: C4 es 60.
        public static int Pitch(string name)
        {
            var (tone, used) = Tone(name);
            if (!int.TryParse(name.Substring(used), out var octave)) throw new InvalidDataException($"no entiendo la nota \"{name}\"");
            return (octave + 1) * 12 + tone;
        }

        /// Las 7 notas del tono (0 = Do), con la tónica primero. En menor va también la sensible (menor armónica).
        public static int[] Scale(string key)
        {
            var parts = key.Split(' ');
            var name = parts[0].TrimEnd('#', 'b');
            if (parts.Length != 2 || !Tonics.TryGetValue(name, out var tonic) || parts[0].Length > name.Length + 1 || (parts[1] != "mayor" && parts[1] != "menor"))
                throw new InvalidDataException($"no entiendo el tono \"{key}\": va como \"Re mayor\" o \"Sib menor\"");
            if (parts[0].Length > name.Length) tonic += parts[0].EndsWith('#') ? 1 : 11;
            var steps = parts[1] == "mayor" ? new[] { 0, 2, 4, 5, 7, 9, 11 } : new[] { 0, 2, 3, 5, 7, 8, 10, 11 };
            return steps.Select(s => (tonic + s) % 12).ToArray();
        }

        /// Un acorde en cifrado (D, Em7, A7, D/F#): sus notas desde la fundamental y la nota del bajo.
        public static (int[] tones, int bass) Chord(string name)
        {
            var slash = name.Split('/');
            var (root, used) = Tone(slash[0]);
            if (slash.Length > 2 || !Qualities.TryGetValue(slash[0].Substring(used), out var steps)) throw new InvalidDataException($"no entiendo el acorde \"{name}\"");
            var bass = slash.Length > 1 ? Tone(slash[1]).tone : root;
            return (steps.Select(s => (root + s + 12) % 12).ToArray(), (bass + 12) % 12);
        }

        /// La nota de esa clase más grave que no baja de low.
        public static int AtOrAbove(int pitchClass, int low) => low + (((pitchClass - low) % 12) + 12) % 12;

        // La letra con su alteración, y cuántos caracteres ocupa. Do bemol da −1: es el Si de la octava de abajo.
        private static (int tone, int used) Tone(string name)
        {
            if (name.Length == 0 || !Letters.TryGetValue(name[0], out var tone)) throw new InvalidDataException($"no entiendo la nota \"{name}\"");
            if (name.Length > 1 && name[1] == '#') return (tone + 1, 2);
            if (name.Length > 1 && name[1] == 'b') return (tone - 1, 2);
            return (tone, 1);
        }
    }
}
