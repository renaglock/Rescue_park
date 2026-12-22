using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RescueRanch.EditorTools;
using UnityEngine;

namespace RescueRanch.Tests
{
    public class MusicSynthTests
    {
        private const int Rate = SynthVoices.Rate;

        private static readonly string[] Instruments =
        {
            "guitarra", "onda_cuadrada", "onda_triangular", "marimba", "flauta", "acordeon", "caja_de_musica", "campanitas", "colchon"
        };

        // Una partitura chica de parque: dos compases, con la melodía por estación.
        internal static Score SmallScore(string loop = "sí", string stems = "separadas")
        {
            var text = $"titulo: Prueba\ntempo: 120\ncompas: 4/4\ntono: Re mayor\nloop: {loop}\ncapas: {stems}\nforma: A\ncapa guitarra: guitarra\ncapa melodia: onda_cuadrada estaciones\n"
                + "capa bajo: onda_triangular nivel 2 volumen 0.8\ncapa percusion: percusion nivel 4 volumen 0.5\n[A]\nacordes: D | A7\nguitarra: @prueba\nmelodia: F#5:8 G5:8 | E5:16\nbajo: @bajo\npercusion: @golpes\n";
            return ScoreParser.Parse("prueba", text, AccompanimentPattern.ParseAll("prueba 16: b 0 4 0.8 | r 8 4 0.5\nbajo 16: b 0 16 0.8\ngolpes 16: bombo 0 4 0.8 | semilla 8 2 0.4"));
        }

        [TestCaseSource(nameof(Instruments))]
        public void Play_EveryInstrument_SoundsAtItsPitchAndEnds(string instrument)
        {
            var range = MusicInstruments.Get(instrument);
            foreach (var pitch in new[] { range.Low, (range.Low + range.High) / 2, range.High })
            {
                var note = SynthVoices.Play(instrument, pitch, 0.5, 0.8);
                Assert.IsFalse(note.Any(s => float.IsNaN(s) || Math.Abs(s) > 1f), $"{pitch}: se pasa de 1");
                Assert.Less(Math.Abs(note.Average()), 0.002f, $"{pitch}: corriente continua");
                Assert.Less(note.Skip(note.Length - 40).Max(s => Math.Abs(s)), 0.01f, $"{pitch}: se corta con un clic");
                var score = ScoreParser.Parse("nota", $"titulo: Nota\ntempo: 120\ncompas: 4/4\ntono: Re mayor\nloop: no\nforma: A\ncapa sola: {instrument}\n[A]\nacordes: D\nsola: -:16\n", new Dictionary<string, AccompanimentPattern>());
                score.Layers[0].Notes.Add(new ScoreNote(pitch, 0, 4, 0.8f, false));
                Assert.AreEqual(1, AudioChecks.NotesFound(MusicSynth.Render(score, score.Layers[0], instrument), Rate, score, score.Layers[0]), $"No suena la nota {pitch}");
            }
        }

        [Test]
        public void Render_Twice_GivesTheSameSound()
        {
            var score = SmallScore();
            foreach (var layer in score.Layers)
                CollectionAssert.AreEqual(MusicSynth.Render(score, layer, layer.Instrument)[0], MusicSynth.Render(score, layer, layer.Instrument)[0], layer.Name);
        }

        [Test]
        public void Build_ParkTrack_GivesOneFilePerLayerAndSeason()
        {
            var score = SmallScore();
            var files = Build(score);
            CollectionAssert.AreEqual(new[] { "guitarra", "melodia_primavera", "melodia_verano", "melodia_otono", "melodia_invierno", "bajo", "percusion" }, files.Select(f => f.Name));
            // Dos compases a 120 son 4 segundos; el loop se redondea a bloques de 1.024 muestras.
            Assert.AreEqual((172 * 1024, 4 * Rate), (score.Samples(Rate), SmallScore("no").Samples(Rate)));
            Assert.IsTrue(files.All(f => f.Audio.All(c => c.Length == score.Samples(Rate))));
            // Bajo y percusión en mono (musica.md, "Formato y peso").
            CollectionAssert.AreEqual(new[] { 2, 2, 2, 2, 2, 1, 1 }, files.Select(f => f.Audio.Length));
        }

