using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using RescueRanch.EditorTools;
using UnityEngine;

namespace RescueRanch.Tests
{
    /// La ida y vuelta con LMMS (tanda del 21, tarea 8): los proyectos que se escriben, los que guarda el usuario y el OGG.
    public class LmmsTests
    {
        private const string SoundFont = "C:/Con espacio/GeneralUser-GS.sf2";
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Application.temporaryCachePath, "lmms ñandú");
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void TearDown() => Directory.Delete(_folder, true);

        private static Score Park() => MusicScores.LoadAll().First(s => s.Name == "parque_dia");

        private static XElement[] Tracks(XDocument project) => project.Descendants("track").ToArray();

        [Test]
        public void Write_GivesEachTakeItsTrackAndItsMixerChannel()
        {
            var score = Park();
            var project = LmmsProject.Write(score, take => take == "bajo" ? 0.5 : 1);
            var takes = MusicFiles.Takes(score);
            CollectionAssert.AreEqual(takes.Select(t => t.Name), Tracks(project).Select(t => (string)t.Attribute("name")));
            var channels = project.Descendants("fxchannel").ToDictionary(c => (string)c.Attribute("num"));
            foreach (var track in Tracks(project))
                Assert.AreEqual((string)track.Attribute("name"), (string)channels[(string)track.Element("instrumenttrack").Attribute("fxch")].Attribute("name"));
            Assert.AreEqual("0.5", (string)channels.Values.First(c => (string)c.Attribute("name") == "bajo").Attribute("volume"), "Con punto decimal, sin importar el idioma del PC");
            Assert.AreEqual(score.Tempo, (int)project.Root.Element("head").Attribute("bpm"));
        }

        // Con todo al centro, el acompañamiento tapa a la melodía (primera revisión del director musical).
        [Test]
        public void Write_PutsTheAccompanimentToTheSides()
        {
            var pans = Tracks(LmmsProject.Write(Park(), _ => 1)).ToDictionary(t => (string)t.Attribute("name"), t => (int)t.Element("instrumenttrack").Attribute("pan"));
            Assert.Less(pans["guitarra"], -10);
            Assert.Greater(pans["marimba"], 10);
            Assert.AreEqual((0, 0), (pans["bajo"], pans["percusion"]));
            Assert.That(pans["melodia_verano"], Is.InRange(-10, 10));
        }

        [Test]
        public void Write_KeepsEveryNoteWithItsPitchAndPlace()
        {
            var score = Park();
            var bass = score.Layers.First(l => l.Name == "bajo");
            var notes = Tracks(LmmsProject.Write(score, _ => 1)).First(t => (string)t.Attribute("name") == "bajo").Descendants("note").ToArray();
            Assert.AreEqual(bass.Notes.Count, notes.Length);
            for (var i = 0; i < notes.Length; i++)
            {
                Assert.AreEqual(bass.Notes[i].Pitch - 12, (int)notes[i].Attribute("key"), "LMMS cuenta una octava más abajo que MIDI");
                Assert.AreEqual(Math.Round(bass.Notes[i].Start * 12), (int)notes[i].Attribute("pos"));
            }
        }

        [Test]
        public void ForRendering_ShiftsOneBarUnmutesSeasonsAndFindsTheSoundFont()
        {
            var score = Park();
            var original = LmmsProject.Write(score, _ => 1);
            var before = original.ToString();
            var project = LmmsProject.ForRendering(original, SoundFont);
            Assert.AreEqual(before, original.ToString(), "El proyecto del usuario no se toca");
            var bar = score.Steps / score.Bars * 12;
            foreach (var track in Tracks(project))
            {
                var patterns = track.Elements("pattern").ToArray();
                Assert.AreEqual(bar, (int)patterns[0].Attribute("pos"));
                Assert.AreEqual((score.Bars + 1) * bar, (int)patterns[^1].Attribute("pos"), "El compás vacío va al final");
                Assert.AreEqual("0", (string)track.Attribute("muted"), "LMMS se salta las pistas en silencio");
            }

            Assert.IsTrue(project.Descendants("sf2player").All(p => (string)p.Attribute("src") == SoundFont));
        }

        // Los proyectos de LMMS no siempre guardan el largo de cada trozo: dura hasta su última nota.
        [Test]
        public void ForRendering_ClipWithoutLength_EndsAtItsLastNote()
        {
            var score = Park();
            var original = LmmsProject.Write(score, _ => 1);
            foreach (var pattern in original.Descendants("pattern")) pattern.Attribute("len").Remove();
            var bar = score.Steps / score.Bars * 12;
            Assert.AreEqual((score.Bars + 1) * bar, (int)Tracks(LmmsProject.ForRendering(original, SoundFont))[0].Elements("pattern").Last().Attribute("pos"));
        }

