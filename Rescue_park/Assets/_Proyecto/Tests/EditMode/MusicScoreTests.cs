using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RescueRanch.EditorTools;

namespace RescueRanch.Tests
{
    /// Las partituras: el lector, los controles y la exportación a MIDI (docs/musica.md).
    public class MusicScoreTests
    {
        private const string Header = "titulo: Prueba\ntempo: 120\ncompas: 4/4\ntono: Re mayor\nloop: sí\nforma: A\ncapa guitarra: guitarra\ncapa melodia: flauta\ncapa contracanto: flauta\n";
        private const string Section = "[A]\nacordes: D | A7\nguitarra: @prueba\nmelodia: F#5:4 G5:4' A5:8 | E5:12 -:4\ncontracanto: D5:16 | C#5:16\n";
        private const string Patterns = "prueba 16: b 0 4 0.8 | r 8 4 0.5\nlargo 16: b 0 16 0.8\npisado 16: b 0 8 0.8 | b 4 12 0.8\npasado 16: b 14 4 0.8\ngolpes 16: bombo 0 4 0.8";

        /// Las 11 pistas de "Lista de pistas del MVP": tempo, compás, tono y loop en segundos.
        private static readonly object[] Tracks =
        {
            new object[] { "aguas_tibias", 88f, "3/4", "Re mayor", 60 }, new object[] { "parque_manana", 96f, "6/8", "Sol mayor", 90 },
            new object[] { "parque_dia", 104f, "4/4", "Re mayor", 120 }, new object[] { "parque_tarde", 92f, "3/4", "La mayor", 90 },
            new object[] { "parque_noche", 72f, "3/4", "Si menor", 90 }, new object[] { "bosque", 96f, "4/4", "Mi menor", 90 },
            new object[] { "selva", 100f, "4/4", "Re mayor", 90 }, new object[] { "rescate", 108f, "4/4", "La menor", 45 },
            new object[] { "rosa", 84f, "3/4", "Re mayor", 60 }, new object[] { "tito", 120f, "2/4", "Sol mayor", 30 },
            new object[] { "reserva_aurora", 92f, "3/4", "Re mayor", 120 }
        };

        private static List<Score> _all;

        private static List<Score> All => _all ??= MusicScores.LoadAll();

        [Test]
        public void Parse_NotesAndPattern_BecomeNotesInSteps()
        {
            var score = Parse(Section);
            var melody = score.Layers[1].Notes;
            Assert.AreEqual(32, score.Steps);
            Assert.AreEqual(4.0, score.Seconds, 1e-6);
            CollectionAssert.AreEqual(new[] { 78, 79, 81, 76 }, melody.Select(n => n.Pitch));
            CollectionAssert.AreEqual(new[] { 0f, 4f, 8f, 16f }, melody.Select(n => n.Start));
            Assert.Greater(melody[1].Velocity, melody[0].Velocity, "La nota con ' va acentuada");
            // El bajo del patrón es la fundamental más grave de la guitarra: Re3 y La2.
            var bass = score.Layers[0].Notes.Where(n => n.Start % 16 == 0).Select(n => n.Pitch);
            CollectionAssert.AreEqual(new[] { 50, 45 }, bass);
            Assert.IsEmpty(ScoreChecks.Problems(score));
        }

        [TestCase("melodia: F#5:4 G5:4 A5:8 | E5:12", "prueba, sección A, melodia, compás 2: suma 12 semicorcheas")]
        [TestCase("melodia: F#5:16", "prueba, sección A, melodia: tiene 1 compases y los acordes 2")]
        [TestCase("melodia: F#5 G5:12 | E5:16", "melodia, compás 1: a \"F#5\" le falta el largo")]
        [TestCase("melodia: H5:16 | E5:16", "melodia, compás 1: no entiendo la nota \"H5\"")]
        [TestCase("melodia: F#5:16 | E5:8,5", "melodia, compás 2: \"8,5\" no es un número")]
        [TestCase("melodia:", "melodia: tiene 0 compases")]
        [TestCase("melodia: @no_existe", "melodia: no existe el patrón")]
        [TestCase("melodia: @golpes", "melodia: el patrón golpes es de percusión")]
        [TestCase("melodía: F#5:16 | E5:16", "sección A: no hay ninguna capa que se llame \"melodía\"")]
        [TestCase("guitarra: -\nguitarra: -", "\"guitarra\" está dos veces en la sección")]
        [TestCase("guitarra", "línea 12: no entiendo \"guitarra\"")]
        [TestCase("[A]\nacordes: D", "la sección [A] está dos veces")]
        public void Parse_BadSection_SaysWhere(string line, string expected)
        {
            var error = Assert.Throws<InvalidDataException>(() => Parse("[A]\nacordes: D | A7\n" + line + "\n"));
            StringAssert.Contains(expected, error.Message);
            StringAssert.StartsWith("prueba", error.Message);
        }