        // A la altura de los acordes, las campanitas del invierno no se oían (primera revisión del director musical).
        [Test]
        public void Takes_WinterMelody_IsAnOctaveHigher()
        {
            var melodies = MusicFiles.Takes(SmallScore()).Where(t => t.Name.StartsWith("melodia", StringComparison.Ordinal)).ToDictionary(t => t.Name, t => t.Layer.Notes);
            CollectionAssert.AreEqual(melodies["melodia_otono"].Select(n => (n.Pitch + 12, n.Start, n.Length)), melodies["melodia_invierno"].Select(n => (n.Pitch, n.Start, n.Length)));
            CollectionAssert.AreEqual(melodies["melodia_otono"], melodies["melodia_primavera"]);
        }

        [Test]
        public void Build_MelodyOfEachSeason_IsEquallyLoud()
        {
            var melodies = Build(SmallScore()).Where(f => f.Name.StartsWith("melodia", StringComparison.Ordinal)).Select(f => Loudness.Integrated(f.Audio, Rate)).ToList();
            Assert.Less(melodies.Max() - melodies.Min(), 0.2);
        }

        [Test]
        public void Build_OtherTracks_GiveASingleMix()
        {
            var score = SmallScore(stems: "juntas");
            var file = Build(score).Single();
            Assert.AreEqual((MusicFiles.MixName, 2, score.Samples(Rate)), (file.Name, file.Audio.Length, file.Audio[0].Length));
        }

        [Test]
        public void Build_WithoutBalance_KeepsTheMixItReceives()
        {
            var score = SmallScore();
            var build = MusicFiles.Build(score, Rate, -20, take => MusicSynth.Render(score, take.Layer, take.Instrument), false);
            Assert.AreEqual(1, build.Gains.Values.Distinct().Count(), "Todas las capas suben o bajan lo mismo");
            Assert.AreEqual(-20, Loudness.Integrated(build.FullMix, Rate), 0.1);
        }

        [Test]
        public void Fit_Loop_FoldsTheTailOverTheStart()
        {
            var raw = new float[Rate + Rate / 2];
            raw[Rate + 100] = 1f;
            var loop = MusicMix.Fit(new[] { raw }, Rate, true, Rate)[0];
            Assert.AreEqual(Rate, loop.Length);
            Assert.AreEqual(100, Array.FindIndex(loop, s => s > 0.5f));
        }

        // La Web corta el loop en milisegundos enteros: el último milisegundo va en silencio, y el resto queda igual.
        [Test]
        public void Fit_Loop_EndsInASilentMillisecond()
        {
            var tone = Enumerable.Range(0, Rate).Select(i => (float)Math.Sin(i * 0.05)).ToArray();
            var loop = MusicMix.Fit(new[] { tone }, Rate, true, Rate)[0];
            Assert.IsTrue(loop.Skip(Rate - 44).All(s => s == 0f));
            Assert.Greater(loop.Skip(Rate - 400).Take(200).Max(), 0.95f);
            Assert.Greater(loop.Skip(100).Take(200).Max(), 0.95f);
        }

        // Unity baja 3 dB un clip mono al centrarlo (medido en MusicManagerTests): sin compensarlo, el bajo y la percusión se pierden.
        [Test]
        public void ForUnity_OnlyMonoGoesUp()
        {
            Assert.AreEqual(0.5f * Mathf.Sqrt(2f), MusicMix.ForUnity(new[] { new[] { 0.5f } })[0][0], 1e-6f);
            var stereo = new[] { new[] { 0.5f }, new[] { 0.5f } };
            Assert.AreSame(stereo, MusicMix.ForUnity(stereo));
        }

        [Test]
        public void Fit_Jingle_KeepsAFadedTailAndStartsRightAway()
        {
            var raw = Enumerable.Range(0, 4 * Rate).Select(i => i < 1000 ? 0f : (float)Math.Sin(i * 0.05)).ToArray();
            var jingle = MusicMix.Fit(new[] { raw }, Rate, false, Rate);
            Assert.AreEqual(Rate + (int)(Rate * MusicMix.JingleTailSeconds), jingle[0].Length);
            Assert.Less(jingle[0].Skip(jingle[0].Length - 20).Max(s => Math.Abs(s)), 0.01f);
            MusicMix.TrimStart(jingle);
            Assert.AreEqual(0, MusicMix.StartOf(jingle));
        }