        [Test]
        public void ForRendering_ProjectWithoutTracks_DoesNotBreak()
        {
            var empty = XDocument.Parse("<lmms-project><head bpm='120' timesig_numerator='4' timesig_denominator='4'/><song/></lmms-project>");
            Assert.IsNotNull(LmmsProject.ForRendering(empty, SoundFont));
        }

        // El usuario cambió algo que el juego necesita igual a la partitura: el loop quedaría corrido o doblado sobre sí mismo.
        [Test]
        public void Mismatch_OtherTempoMeterOrLength_IsRejected()
        {
            var score = Park();
            Assert.IsNull(LmmsProject.Mismatch(LmmsProject.Write(score, _ => 1), score));

            var faster = LmmsProject.Write(score, _ => 1);
            faster.Root.Element("head").SetAttributeValue("bpm", score.Tempo + 12);
            Assert.That(LmmsProject.Mismatch(faster, score), Does.Contain("el tempo es"));

            var automated = LmmsProject.Write(score, _ => 1);
            automated.Root.Element("head").Attribute("timesig_numerator").Remove();
            automated.Root.Element("head").Add(new XElement("timesig_numerator", new XAttribute("value", 3), new XAttribute("id", 7)));
            Assert.That(LmmsProject.Mismatch(automated, score), Does.Contain("compás (arriba) es 3"), "LMMS guarda así lo que está automatizado");

            var longer = LmmsProject.Write(score, _ => 1);
            var pattern = Tracks(longer)[0].Element("pattern");
            var second = new XElement(pattern);
            second.SetAttributeValue("pos", (int)pattern.Attribute("len"));
            pattern.AddAfterSelf(second);
            Assert.That(LmmsProject.Mismatch(longer, score), Does.Contain($"compás {score.Bars * 2}"));

            Assert.That(LmmsProject.Mismatch(XDocument.Parse("<otra-cosa/>"), score), Does.Contain("no tiene tempo"));
        }

        [Test]
        public void IsSavedByUser_OnlyWhatLmmsWrote()
        {
            var project = LmmsProject.Write(Park(), _ => 1);
            Assert.IsFalse(LmmsProject.IsSavedByUser(project));
            project.Root.Element("song").Add(new XElement("controllers"));
            Assert.IsTrue(LmmsProject.IsSavedByUser(project));
        }

        [Test]
        public void HasTheNotesOf_AfterTheScoreChanges_IsFalse()
        {
            var project = LmmsProject.Write(Park(), _ => 0.4);
            Assert.IsTrue(LmmsProject.HasTheNotesOf(project, Park()), "El volumen no son las notas");
            project.Descendants("note").First().SetAttributeValue("key", 1);
            Assert.IsFalse(LmmsProject.HasTheNotesOf(project, Park()));
        }

        [Test]
        public void Job_ChangesItsPrintWithAnythingThatChangesTheSound()
        {
            var targets = ScriptableObject.CreateInstance<MusicTargets>();
            string Print(Score score, string soundFont = "a") => LmmsJob.Of(score, _folder, targets, soundFont).Print;
            var print = Print(MusicSynthTests.SmallScore());
            Assert.AreEqual(print, Print(MusicSynthTests.SmallScore()));
            Assert.AreNotEqual(print, Print(MusicSynthTests.SmallScore("no")), "loop");
            Assert.AreNotEqual(print, Print(MusicSynthTests.SmallScore(stems: "juntas")), "capas");
            Assert.AreNotEqual(print, Print(MusicSynthTests.SmallScore(), "b"), "SoundFont");
        }

        [Test]
        public void Job_UsesTheNewestProjectOfTheUserAndNamesTheRest()
        {
            var (old, recent) = (Path.Combine(_folder, "prueba.mmp"), Path.Combine(_folder, "prueba.mmpz"));
            var project = LmmsProject.Write(MusicSynthTests.SmallScore(), _ => 1);
            project.Save(old);
            Assert.IsTrue(LmmsJob.Of(MusicSynthTests.SmallScore(), _folder, ScriptableObject.CreateInstance<MusicTargets>(), "").IsOwn);
            SavePacked(project, recent);
            File.SetLastWriteTimeUtc(old, DateTime.UtcNow.AddHours(-1));
            File.WriteAllText(Path.Combine(_folder, "prueba-01.mmp"), "");
            Assert.AreEqual(recent, LmmsJob.NewestProject(_folder, "prueba"));
            var ignored = LmmsJob.Ignored(_folder, new[] { MusicSynthTests.SmallScore() }).ToArray();
            Assert.AreEqual(2, ignored.Length);
            Assert.That(ignored, Has.Some.Contains("prueba-01"));
            Assert.That(ignored, Has.Some.Contains("más nuevo"));
        }

