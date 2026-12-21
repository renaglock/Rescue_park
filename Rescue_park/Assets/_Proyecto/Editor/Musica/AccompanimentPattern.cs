using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace RescueRanch.EditorTools
{
    /// Un compás de acompañamiento (patrones.txt): qué parte del acorde suena en cada momento.
    public sealed class AccompanimentPattern
    {
        // Entre cuerda y cuerda de un rasgueo, en semicorcheas.
        private const float StrumDelay = 0.09f;
        // Los golpes que salen del acorde, además de sus notas por número (1 a 9). Ver patrones.txt.
        private const string ChordHits = "b q o r s c";

        /// El kit de percusión, con los números de General MIDI.
        private static readonly Dictionary<string, int> Kit = new Dictionary<string, int>
        {
            ["bombo"] = 36, ["cascabel"] = 83, ["semilla"] = 82, ["madera"] = 76, ["madera2"] = 77, ["pandero"] = 54, ["triangulo"] = 81
        };

        public int Steps { get; }
        public IReadOnlyList<Hit> Hits { get; }
        public bool IsPercussion { get; }

        private AccompanimentPattern(int steps, List<Hit> hits)
        {
            Steps = steps;
            Hits = hits;
            IsPercussion = hits[0].IsDrum;
            if (hits.Any(h => h.IsDrum != IsPercussion)) throw new InvalidDataException("mezcla percusión con notas");
        }

        /// El número General MIDI de un golpe del kit.
        public static int Drum(string name) => Kit.TryGetValue(name, out var drum) ? drum : throw new InvalidDataException($"no existe el golpe \"{name}\"");

        /// Los patrones del archivo: "vals 12: b 0 4 0.8 | r 4 3 0.5". Cada golpe dice qué, cuándo, cuánto dura y con qué fuerza.
        public static Dictionary<string, AccompanimentPattern> ParseAll(string text)
        {
            var patterns = new Dictionary<string, AccompanimentPattern>();
            foreach (var line in text.Replace("\r", "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && l[0] != '#'))
                try
                {
                    var halves = line.Split(':');
                    var head = halves[0].Split(' ');
                    if (halves.Length != 2 || head.Length != 2) throw new InvalidDataException("va como \"nombre semicorcheas: golpes\"");
                    var pattern = new AccompanimentPattern((int)Number(head[1]), halves[1].Split('|').Select(h => new Hit(h.Trim())).ToList());
                    if (!patterns.TryAdd(head[0], pattern)) throw new InvalidDataException("está dos veces");
                }
                catch (Exception e)
                {
                    throw new InvalidDataException($"patrones.txt, \"{line}\": {e.Message}", e);
                }

            return patterns;
        }

        /// Un número con punto decimal. La coma no vale: 0,8 se leería como 8.
        internal static float Number(string text) => float.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number)
            ? number
            : throw new InvalidDataException($"\"{text}\" no es un número (los decimales van con punto)");

        /// Una fuerza o un volumen: más de 0 y hasta 1.
        internal static float Strength(string text)
        {
            var strength = Number(text);
            return strength > 0f && strength <= 1f ? strength : throw new InvalidDataException($"la fuerza va de 0 a 1, no {text}");
        }

        /// Un golpe del patrón.
        public sealed class Hit
        {
            private readonly string _what;
            private readonly float _velocity;

            internal Hit(string text)
            {
                var parts = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 4) throw new InvalidDataException($"al golpe \"{text}\" le falta algo: va como \"b 0 4 0.8\"");
                _what = parts[0];
                IsDrum = Kit.ContainsKey(_what);
                if (!IsDrum && !ChordHits.Split(' ').Contains(_what) && !(_what.Length == 1 && _what[0] >= '1' && _what[0] <= '9')) throw new InvalidDataException($"no existe el golpe \"{_what}\"");
                Start = Number(parts[1]);
                Length = Number(parts[2]);
                _velocity = Strength(parts[3]);
            }

            public float Start { get; }
            public float Length { get; }
            internal bool IsDrum { get; }

            /// Las notas del golpe con ese acorde, y cuánto se atrasa cada una (en un rasgueo).
            public IEnumerable<(int pitch, float delay, float velocity)> Pitches(string chord, MusicInstrument instrument)
            {
                if (IsDrum) return new[] { (Kit[_what], 0f, _velocity) };
                var (tones, bass) = MusicTheory.Chord(chord);
                var low = MusicTheory.AtOrAbove(bass, instrument.BassLow);
                switch (_what)
                {
                    case "b": return new[] { (low, 0f, _velocity) };
                    // La quinta del acorde, debajo o encima del bajo según quepa.
                    case "q": return new[] { (MusicTheory.AtOrAbove(tones[2], instrument.BassLow), 0f, _velocity) };
                    case "o": return new[] { (low + 12, 0f, _velocity) };
                    case "r": return Voicing(tones, instrument).Select((p, i) => (p, i * StrumDelay, _velocity));
                    case "s": return Voicing(tones, instrument).Reverse().Take(3).Select((p, i) => (p, i * StrumDelay, _velocity));
                    case "c": return Voicing(tones, instrument).Take(3).Select(p => (p, 0f, _velocity));
                    default:
                        // Un número: la nota n del acorde, de grave a aguda.
                        var voicing = Voicing(tones, instrument).ToArray();
                        return new[] { (voicing[Math.Min(voicing.Length, _what[0] - '0') - 1], 0f, _velocity) };
                }
            }

            // Las notas del acorde en el registro cómodo del instrumento, de grave a aguda.
            private static IEnumerable<int> Voicing(int[] tones, MusicInstrument instrument)
            {
                for (var pitch = instrument.ChordLow; pitch <= instrument.ChordHigh; pitch++)
                    if (tones.Contains(pitch % 12)) yield return pitch;
            }
        }
    }
}
