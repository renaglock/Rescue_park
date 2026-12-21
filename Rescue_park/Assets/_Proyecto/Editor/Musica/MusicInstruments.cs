using System.Collections.Generic;
using System.IO;

namespace RescueRanch.EditorTools
{
    /// Los instrumentos de docs/musica.md: su registro (para los controles), dónde pone el bajo y los acordes, y su programa
    /// General MIDI (para el MIDI y el SoundFont, que elige aparte el kit de la percusión).
    public static class MusicInstruments
    {
        private static readonly Dictionary<string, MusicInstrument> All = new Dictionary<string, MusicInstrument>
        {
            ["guitarra"] = new MusicInstrument { Low = 40, High = 84, BassLow = 40, ChordLow = 54, ChordHigh = 67, Program = 24 },
            ["onda_cuadrada"] = new MusicInstrument { Low = 55, High = 91, BassLow = 55, ChordLow = 60, ChordHigh = 76, Program = 80 },
            ["onda_triangular"] = new MusicInstrument { Low = 28, High = 64, BassLow = 33, ChordLow = 45, ChordHigh = 57, Program = 38, Mono = true },
            ["marimba"] = new MusicInstrument { Low = 48, High = 91, BassLow = 48, ChordLow = 62, ChordHigh = 79, Program = 12 },
            ["flauta"] = new MusicInstrument { Low = 60, High = 93, BassLow = 60, ChordLow = 67, ChordHigh = 83, Program = 73 },
            ["acordeon"] = new MusicInstrument { Low = 41, High = 88, BassLow = 43, ChordLow = 60, ChordHigh = 72, Program = 21 },
            ["caja_de_musica"] = new MusicInstrument { Low = 60, High = 100, BassLow = 60, ChordLow = 67, ChordHigh = 84, Program = 10 },
            ["campanitas"] = new MusicInstrument { Low = 60, High = 100, BassLow = 60, ChordLow = 72, ChordHigh = 88, Program = 9 },
            ["colchon"] = new MusicInstrument { Low = 45, High = 79, BassLow = 45, ChordLow = 55, ChordHigh = 69, Program = 89 },
            ["percusion"] = new MusicInstrument { Low = 35, High = 87, BassLow = 35, ChordLow = 35, ChordHigh = 35, Program = -1, Mono = true }
        };

        /// La melodía en cada estación, en el orden de Core.Season: flauta, onda cuadrada, acordeón y campanitas (musica.md).
        public static readonly IReadOnlyList<string> MelodyBySeason = new[] { "flauta", "onda_cuadrada", "acordeon", "campanitas" };

        /// El instrumento con ese nombre.
        public static MusicInstrument Get(string name) => All.TryGetValue(name, out var instrument) ? instrument : throw new InvalidDataException($"no existe el instrumento \"{name}\"");
    }
}