        // LMMS deja copias .bak al guardar: ni ellas ni un archivo dañado detienen el render de las demás pistas.
        [Test]
        public void Forgotten_NamesOnlyTheProjectsWithUserChangesOrBroken()
        {
            var finals = Path.Combine(_folder, "final");
            Directory.CreateDirectory(finals);
            var own = LmmsProject.Write(MusicSynthTests.SmallScore(), _ => 1);
            LmmsProject.Write(MusicSynthTests.SmallScore(), _ => 1).Save(Path.Combine(_folder, "intacto.mmp"));
            own.Root.Element("song").Add(new XElement("controllers"));
            foreach (var name in new[] { "olvidado.mmp", "listo.mmp", "final/listo.mmp" }) own.Save(Path.Combine(_folder, name));
            File.WriteAllText(Path.Combine(_folder, "olvidado.mmpz.bak"), "no es XML");
            File.WriteAllText(Path.Combine(_folder, "roto.mmpz"), "no es un proyecto");
            var warnings = LmmsJob.Forgotten(_folder, finals).ToArray();
            Assert.AreEqual(2, warnings.Length, string.Join("\n", warnings));
            Assert.That(warnings, Has.Some.Contains("olvidado.mmp tiene cambios tuyos"));
            Assert.That(warnings, Has.Some.Match("No se puede leer .*roto.mmpz"));
            CollectionAssert.IsEmpty(LmmsJob.Forgotten(Path.Combine(_folder, "no existe"), finals));
        }

        [Test]
        public void ForRendering_KeepsASoundFontChosenByTheUser()
        {
            var original = LmmsProject.Write(Park(), _ => 1);
            var chosen = original.Descendants("sf2player").First();
            chosen.SetAttributeValue("src", "D:/Mis sonidos/piano.sf2");
            Assert.AreEqual("D:/Mis sonidos/piano.sf2", (string)LmmsProject.ForRendering(original, SoundFont).Descendants("sf2player").First().Attribute("src"));
        }

        [Test]
        public void Load_ReadsPlainAndCompressedProjects()
        {
            var project = LmmsProject.Write(Park(), _ => 1);
            var plain = Path.Combine(_folder, "pista.mmp");
            project.Save(plain);
            var packed = Path.Combine(_folder, "pista.mmpz");
            SavePacked(project, packed);
            Assert.AreEqual(Tracks(project).Length, Tracks(LmmsProject.Load(plain)).Length);
            Assert.AreEqual(LmmsProject.Load(plain).Root.ToString(), LmmsProject.Load(packed).Root.ToString());
        }

        [Test]
        public void FileOf_FindsTheTakeByItsWholeName()
        {
            File.WriteAllText(Path.Combine(_folder, "10_contramelodia.wav"), "");
            File.WriteAllText(Path.Combine(_folder, "2_melodia.wav"), "");
            Assert.AreEqual("2_melodia.wav", Path.GetFileName(LmmsRenderer.FileOf(_folder, "melodia")));
            Assert.IsNull(LmmsRenderer.FileOf(_folder, "bajo"));
            CollectionAssert.AreEquivalent(new[] { "contramelodia", "melodia" }, LmmsRenderer.ExtraTracks(_folder, MusicSynthTests.SmallScore()), "Ninguna es una toma de la partitura");
        }

        // El .mmpz de LMMS es qCompress: el largo en 4 bytes, la cabecera de zlib y el XML comprimido.
        private static void SavePacked(XDocument project, string path)
        {
            using var file = File.Create(path);
            file.Write(new byte[] { 0, 0, 0, 0, 0x78, 0x9C }, 0, 6);
            using var deflate = new DeflateStream(file, CompressionMode.Compress);
            project.Save(deflate);
        }

        [Test]
        public void Ogg_KeepsTheExactLengthAndTheSound()
        {
            Assume.That(ToolPaths.LocalFile, Does.Exist, "Sin rutas locales en este PC");
            var exe = ToolPaths.Load().lmms;
            Assume.That(exe, Does.Exist, "Sin LMMS en este PC");
            var folder = Path.GetDirectoryName(exe);
            // Más largo que un bloque y con un resto: el largo tiene que quedar exacto igual.
            var tone = Enumerable.Range(0, 70001).Select(i => (float)(0.5 * Math.Sin(2 * Math.PI * 440 * i / 44100))).ToArray();
            var path = Path.Combine(_folder, "tono.ogg");
            Ogg.Write(path, new[] { tone, new float[tone.Length] }, 44100, 0.5, folder);
            var read = Ogg.Read(path, out var rate, folder);
            Assert.AreEqual((44100, 2, tone.Length), (rate, read.Length, read[0].Length));
            Assert.Less(Enumerable.Range(0, tone.Length).Max(i => Math.Abs(read[0][i] - tone[i])), 0.05f);
            Assert.Less(read[1].Max(Math.Abs), 0.01f, "El otro canal sigue en silencio");
        }
    }
}