        [TestCase("tempo: 120", "tempo: 88,5", "\"88,5\" no es un número")]
        [TestCase("tempo: 120\n", "", "falta \"tempo:\"")]
        [TestCase("titulo: Prueba\n", "", "falta \"titulo:\"")]
        [TestCase("compas: 4/4", "compas: 4", "el compás va como 3/4")]
        [TestCase("tono: Re mayor", "tono: Re", "no entiendo el tono \"Re\"")]
        [TestCase("loop: sí", "loop: si", "va \"sí\" o \"no\", no \"si\"")]
        [TestCase("forma: A", "forma: A B", "sección B: la forma la pide y no existe")]
        [TestCase("capa guitarra: guitarra", "capa guitarra: charango", "no existe el instrumento \"charango\"")]
        [TestCase("acordes: D | A7", "acordes: D | A9", "no entiendo el acorde \"A9\"")]
        [TestCase("acordes: D | A7\n", "", "le faltan los \"acordes:\"")]
        public void Parse_BadHeaderOrChords_SaysWhatIsMissing(string from, string to, string expected)
        {
            StringAssert.Contains(from, Header + Section);
            var error = Assert.Throws<InvalidDataException>(() => ScoreParser.Parse("prueba", (Header + Section).Replace(from, to), AccompanimentPattern.ParseAll(Patterns)));
            StringAssert.Contains(expected, error.Message);
        }

        [TestCase("vals 12 b 0 4 0.8", "va como")]
        [TestCase("vals 12: b 0 4 0,8", "no es un número")]
        [TestCase("vals 12: b 0 4 1.5", "la fuerza va de 0 a 1")]
        [TestCase("vals 12: z 0 4 0.8", "no existe el golpe \"z\"")]
        [TestCase("vals 12: b 0 4 0.8 | bombo 0 4 0.8", "mezcla percusión con notas")]
        [TestCase("vals 12: b 0 4 0.8\nvals 12: b 0 4 0.8", "está dos veces")]
        public void ParsePatterns_BadLine_SaysWhichPattern(string text, string expected)
        {
            var error = Assert.Throws<InvalidDataException>(() => AccompanimentPattern.ParseAll(text));
            StringAssert.Contains(expected, error.Message);
            StringAssert.StartsWith("patrones.txt, \"vals 12", error.Message);
        }

        // Un golpe que pasa de un acorde al otro se corta a la mitad del compás y se vuelve a tocar con el segundo.
        [Test]
        public void Parse_TwoChordsInABar_BothSound()
        {
            var score = Parse("[A]\nacordes: D A7 | D\nguitarra: @largo\nmelodia: F#5:8 E5:8 | D5:16\ncontracanto: -\n");
            var bass = score.Layers[0].Notes.Select(n => (n.Pitch, n.Start, n.Length));
            CollectionAssert.AreEqual(new[] { (50, 0f, 8f), (45, 8f, 8f), (50, 16f, 16f) }, bass);
        }

        [Test]
        public void Parse_SamePitchTwice_TheFirstEndsWhereTheSecondStarts()
        {
            var score = Parse("[A]\nacordes: D | D\nguitarra: @pisado\nmelodia: F#5:16 | D5:16\ncontracanto: -\n");
            CollectionAssert.AreEqual(new[] { (0f, 4f), (4f, 12f), (16f, 4f), (20f, 12f) }, score.Layers[0].Notes.Select(n => (n.Start, n.Length)));
        }

        [TestCase("B#4", 72)]
        [TestCase("Cb5", 71)]
        [TestCase("C4", 60)]
        [TestCase("Bb3", 58)]
        public void Pitch_Alterations_StayInTheirOctave(string name, int expected) => Assert.AreEqual(expected, MusicTheory.Pitch(name));

        [Test]
        public void Scale_FlatAndSharpKeys_AreUnderstood()
        {
            CollectionAssert.AreEqual(new[] { 10, 0, 2, 3, 5, 7, 9 }, MusicTheory.Scale("Sib mayor"));
            CollectionAssert.AreEqual(new[] { 6, 8, 9, 11, 1, 2, 4, 5 }, MusicTheory.Scale("Fa# menor"));
        }

