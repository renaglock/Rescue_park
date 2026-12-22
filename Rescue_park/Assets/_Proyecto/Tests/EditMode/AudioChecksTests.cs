using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.EditorTools;
using UnityEngine;

namespace RescueRanch.Tests
{
    public class AudioChecksTests
    {
        private const int Rate = SynthVoices.Rate;

        private static float[] Tone(double hz, double amplitude, double seconds, double phase = 0) =>
            Enumerable.Range(0, (int)(seconds * Rate)).Select(i => (float)(amplitude * Math.Sin(2 * Math.PI * hz * i / Rate + phase))).ToArray();

        // La norma se calibra así: un tono de 997 Hz por los dos parlantes marca en LUFS lo mismo que su pico en dB.
        [TestCase(0.1, -20)]
        [TestCase(0.01, -40)]
        public void Integrated_CalibrationTone_MatchesTheStandard(double amplitude, double expected)
        {
            var tone = Tone(997, amplitude, 2);
            Assert.AreEqual(expected, Loudness.Integrated(new[] { tone, tone }, Rate), 0.1);
            Assert.AreEqual(expected, Loudness.Integrated(new[] { tone }, Rate), 0.1, "Un mono suena por los dos parlantes");
        }

        [Test]
        public void Integrated_SilentHalf_DoesNotCount()
        {
            var tone = Tone(997, 0.1, 2).Concat(new float[2 * Rate]).ToArray();
            Assert.AreEqual(-20, Loudness.Integrated(new[] { tone }, Rate), 0.6);
            Assert.AreEqual(Loudness.Silence, Loudness.Integrated(new[] { new float[Rate] }, Rate));
        }

        [Test]
        public void TruePeak_BetweenSamples_IsFound()
        {
            // A un cuarto de la frecuencia y con esta fase, las muestras nunca caen en el pico: marcan 0,71 y el real es 1.
            var tone = Tone(Rate / 4.0, 0.5, 0.5, Math.PI / 4);
            Assert.AreEqual(0.354, tone.Max(), 0.001);
            Assert.AreEqual(-6.02, Loudness.TruePeak(new[] { tone }), 0.2);
        }

        [Test]
        public void Check_GoodTrack_HasNoProblems()
        {
            var (build, targets) = Good();
            var report = AudioChecks.Check(build, Rate, targets);
            CollectionAssert.IsEmpty(report.Problems);
            Assert.Greater(report.NotesFound, 0.95);
        }

        [TestCase("callada", "LUFS y la meta es")]
        [TestCase("saturada", "guitarra: está saturado")]
        [TestCase("saturada", "el pico real es")]
        [TestCase("cortada", "guitarra: llega saturado")]
        [TestCase("muda", "percusion: no suena")]
        [TestCase("corrida", "guitarra: tiene corriente continua")]
        [TestCase("corta", "guitarra: mide")]
        [TestCase("otra", "guitarra: solo se encuentra el")]
        [TestCase("salto", "guitarra: la unión del loop salta")]
        [TestCase("tarde", "ms de silencio")]
        [TestCase("tapada", "la melodía queda")]
        [TestCase("tapada en invierno", "la melodía queda")]
        public void Check_BadTrack_SaysWhatIsWrong(string defect, string expected)
        {
            var (build, targets) = Good();
            var files = build.Files.ToList();
            var clipped = new List<string>();
            var guitar = files[0].Audio;
            switch (defect)
            {
                case "cortada": clipped.Add("guitarra"); break;
                case "muda": foreach (var c in files.First(f => f.Name == "percusion").Audio) Array.Clear(c, 0, c.Length); break;
                case "callada": foreach (var file in files) MusicMix.Scale(file.Audio, 0.5); break;
                case "saturada": MusicMix.Scale(guitar, 40); Clamp(guitar); break;
                case "corrida": foreach (var c in guitar) for (var i = 0; i < c.Length; i++) c[i] += 0.01f; break;
                case "corta": files[0] = new MusicFile(files[0].Name, files[0].Take, guitar.Select(c => c.Take(c.Length - 5).ToArray()).ToArray()); break;
                case "otra": foreach (var c in guitar) Array.Copy(Tone(466, 0.1, 4), c, c.Length); break;
                case "salto": foreach (var c in guitar) for (var i = c.Length - 2000; i < c.Length; i++) c[i] += (i - c.Length + 2000) / 2000f * 0.8f; break;
                case "tapada": MusicMix.Scale(files.First(f => f.Name == "melodia_verano").Audio, 0.4); break;
                case "tapada en invierno": MusicMix.Scale(files.First(f => f.Name == "melodia_invierno").Audio, 0.4); break;
                case "tarde": foreach (var file in files) foreach (var c in file.Audio) Array.Clear(c, 0, Rate / 50); break;
            }

            Assert.That(AudioChecks.Check(new MusicBuild(build.Score, files, files, build.Gains, clipped), Rate, targets).Problems, Has.Some.Contains(expected));
        }

