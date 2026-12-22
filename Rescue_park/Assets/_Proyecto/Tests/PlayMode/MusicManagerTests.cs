using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Audio;
using RescueRanch.Core;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace RescueRanch.Tests
{
    /// La música que reacciona al juego, con clips de prueba: compases de 1 segundo (4/4 a 240) y pistas de 8.
    public class MusicManagerTests
    {
        private const int Rate = 44100;
        private const int Seconds = 8;
        private readonly List<Object> _made = new List<Object>();
        private MusicManager _music;

        [SetUp]
        public void SetUp()
        {
            var library = Make<MusicLibrary>();
            library.Set(new[]
            {
                Track("aguas_tibias", true, Layer("mezcla", 1)),
                Track("parque_dia", true, Layer("guitarra", 1), Layer("melodia", 1, 4), Layer("bajo", 2), Layer("percusion", 4)),
                Track("parque_tarde", true, Layer("guitarra", 1), Layer("melodia", 1, 4)),
                Track("rescate", true, Layer("mezcla", 1)),
                Track("cuento", false, Short("cuento")),
                Track("jingle_dormir", false, Short("dormir")),
                Track("jingle_nivel", false, Short("nivel")),
                Track("motivo_bandida", false, Short("bandida"))
            });
            // Los tiempos del juego son largos para una prueba: el cruce y las capas van cuatro veces más rápido.
            (library.Settings.trackFade, library.Settings.levelFade, library.Settings.editFade) = (1f, 2f, 0.5f);
            // La escena de la prueba anterior sigue cargada, con su música: sonaría encima de lo que aquí se mide.
            foreach (var other in Object.FindObjectsByType<MusicManager>(FindObjectsSortMode.None)) other.gameObject.SetActive(false);
            var go = new GameObject("Música de prueba");
            _made.Add(go);
            if (Object.FindAnyObjectByType<AudioListener>() == null) go.AddComponent<AudioListener>();
            _music = go.AddComponent<MusicManager>();
            _music.Set(library, null);
            (_music.State.Place, _music.State.Hour) = (MusicPlace.Park, 12);
        }

        [TearDown]
        public void TearDown()
        {
            // Destroy espera al final del cuadro, y la prueba siguiente encontraría un AudioListener que está por irse.
            foreach (var thing in _made) Object.DestroyImmediate(thing);
            _made.Clear();
        }

        [UnityTest]
        public IEnumerator Refresh_ParkTrack_PlaysEveryLayerInSync()
        {
            yield return Play("parque_dia");
            Assert.AreEqual(1f, Volume("guitarra"), "La primera pista parte a todo volumen: con un fundido se pierden sus primeras notas");
            var closest = int.MaxValue;
            for (var i = 0; i < 20; i++)
            {
                yield return null;
                var positions = _music.Sources.Select(s => s.timeSamples).ToList();
                Assert.IsTrue(_music.Sources.All(s => s.isPlaying));
                // El hilo del audio puede avanzar entre una lectura y otra: cuenta el cuadro en que no alcanzó a hacerlo.
                closest = Mathf.Min(closest, positions.Max() - positions.Min());
            }

            Assert.AreEqual(0, closest, "Las capas se desfasaron");
        }

        [UnityTest]
        public IEnumerator Refresh_NewHour_ChangesAtTheEndOfTheBarAndCrosses()
        {
            yield return Play("parque_dia");
            var start = _music.StartTime.Value;
            yield return new WaitForSecondsRealtime(1.3f);
            _music.State.Hour = 18;
            _music.Refresh();
            yield return Until(() => _music.ComingStartTime != null, "se programe la tarde");
            var bars = (_music.ComingStartTime.Value - start) / _music.Playing.BarSeconds;
            Assert.AreEqual(Math.Round(bars), bars, 1e-6, "Parte justo al comienzo de un compás");
            Assert.AreEqual("parque_dia", _music.Playing.name, "Hasta el final del compás sigue la de antes");
            yield return Until(() => _music.Playing.name == "parque_tarde", "entre la tarde");
            Assert.AreEqual(4 + 2, _music.GetComponents<AudioSource>().Length - 1, "Durante el cruce suenan las dos");
            yield return Until(() => _music.GetComponents<AudioSource>().Length - 1 == 2, "se apague el día");
            Assert.AreEqual(1f, _music.Sources[0].volume, 0.01f);
        }

        [UnityTest]
        public IEnumerator Refresh_BackToTheSameTrack_CancelsTheChange()
        {
            yield return Play("parque_dia");
            _music.State.Rescue = true;
            _music.Refresh();
            Assert.AreEqual("rescate", _music.Coming.name);
            _music.State.Rescue = false;
            _music.Refresh();
            Assert.IsNull(_music.Coming);
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.AreEqual("parque_dia", _music.Playing.name);
            Assert.IsTrue(_music.Sources.All(s => s.isPlaying), "Cancelar no corta la que suena");
        }

        [UnityTest]
        public IEnumerator Refresh_ManyChangesBeforeTheBar_KeepsOnlyTheLast()
        {
            UseTheRealMusic();
            yield return Play("parque_dia");
            foreach (var (hour, rescue) in new[] { (18, false), (18, true), (12, false), (18, false) })
            {
                (_music.State.Hour, _music.State.Rescue) = (hour, rescue);
                _music.Refresh();
            }

            Assert.AreEqual("parque_tarde", _music.Coming.name);
            yield return null;
            Assert.AreEqual(_music.Playing.Layers.Count + _music.Coming.Layers.Count, _music.GetComponents<AudioSource>().Length - 1, "Lo que se pidió y no llegó a sonar no deja nada atrás");
            yield return Until(() => _music.Playing.name == "parque_tarde", "entre la última que se pidió");
            Assert.IsTrue(_music.Sources.All(s => s.isPlaying));
        }

        [UnityTest]
        public IEnumerator Silence_CutsTheMusicUntilSomethingElsePlays()
        {
            yield return Play("parque_dia");
            _music.State.Silent = true;
            _music.Refresh();
            Assert.IsNull(_music.Playing);
            yield return Until(() => _music.GetComponents<AudioSource>().Length == 1, "se apague la pista");
            (_music.State.Silent, _music.State.Scene) = (false, "cuento");
            _music.Refresh();
            yield return Until(() => _music.Playing != null, "empiece el cuento");
            Assert.AreEqual(1f, _music.Sources[0].volume, "Desde el silencio, parte a todo volumen");
            // Una pista que no se repite termina y queda en silencio.
            yield return Until(() => !_music.Sources[0].isPlaying, "termine el cuento");
            Assert.AreEqual("cuento", _music.Playing.name);
        }

        // Al conectar unos audífonos Unity puede reiniciar el audio, y todo lo que sonaba se corta.
        [UnityTest]
        public IEnumerator AudioReset_ThePlayingTrackStartsAgain()
        {
            UseTheRealMusic();
            yield return Play("parque_dia");
            AudioSettings.Reset(AudioSettings.GetConfiguration());
            yield return Until(() => _music.Playing != null && _music.Playing.name == "parque_dia" && _music.Sources.All(s => s.isPlaying), "vuelva la pista");
            Assert.AreEqual(_music.Playing.Layers.Count, _music.GetComponents<AudioSource>().Length - 1);
        }

        // La sala de música: al volver a elegir una que ya terminó, suena otra vez.
        [UnityTest]
        public IEnumerator Refresh_TrackThatEnded_PlaysAgain()
        {
            _music.State.Scene = "cuento";
            yield return Play("cuento");
            var first = _music.StartTime.Value;
            _music.Refresh();
            Assert.IsNull(_music.Coming, "Mientras suena no se repite");
            yield return Until(() => !_music.Sources[0].isPlaying, "termine el cuento");
            _music.Refresh();
            yield return Until(() => _music.StartTime.Value > first && _music.Sources[0].isPlaying, "suene otra vez");
        }

        // La capa que se acaba de ganar puede no estar en la pista de ahora: las demás no la esperan.
        [UnityTest]
        public IEnumerator Editing_WhileANewLayerWaits_StillFadesFast()
        {
            _music.Library.Settings.levelFade = 60f;
            (_music.State.Hour, _music.State.Level) = (18, 3);
            yield return Play("parque_tarde");
            _music.RaiseLevel(4);
            _music.State.Editing = true;
            yield return Until(() => Volume("melodia") <= 0f, "se apague la melodía");
        }

        [UnityTest]
        public IEnumerator Level_NewLayer_FadesInWithoutRestarting()
        {
            yield return Play("parque_dia");
            yield return Until(() => Volume("guitarra") > 0.99f, "suba la pista");
            Assert.AreEqual(0f, Volume("bajo"), "En el nivel 1 no hay bajo");
            _music.RaiseLevel(2);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(Volume("bajo"), Is.InRange(0.05f, 0.7f), "Entra de a poco");
            yield return Until(() => Volume("bajo") > 0.99f, "entre el bajo");
            Assert.AreEqual(0f, Volume("percusion"), "La percusión es del nivel 4");
        }

        // La percusión no está en la pista de la mañana ni en la de la tarde: la primera vez que suena, también entra de a poco.
        [UnityTest]
        public IEnumerator Level_LayerOfALaterTrack_FadesInWhenThatTrackPlays()
        {
            (_music.State.Hour, _music.State.Level) = (18, 3);
            yield return Play("parque_tarde");
            _music.RaiseLevel(4);
            yield return new WaitForSecondsRealtime(0.5f);
            _music.State.Hour = 12;
            _music.Refresh();
            yield return Until(() => _music.Playing.name == "parque_dia", "entre el día");
            yield return Until(() => Volume("guitarra") > 0.99f, "termine el cruce");
            Assert.That(Volume("percusion"), Is.InRange(0.1f, 0.9f), "El cruce dura la mitad que la entrada de la capa nueva");
            Assert.AreEqual(1f, Volume("bajo"), 0.01f, "Las que ya se conocían entran con la pista");
            yield return Until(() => Volume("percusion") > 0.99f, "entre la percusión");
        }

        [UnityTest]
        public IEnumerator Editing_SilencesMelodyAndPercussion_ThenTheyComeBack()
        {
            _music.State.Level = 5;
            yield return Play("parque_dia");
            yield return Until(() => Volume("melodia") > 0.99f, "suba la pista");
            _music.State.Editing = true;
            _music.Refresh();
            yield return Until(() => Volume("melodia") <= 0f && Volume("percusion") <= 0f, "se apaguen");
            Assert.AreEqual(1f, Volume("guitarra"), 0.01f);
            _music.State.Editing = false;
            _music.Refresh();
            yield return Until(() => Volume("melodia") > 0.99f, "vuelva la melodía");
        }

        [UnityTest]
        public IEnumerator Season_ChangesTheMelodyClip()
        {
            yield return Play("parque_dia");
            var spring = _music.Sources[1].clip;
            _music.State.Season = Season.Winter;
            _music.Refresh();
            yield return Until(() => _music.Coming == null, "cambie de instrumento");
            Assert.AreNotSame(spring, _music.Sources[1].clip);
            Assert.AreEqual("melodia_3", _music.Sources[1].clip.name);
        }

        [UnityTest]
        public IEnumerator Stinger_LowersTheMusicToHalf_ThenItComesBack()
        {
            yield return Play("parque_dia");
            yield return Until(() => Volume("guitarra") > 0.99f, "suba la pista");
            _music.PlayStinger("motivo_bandida");
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(0.5f, Volume("guitarra"), 0.01f);
            yield return Until(() => Volume("guitarra") > 0.99f, "vuelva la música");
        }

        [UnityTest]
        public IEnumerator Jingles_WaitTheirTurnWhileTheMusicStepsBack()
        {
            yield return Play("parque_dia");
            var jingle = _music.GetComponents<AudioSource>()[0];
            _music.PlayJingle("jingle_dormir");
            _music.PlayJingle("jingle_nivel");
            yield return Until(() => jingle.isPlaying && Volume("guitarra") < 0.16f, "suene el primero con la música abajo");
            Assert.AreEqual("dormir_0", jingle.clip.name);
            yield return Until(() => jingle.clip.name == "nivel_0", "le toque al segundo");
            Assert.IsTrue(_music.HasJingles);
            Assert.AreEqual(0.15f, Volume("guitarra"), 0.05f, "Entre uno y otro la música no vuelve");
            yield return Until(() => !_music.HasJingles && Volume("guitarra") > 0.99f, "vuelva la música");
        }

        [UnityTest]
        public IEnumerator StopJingles_ForgetsTheOnesWaiting()
        {
            yield return Play("parque_dia");
            _music.PlayJingle("jingle_dormir");
            _music.PlayJingle("jingle_nivel");
            yield return Until(() => Volume("guitarra") < 0.16f, "baje la música");
            _music.StopJingles();
            Assert.IsFalse(_music.HasJingles);
            yield return Until(() => Volume("guitarra") > 0.99f, "vuelva la música");
            Assert.IsFalse(_music.GetComponents<AudioSource>()[0].isPlaying);
        }

        [UnityTest]
        public IEnumerator Management_SoundsFarAway()
        {
            yield return Play("parque_dia");
            Assert.AreEqual(1f, Volume("guitarra"));
            _music.State.Management = true;
            yield return null;
            Assert.Greater(Volume("guitarra"), 0.65f, "Baja de a poco, no de golpe");
            yield return Until(() => Mathf.Abs(Volume("guitarra") - 0.6f) < 0.01f, "baje la música");
        }

        [Test]
        public void MissingJingle_IsToldInTheConsole()
        {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("No está la pista jingle_inventado"));
            _music.PlayJingle("jingle_inventado");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("No está la pista motivo_inventado"));
            _music.PlayStinger("motivo_inventado");
            Assert.IsFalse(_music.HasJingles);
        }

        // Lo que supone MusicMix.ForUnity: al centro, un clip mono suena 3 dB más bajo que uno estéreo con lo mismo en los dos lados.
        [UnityTest]
        public IEnumerator MonoClip_AtTheCentre_SoundsThreeDecibelsLower()
        {
            var tone = Enumerable.Range(0, Rate * Seconds).Select(i => 0.3f * Mathf.Sin(i * 0.06f)).ToArray();
            var levels = new float[2];
            for (var channels = 2; channels >= 1; channels--)
            {
                var clip = AudioClip.Create($"tono_{channels}", tone.Length, channels, Rate, false);
                clip.SetData(channels == 1 ? tone : tone.SelectMany(s => new[] { s, s }).ToArray(), 0);
                _made.Add(clip);
                var source = _music.gameObject.AddComponent<AudioSource>();
                source.clip = clip;
                source.Play();
                // El más fuerte de varios cuadros: los primeros todavía no llegan a la salida.
                for (var start = Time.realtimeSinceStartup; Time.realtimeSinceStartup - start < 2f; levels[channels - 1] = Mathf.Max(levels[channels - 1], Level())) yield return null;
                source.Stop();
                yield return new WaitForSecondsRealtime(0.5f);
            }

            Assume.That(levels[1], Is.GreaterThan(0.1f), "Este PC no tiene salida de audio");
            Assert.AreEqual(Mathf.Sqrt(0.5f), levels[0] / levels[1], 0.02f);
        }

        private static float Level()
        {
            var samples = new float[4096];
            AudioListener.GetOutputData(samples, 0);
            return Mathf.Sqrt(samples.Average(s => s * s));
        }

        [UnityTest]
        public IEnumerator Refresh_MissingTrack_KeepsWhatPlays()
        {
            yield return Play("parque_dia");
            _music.State.Scene = "no_existe";
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("No está la pista no_existe"));
            _music.Refresh();
            Assert.IsNull(_music.Coming);
            Assert.AreEqual("parque_dia", _music.Playing.name);
        }

        // Un clip hecho con AudioClip.Create no revive después de soltarlo; los del juego se vuelven a leer del disco.
        private void UseTheRealMusic() => _music.Set(UnityEditor.AssetDatabase.LoadAssetAtPath<MusicLibrary>("Assets/_Proyecto/Datos/Musica.asset"), null);

        private float Volume(string layer) => _music.Sources[_music.Playing.Layers.ToList().FindIndex(l => l.Name == layer)].volume;

        private IEnumerator Play(string track)
        {
            _music.Refresh();
            yield return Until(() => _music.Playing != null && _music.Playing.name == track, $"suene {track}");
        }

        private static IEnumerator Until(Func<bool> done, string what)
        {
            for (var start = Time.realtimeSinceStartup; !done();)
            {
                if (Time.realtimeSinceStartup - start > 10f) Assert.Fail($"Se esperaba que {what}");
                yield return null;
            }
        }

        private T Make<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _made.Add(asset);
            return asset;
        }

        private MusicTrack Track(string name, bool loops, params MusicLayer[] layers)
        {
            var track = Make<MusicTrack>();
            track.name = name;
            track.Set(name, 240, 4, 4, loops, layers);
            return track;
        }

        private MusicLayer Layer(string name, int level, int seasons = 1) =>
            new MusicLayer(name, level, Enumerable.Range(0, seasons).Select(i => Clip($"{name}_{i}", Seconds)).ToArray());

        // Un jingle o una escena de un segundo y medio.
        private MusicLayer Short(string name) => new MusicLayer("mezcla", 1, new[] { Clip(name + "_0", 1.5f) });

        private AudioClip Clip(string name, float seconds)
        {
            var clip = AudioClip.Create(name, (int)(Rate * seconds), 1, Rate, false);
            clip.SetData(Enumerable.Range(0, (int)(Rate * seconds)).Select(i => 0.05f * Mathf.Sin(i * 0.06f)).ToArray(), 0);
            _made.Add(clip);
            return clip;
        }
    }
}