        [TestCase("melodia: F5:16 | E5:16", "está fuera de Re mayor")]
        [TestCase("melodia: F#5:16 | F#3:16", "no la toca flauta")]
        [TestCase("melodia: E5:16 | E5:16", "choca con el contracanto")]
        [TestCase("melodia: D4:16 | A5:16", "abarca 19 semitonos")]
        [TestCase("melodia: D4:16 | F#5:16", "salta 16 semitonos sin respirar")]
        [TestCase("melodia: D5:8 A5:8 | D5:8 A5:8", "va por pasos chicos")]
        [TestCase("melodia: -", "no tiene ninguna nota")]
        [TestCase("melodia: F#5:16 | E5:16\nguitarra: @pasado", "se pasa del final")]
        public void Problems_BadScore_IsFound(string lines, string expected)
        {
            var guitar = lines.Contains("guitarra") ? "" : "guitarra: @prueba\n";
            var score = Parse($"[A]\nacordes: D | A7\n{guitar}{lines}\ncontracanto: D5:16 | C#5:16\n");
            Assert.That(ScoreChecks.Problems(score), Has.Some.Contains(expected));
        }

        [Test]
        public void Problems_ChromaticMarked_AndLastChordFarAway()
        {
            var marked = Parse("[A]\nacordes: D | A7\nguitarra: @prueba\nmelodia: F5!:16 | E5:16\ncontracanto: D5:16 | C#5:16\n");
            Assert.IsEmpty(ScoreChecks.Problems(marked));
            var far = Parse("[A]\nacordes: D | F#m\nguitarra: @prueba\nmelodia: F#5:16 | E5:16\ncontracanto: D5:16 | C#5:16\n");
            Assert.That(ScoreChecks.Problems(far), Has.Some.Contains("(F#m) no lleva al primero (D)"));
            var two = Parse("[A]\nacordes: D | Em7 A7\nguitarra: @prueba\nmelodia: F#5:16 | E5:16\ncontracanto: D5:16 | B4:8 C#5:8\n");
            Assert.IsEmpty(ScoreChecks.Problems(two), "Cuenta el último acorde del compás");
        }

        [Test]
        public void EveryScore_PassesTheChecks()
        {
            Assert.IsEmpty(All.SelectMany(s => ScoreChecks.Problems(s).Select(p => $"{s.Name}: {p}")));
        }

        [TestCaseSource(nameof(Tracks))]
        public void Track_FollowsTheMusicDocument(string name, float tempo, string meter, string key, int seconds)
        {
            var score = All.Single(s => s.Name == name);
            Assert.AreEqual((tempo, meter, key), (score.Tempo, $"{score.BeatsPerBar}/{score.BeatUnit}", score.Key));
            Assert.IsTrue(score.Loops);
            Assert.AreEqual(seconds, score.Seconds, 12.0, "Largo del loop");
            Assert.GreaterOrEqual(score.Layers.Count, 2);
        }

        // De docs/musica.md, "Capas por nivel del parque": la guitarra y la melodía desde el 1, y una capa más por nivel.
        [Test]
        public void ParkDay_AddsOneLayerPerLevel()
        {
            var layers = All.Single(s => s.Name == "parque_dia").Layers.Select(l => (l.Name, l.Level)).ToArray();
            CollectionAssert.AreEqual(new[] { ("guitarra", 1), ("melodia", 1), ("bajo", 2), ("marimba", 3), ("percusion", 4), ("contracanto", 5) }, layers);
            foreach (var name in new[] { "parque_manana", "parque_tarde", "parque_noche" })
                Assert.AreEqual(3, All.Single(s => s.Name == name).Layers.Count, $"{name}: las otras horas usan 3 capas");
            CollectionAssert.AreEquivalent(new[] { "parque_dia", "parque_manana", "parque_noche", "parque_tarde" }, All.Where(s => s.Stems).Select(s => s.Name));
        }

        // El tema completo suena solo en el final; el prólogo toca la primera mitad y se corta en Mi.
        [Test]
        public void AuroraTheme_IsCompleteOnlyInTheFinal()
        {
            var theme = new[] { 66, 67, 69, 71, 69, 66, 64, 62, 64, 66, 67, 69, 74, 71, 69, 67, 66, 64, 78, 76, 74, 73, 71, 71, 73, 74, 76, 66, 67, 69, 71, 69, 67, 64, 61, 62 };
            var with = All.Where(s => s.Layers.Any(l => Contains(l, theme))).Select(s => s.Name);
            CollectionAssert.AreEqual(new[] { "reserva_aurora" }, with);
            var prologue = All.Single(s => s.Name == "aurora_prologo");
            Assert.IsTrue(Contains(prologue.Layers[0], theme.Take(18).ToArray()));
            Assert.AreEqual(76, prologue.Layers[0].Notes.Last().Pitch, "Se corta en Mi, sin resolver");
        }