        // Se compara solo mientras la melodía canta: en el silencio de la segunda mitad, el acompañamiento no cuenta.
        [Test]
        public void MelodyLift_ComparesOnlyWhileItSings()
        {
            var score = ScoreParser.Parse("dos", "titulo: Dos\ntempo: 120\ncompas: 4/4\ntono: Re mayor\nloop: no\nforma: A\ncapa melodia: flauta\ncapa fondo: colchon\n[A]\nacordes: D | D\nmelodia: D5:16 | -:16\nfondo: D4:16 | D4:16\n", new Dictionary<string, AccompanimentPattern>());
            var takes = MusicFiles.Takes(score);
            var quiet = Tone(997, 0.05, 2);
            MusicFile File(int take, float[] audio) => new MusicFile(takes[take].Name, takes[take], new[] { audio });
            var lift = AudioChecks.MelodyLift(new[] { File(0, Tone(997, 0.1, 2).Concat(new float[2 * Rate]).ToArray()), File(1, quiet.Concat(Tone(997, 0.9, 2)).ToArray()) }, Rate, score);
            Assert.AreEqual(6, lift.Value, 0.3);
            Assert.IsNull(AudioChecks.MelodyLift(new[] { File(0, quiet) }, Rate, score), "Sola no hay con qué compararla");
        }

        // En una pista que suena en un solo archivo también se revisa cada capa: antes, una callada pasaba con "notas 100 %".
        [Test]
        public void Check_SilentLayerInsideAMix_IsFound()
        {
            var score = MusicSynthTests.SmallScore(stems: "juntas");
            var targets = ScriptableObject.CreateInstance<MusicTargets>();
            var build = MusicFiles.Build(score, Rate, targets.LufsOf(score), take =>
            {
                var audio = MusicSynth.Render(score, take.Layer, take.Instrument);
                return take.Name == "guitarra" ? new[] { new float[audio[0].Length] } : audio;
            });
            Assert.That(AudioChecks.Check(build, Rate, targets).Problems, Has.Some.Contains("guitarra: no suena"));
            var alreadyMixed = AudioChecks.Check(MusicFiles.FromMix(score, Rate, targets.LufsOf(score), build.FullMix), Rate, targets);
            Assert.IsNull(alreadyMixed.NotesFound, "Lo que no se midió no puede decir 100 %");
        }

        [Test]
        public void IsClipped_FlatTop_IsFoundButALoudWaveIsNot()
        {
            var flat = Tone(440, 1.4, 0.1).Select(s => Mathf.Clamp(s, -1f, 1f)).ToArray();
            Assert.IsTrue(MusicMix.IsClipped(new[] { flat }));
            Assert.IsFalse(MusicMix.IsClipped(new[] { Tone(440, 1.4, 0.1) }), "El sintetizador puede pasarse de 1: después se baja");
        }

        // Una nota corta justo después de su vecina: la cola de la primera tapa el comienzo de la segunda, pero las dos suenan. Y si la
        // segunda no suena, la cola de la primera no puede pasar por ella.
        [TestCase(true, 1)]
        [TestCase(false, 0.5)]
        public void NotesFound_TailOfTheNeighbour_DoesNotHideNorFakeANote(bool second, double expected)
        {
            var score = ScoreParser.Parse("dos", "titulo: Dos\ntempo: 104\ncompas: 4/4\ntono: Re mayor\nloop: no\nforma: A\ncapa sola: flauta\n[A]\nacordes: D\nsola: F#5:2 G5:2 -:12\n", new Dictionary<string, AccompanimentPattern>());
            var audio = new float[4 * Rate];
            void Note(double hz, double from, double seconds)
            {
                for (var i = 0; i < seconds * Rate; i++) audio[(int)(from * Rate) + i] += (float)(0.2 * Math.Sin(2 * Math.PI * hz * i / Rate) * Math.Min(1, 6 * (1 - i / (seconds * Rate))));
            }

            Note(740, 0, 0.45);
            if (second) Note(784, 0.33, 0.25);
            Assert.AreEqual(expected, AudioChecks.NotesFound(new[] { audio }, Rate, score, score.Layers[0]));
        }