        // LMMS siempre exporta en estéreo (revisión de las tareas 7 a 9): el bajo y la percusión se pasan a mono al armar la pista.
        [Test]
        public void Build_StereoBass_BecomesMono()
        {
            var score = SmallScore();
            var files = MusicFiles.Build(score, Rate, -20, take =>
            {
                var audio = MusicSynth.Render(score, take.Layer, take.Instrument);
                return audio.Length == 2 ? audio : new[] { audio[0], audio[0] };
            }).Files;
            CollectionAssert.AreEqual(new[] { 2, 2, 2, 2, 2, 1, 1 }, files.Select(f => f.Audio.Length));
        }

        [Test]
        public void FromMix_KeepsTheMixAndSetsItsLengthAndVolume()
        {
            var score = SmallScore(stems: "juntas");
            var whole = MusicFiles.Build(score, Rate, -20, take => MusicSynth.Render(score, take.Layer, take.Instrument)).FullMix;
            var build = MusicFiles.FromMix(score, Rate, -18, whole);
            Assert.AreEqual((MusicFiles.MixName, score.Samples(Rate)), (build.Files.Single().Name, build.FullMix[0].Length));
            Assert.AreEqual(-18, Loudness.Integrated(build.FullMix, Rate), 0.1);
            CollectionAssert.IsEmpty(build.Takes, "Sin tomas no hay notas que revisar");
        }

        [Test]
        public void FindFolder_HalfWrittenTrack_IsNotUsed()
        {
            var score = SmallScore();
            var folder = Path.Combine(Application.temporaryCachePath, "pistas");
            var (good, bad) = (Path.Combine(folder, "buena"), Path.Combine(folder, "a_medias"));
            Directory.CreateDirectory(good);
            Directory.CreateDirectory(bad);
            try
            {
                foreach (var name in MusicFiles.Names(score)) File.WriteAllText(Path.Combine(good, name + ".wav"), "");
                foreach (var name in MusicFiles.Names(score).Skip(1)) File.WriteAllText(Path.Combine(bad, name + ".ogg"), "");
                Assert.AreEqual(good, MusicFiles.FindFolder(score, bad, good));
                Assert.IsNull(MusicFiles.FindFolder(score, bad, Path.Combine(folder, "no_existe")));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        // Si un archivo falla a mitad de camino, lo que había sigue entero.
        [Test]
        public void Save_ThatFails_KeepsThePreviousVersion()
        {
            var folder = Path.Combine(Application.temporaryCachePath, "guardado");
            Directory.CreateDirectory(folder);
            try
            {
                File.WriteAllText(Path.Combine(folder, "guitarra.wav"), "vieja");
                var files = Build(SmallScore());
                Assert.Throws<IOException>(() => MusicGenerator.Save(folder, files, (path, _) =>
                {
                    if (path.EndsWith("bajo", StringComparison.Ordinal)) throw new IOException("disco lleno");
                    File.WriteAllText(path + ".wav", "nueva");
                }));
                Assert.AreEqual("vieja", File.ReadAllText(Directory.GetFiles(folder).Single()));
                MusicGenerator.Save(folder, files, (path, _) => File.WriteAllText(path + ".wav", "nueva"));
                Assert.AreEqual(files.Count, Directory.GetFiles(folder).Length);
                Assert.AreEqual("nueva", File.ReadAllText(Path.Combine(folder, "guitarra.wav")));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        // Cada golpe que puede pedir un patrón suena en el sintetizador.
        [TestCase("bombo")]
        [TestCase("semilla")]
        [TestCase("madera")]
        [TestCase("madera2")]
        [TestCase("pandero")]
        [TestCase("triangulo")]
        [TestCase("cascabel")]
        public void Drums_EveryHitOfTheKit_Sounds(string hit)
        {
            var sound = SynthDrums.Play(AccompanimentPattern.Drum(hit), 0.8);
            Assert.Greater(sound.Max(s => Math.Abs(s)), 0.02f);
            Assert.IsFalse(sound.Any(s => float.IsNaN(s) || Math.Abs(s) > 1f));
        }

        private static IReadOnlyList<MusicFile> Build(Score score) => MusicFiles.Build(score, Rate, -20, take => MusicSynth.Render(score, take.Layer, take.Instrument)).Files;
    }
}