        [Test]
        public void JinglesAndMotifs_LastTwoToSixSeconds()
        {
            foreach (var score in All.Where(s => s.Name.StartsWith("jingle_") || s.Name.StartsWith("motivo_") || s.Name == "destello_al_reves"))
            {
                Assert.IsFalse(score.Loops, score.Name);
                Assert.That(score.Seconds, Is.InRange(2.0, 6.0), score.Name);
            }
        }

        [Test]
        public void Midi_HasOneNamedTrackPerLayerAndEveryNote()
        {
            foreach (var score in All)
            {
                var midi = MidiFile.Write(score);
                Assert.AreEqual(score.Layers.Count + 1, midi[11], score.Name);
                var tracks = MidiNotes(midi);
                Assert.AreEqual(score.Layers.Count + 1, tracks.Count, score.Name);
                Assert.AreEqual((score.Tempo, score.BeatsPerBar, score.BeatUnit), (UnityEngine.Mathf.Round(tracks[0].tempo), tracks[0].beats, tracks[0].unit), score.Name);
                for (var i = 0; i < score.Layers.Count; i++)
                {
                    Assert.AreEqual(score.Layers[i].Name, tracks[i + 1].name);
                    Assert.AreEqual(score.Steps * 120, tracks[i + 1].end, "Todas las pistas terminan juntas");
                    CollectionAssert.AreEquivalent(score.Layers[i].Notes.Select(n => (UnityEngine.Mathf.RoundToInt(n.Start * 120), UnityEngine.Mathf.RoundToInt(n.End * 120), n.Pitch)), tracks[i + 1].notes);
                }
            }
        }

        private static Score Parse(string sections) => ScoreParser.Parse("prueba", Header + sections, AccompanimentPattern.ParseAll(Patterns));

        private static bool Contains(ScoreLayer layer, int[] melody)
        {
            var pitches = layer.Notes.Select(n => n.Pitch % 12).ToArray();
            for (var i = 0; i + melody.Length <= pitches.Length; i++)
                if (melody.Select((p, j) => pitches[i + j] == p % 12).All(same => same)) return true;
            return false;
        }

        // Un lector mínimo, para no confiar en el mismo código que escribe.
        private sealed class MidiTrack
        {
            public string name;
            public float tempo;
            public int beats, unit, end;
            public readonly List<(int start, int end, int pitch)> notes = new List<(int, int, int)>();
        }

        private static List<MidiTrack> MidiNotes(byte[] midi)
        {
            var tracks = new List<MidiTrack>();
            for (var at = 14; at < midi.Length;)
            {
                var length = (midi[at + 4] << 24) | (midi[at + 5] << 16) | (midi[at + 6] << 8) | midi[at + 7];
                tracks.Add(ReadTrack(midi, at + 8, at + 8 + length));
                at += 8 + length;
            }

            return tracks;
        }

        private static MidiTrack ReadTrack(byte[] midi, int at, int end)
        {
            var track = new MidiTrack();
            var on = new Dictionary<int, int>();
            while (at < end)
            {
                var delta = 0;
                do delta = (delta << 7) | (midi[at] & 0x7F); while ((midi[at++] & 0x80) != 0);
                track.end += delta;
                var status = midi[at++];
                if (status == 0xFF)
                {
                    var type = midi[at++];
                    var size = midi[at++];
                    if (type == 3) track.name = System.Text.Encoding.UTF8.GetString(midi, at, size);
                    if (type == 0x51) track.tempo = 60000000f / ((midi[at] << 16) | (midi[at + 1] << 8) | midi[at + 2]);
                    if (type == 0x58) (track.beats, track.unit) = (midi[at], 1 << midi[at + 1]);
                    at += size;
                }
                else if ((status & 0xF0) == 0xC0) Assert.Less(midi[at++], 128);
                else
                {
                    var pitch = midi[at++];
                    Assert.Less(midi[at++], 128, "Un dato de MIDI llega hasta 127");
                    if ((status & 0xF0) == 0x90)
                    {
                        Assert.IsFalse(on.ContainsKey(pitch), $"La nota {pitch} se prende dos veces sin apagarse");
                        on[pitch] = track.end;
                    }
                    else
                    {
                        track.notes.Add((on[pitch], track.end, pitch));
                        on.Remove(pitch);
                    }
                }
            }

            Assert.IsEmpty(on, "Ninguna nota queda prendida");
            return track;
        }
    }
}