        // Una cola cortada en vez de plegada: el salto es más chico que un ataque de guitarra, pero ahí no hay ningún ataque.
        [Test]
        public void Seam_CutTail_IsFoundAndAFoldedOneIsNot()
        {
            var note = Tone(196, 0.2, 5).Select((s, i) => s * (float)Math.Exp(-i / (0.8 * Rate))).ToArray();
            var late = new float[8 * Rate];
            Array.Copy(note, 0, late, (int)(3.5 * Rate) + 57, 4 * Rate);
            Array.Copy(note, 0, late, Rate, Rate);
            Assert.Less(AudioChecks.Seam(MusicMix.Fit(new[] { late }, 4 * Rate, true, Rate)[0]), 1.2);
            Assert.Greater(AudioChecks.Seam(late.Take(4 * Rate).ToArray()), 2);
        }

        // La música se escucha horas: el golpe de cada efecto queda sobre su volumen medio (musica.md, "Formato y peso"). En sus
        // momentos más fuertes la música todavía puede ganarle a un efecto suave. Los pasos van bajos a propósito: suenan todo el rato.
        [Test]
        public void Effects_PeakAboveTheAverageOfTheMusic()
        {
            var music = MusicGenerator.Targets().MusicLufs;
            foreach (var name in SoundGenerator.Files.Where(f => f != "pasos"))
            {
                var effect = Wav.Decode(System.IO.File.ReadAllBytes($"{SoundGenerator.EffectsFolder}/{name}.wav"), out var rate);
                Assert.Greater(Loudness.Loudest(effect, rate), music, name);
            }
        }

        // Los demás formatos que puede exportar LMMS: 24 bits y coma flotante, con la cabecera normal o la extendida.
        [TestCase(24, 1, false)]
        [TestCase(24, 1, true)]
        [TestCase(32, 3, false)]
        [TestCase(32, 3, true)]
        public void Wav_OtherFormats_AreRead(int bits, int format, bool extensible)
        {
            using var stream = new System.IO.MemoryStream();
            using var writer = new System.IO.BinaryWriter(stream);
            void Text(string text) => writer.Write(System.Text.Encoding.ASCII.GetBytes(text));
            Text("RIFF");
            writer.Write(0);
            Text("WAVEfmt ");
            writer.Write(extensible ? 40 : 16);
            writer.Write((ushort)(extensible ? 0xFFFE : format));
            writer.Write((short)1);
            writer.Write(48000);
            writer.Write(48000 * bits / 8);
            writer.Write((short)(bits / 8));
            writer.Write((short)bits);
            if (extensible)
            {
                writer.Write((short)22);
                writer.Write((short)bits);
                writer.Write(4);
                writer.Write((ushort)format);
                writer.Write(new byte[14]);
            }

            Text("data");
            writer.Write(2 * bits / 8);
            foreach (var sample in new[] { 0.5f, -0.25f })
            {
                if (bits == 32) writer.Write(sample);
                else writer.Write(BitConverter.GetBytes((int)(sample * 8388608)), 0, 3);
            }

            writer.Flush();
            CollectionAssert.AreEqual(new[] { 0.5f, -0.25f }, Wav.Decode(stream.ToArray(), out var rate)[0]);
            Assert.AreEqual(48000, rate);
        }

        // Lo que se escribe tiene que leerse igual.
        [Test]
        public void Wav_RoundTrip_KeepsBothChannels()
        {
            var channels = new[] { new[] { 0f, 0.5f, -1f }, new[] { 1f, -0.25f, 0f } };
            var back = Wav.Decode(Wav.Encode(channels, 48000), out var rate);
            Assert.AreEqual(48000, rate);
            for (var c = 0; c < 2; c++)
                for (var i = 0; i < 3; i++) Assert.AreEqual(channels[c][i], back[c][i], 0.0001f);
        }

        [Test]
        public void Wav_NotAWav_IsAnError() => Assert.Throws<System.IO.InvalidDataException>(() => Wav.Decode(new byte[20], out _));

        [Test]
        public void Spectrogram_Tone_IsBrightestAtItsHeight()
        {
            var texture = new Texture2D(2, 2);
            texture.LoadImage(Spectrogram.Png(new[] { Tone(1000, 0.5, 1) }, Rate));
            var brightest = Enumerable.Range(0, 260).OrderByDescending(y => texture.GetPixel(700, y).grayscale).First();
            UnityEngine.Object.DestroyImmediate(texture);
            // De 40 Hz a 16 kHz en 260 filas: 1.000 Hz queda en la 140.
            Assert.AreEqual(140, brightest, 3);
        }

        private static (MusicBuild build, MusicTargets targets) Good()
        {
            var score = MusicSynthTests.SmallScore();
            var targets = ScriptableObject.CreateInstance<MusicTargets>();
            return (MusicFiles.Build(score, Rate, targets.LufsOf(score), take => MusicSynth.Render(score, take.Layer, take.Instrument)), targets);
        }

        private static void Clamp(float[][] channels)
        {
            foreach (var c in channels)
                for (var i = 0; i < c.Length; i++) c[i] = Mathf.Clamp(c[i], -1f, 1f);
        }
    }
}
