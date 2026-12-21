using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace RescueRanch.EditorTools
{
    /// Lee una partitura en texto y la despliega en notas. Los patrones de acompañamiento salen de patrones.txt. Como estos
    /// archivos se escriben a mano, todo lo que no se entiende es un error que dice el archivo, la sección, la capa y el compás.
    public sealed class ScoreParser
    {
        private const string ChordsKey = "acordes";
        private const float Normal = 0.8f;
        private const float Accent = 0.95f;
        private const float Soft = 0.6f;
        private const float Epsilon = 0.001f;
        private static readonly Regex LayerLine = new Regex(@"^capa (\w+): (\w+)(?: nivel ([1-5]))?( estaciones)?(?: volumen ([\d.]+))?$");

        private readonly IReadOnlyDictionary<string, AccompanimentPattern> _patterns;
        private readonly Dictionary<string, Dictionary<string, string>> _sections = new Dictionary<string, Dictionary<string, string>>();
        private readonly Score _score;
        private string[] _form = Array.Empty<string>();
        // Dónde va la lectura, para los errores.
        private string _where;

        private ScoreParser(string name, IReadOnlyDictionary<string, AccompanimentPattern> patterns)
        {
            _patterns = patterns;
            _score = new Score { Name = name };
            _where = name;
        }

        /// La partitura de text; name es el nombre del archivo. Un error dice en qué parte está.
        public static Score Parse(string name, string text, IReadOnlyDictionary<string, AccompanimentPattern> patterns)
        {
            var parser = new ScoreParser(name, patterns);
            try
            {
                parser.Read(text);
                parser.CheckHeader();
                parser.Unfold();
            }
            catch (Exception e)
            {
                throw new InvalidDataException($"{parser._where}: {e.Message}", e);
            }

            return parser._score;
        }

        private void Read(string text)
        {
            Dictionary<string, string> section = null;
            string last = null;
            var number = 0;
            foreach (var raw in text.Replace("\r", "").Split('\n'))
            {
                _where = $"{_score.Name}, línea {++number}";
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                if (line[0] == '[')
                {
                    var name = line.Trim('[', ']');
                    if (_sections.ContainsKey(name)) throw new InvalidDataException($"la sección [{name}] está dos veces");
                    section = _sections[name] = new Dictionary<string, string>();
                    last = null;
                }
                else if (section == null) Header(line);
                else if (line[0] == '|')
                {
                    // Sigue la capa de la línea anterior.
                    if (last == null) throw new InvalidDataException("una línea que empieza con | tiene que seguir a una capa");
                    section[last] += " " + line;
                }
                else
                {
                    var (key, value) = KeyValue(line);
                    if (!section.TryAdd(key, value)) throw new InvalidDataException($"\"{key}\" está dos veces en la sección");
                    last = key;
                }
            }
        }

        private void Header(string line)
        {
            var layer = LayerLine.Match(line);
            if (layer.Success)
            {
                var (name, instrument) = (layer.Groups[1].Value, layer.Groups[2].Value);
                if (name == ChordsKey || _score.Layers.Any(l => l.Name == name)) throw new InvalidDataException($"la capa \"{name}\" está dos veces o usa un nombre reservado");
                MusicInstruments.Get(instrument);
                _score.Layers.Add(new ScoreLayer
                {
                    Name = name,
                    Instrument = instrument,
                    Level = layer.Groups[3].Success ? Whole(layer.Groups[3].Value) : 1,
                    Seasonal = layer.Groups[4].Success,
                    Volume = layer.Groups[5].Success ? AccompanimentPattern.Strength(layer.Groups[5].Value) : 1f
                });
                return;
            }

            var (key, value) = KeyValue(line);
            switch (key)
            {
                case "titulo": _score.Title = value; break;
                case "tempo": _score.Tempo = AccompanimentPattern.Number(value); break;
                case "tono":
                    MusicTheory.Scale(value);
                    _score.Key = value;
                    break;
                case "loop": _score.Loops = Choice(value, "sí", "no"); break;
                case "capas": _score.Stems = Choice(value, "separadas", "juntas"); break;
                case "forma": _form = Words(value); break;
                case "compas":
                    var parts = value.Split('/');
                    if (parts.Length != 2) throw new InvalidDataException($"el compás va como 3/4, no \"{value}\"");
                    _score.BeatsPerBar = Whole(parts[0]);
                    _score.BeatUnit = Whole(parts[1]);
                    break;
                default: throw new InvalidDataException($"no entiendo \"{line}\"");
            }
        }

        private void CheckHeader()
        {
            _where = _score.Name;
            void Need(bool present, string what)
            {
                if (!present) throw new InvalidDataException($"falta \"{what}\" en la cabecera");
            }

            Need(!string.IsNullOrEmpty(_score.Title), "titulo:");
            Need(_score.Tempo > 0f, "tempo:");
            Need(_score.BeatsPerBar > 0 && _score.BeatUnit > 0, "compas:");
            Need(_score.Key != null, "tono:");
            Need(_form.Length > 0, "forma:");
            Need(_score.Layers.Count > 0, "capa …:");
        }

        private void Unfold()
        {
            foreach (var name in _form)
            {
                _where = $"{_score.Name}, sección {name}";
                if (!_sections.TryGetValue(name, out var section)) throw new InvalidDataException("la forma la pide y no existe");
                if (!section.TryGetValue(ChordsKey, out var chordLine)) throw new InvalidDataException($"le faltan los \"{ChordsKey}:\"");
                var unknown = section.Keys.FirstOrDefault(k => k != ChordsKey && _score.Layers.All(l => l.Name != k));
                if (unknown != null) throw new InvalidDataException($"no hay ninguna capa que se llame \"{unknown}\"");
                var chords = Bars(chordLine).Select(Words).ToArray();
                foreach (var chord in chords.SelectMany(c => c)) MusicTheory.Chord(chord.TrimEnd('!'));
                foreach (var layer in _score.Layers)
                {
                    _where = $"{_score.Name}, sección {name}, {layer.Name}";
                    if (!section.TryGetValue(layer.Name, out var part) || part == "-") continue;
                    if (part.Length > 0 && part[0] == '@') Accompany(layer, part.Substring(1), chords);
                    else Play(layer, Bars(part), chords.Length);
                }

                _score.Chords.AddRange(chords);
                _score.Bars += chords.Length;
            }

            foreach (var layer in _score.Layers) layer.Tidy();
        }

        // Notas escritas: "F#4:4 A4:4 -:8". El número son semicorcheas; - es silencio, ! una nota fuera del tono, ' un acento y
        // , una nota más suave. Varias notas juntas se escriben con +: D4+F#4:4.
        private void Play(ScoreLayer layer, string[] bars, int expected)
        {
            if (bars.Length != expected) throw new InvalidDataException($"tiene {bars.Length} compases y los acordes {expected}");
            var part = _where;
            for (var bar = 0; bar < bars.Length; bar++)
            {
                _where = $"{part}, compás {bar + 1}";
                var position = 0f;
                foreach (var token in Words(bars[bar]))
                {
                    var parts = token.Split(':');
                    if (parts.Length != 2) throw new InvalidDataException($"a \"{token}\" le falta el largo (va como D5:4)");
                    var length = AccompanimentPattern.Number(parts[1].TrimEnd('\'', ','));
                    var velocity = parts[1].EndsWith('\'') ? Accent : parts[1].EndsWith(',') ? Soft : Normal;
                    if (parts[0] != "-")
                        foreach (var note in parts[0].Split('+'))
                            layer.Notes.Add(new ScoreNote(PitchOf(layer, note.TrimEnd('!')), StartOf(bar) + position, length, velocity, note.EndsWith('!')));
                    position += length;
                }

                if (Math.Abs(position - _score.StepsPerBar) > Epsilon)
                    throw new InvalidDataException($"suma {position} semicorcheas y el compás tiene {_score.StepsPerBar}");
            }
        }

        // En la percusión las notas se llaman como los golpes del kit: madera:2.
        private static int PitchOf(ScoreLayer layer, string note) => layer.IsPercussion ? AccompanimentPattern.Drum(note) : MusicTheory.Pitch(note);

        // Un patrón se repite en cada compás con las notas de su acorde. Un compás con dos acordes ("G A7") los reparte por
        // mitades: lo que suena de una a otra se corta y se vuelve a tocar con el segundo.
        private void Accompany(ScoreLayer layer, string patternName, string[][] chords)
        {
            if (!_patterns.TryGetValue(patternName, out var pattern)) throw new InvalidDataException($"no existe el patrón {patternName}");
            if (pattern.Steps != _score.StepsPerBar) throw new InvalidDataException($"el patrón {patternName} no es de un compás de {_score.BeatsPerBar}/{_score.BeatUnit}");
            if (pattern.IsPercussion != layer.IsPercussion) throw new InvalidDataException($"el patrón {patternName} {(pattern.IsPercussion ? "es" : "no es")} de percusión");
            var register = MusicInstruments.Get(layer.Instrument);
            for (var bar = 0; bar < chords.Length; bar++)
            {
                var names = layer.IsPercussion ? new[] { chords[bar][0] } : chords[bar];
                var share = _score.StepsPerBar / (float)names.Length;
                foreach (var hit in pattern.Hits)
                    for (var start = hit.Start; start < hit.Start + hit.Length - Epsilon;)
                    {
                        var index = Math.Min(names.Length - 1, (int)(start / share + Epsilon));
                        var end = index == names.Length - 1 ? hit.Start + hit.Length : Math.Min(hit.Start + hit.Length, (index + 1) * share);
                        foreach (var (pitch, delay, velocity) in hit.Pitches(names[index].TrimEnd('!'), register))
                            layer.Notes.Add(new ScoreNote(pitch, StartOf(bar) + start + delay, end - start - delay, velocity, names[index].EndsWith('!')));
                        start = end;
                    }
            }
        }

        private float StartOf(int bar) => (_score.Bars + bar) * _score.StepsPerBar;

        private static (string key, string value) KeyValue(string line)
        {
            var colon = line.IndexOf(':');
            if (colon <= 0) throw new InvalidDataException($"no entiendo \"{line}\": va como \"nombre: valor\"");
            return (line.Substring(0, colon).Trim(), line.Substring(colon + 1).Trim());
        }

        private static bool Choice(string value, string yes, string no) =>
            value == yes || (value == no ? false : throw new InvalidDataException($"va \"{yes}\" o \"{no}\", no \"{value}\""));

        private static string[] Bars(string text) => text.Split('|').Select(b => b.Trim()).Where(b => b.Length > 0).ToArray();

        private static string[] Words(string text) => text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        private static int Whole(string text) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            ? number
            : throw new InvalidDataException($"\"{text}\" no es un número entero");
    }
}
