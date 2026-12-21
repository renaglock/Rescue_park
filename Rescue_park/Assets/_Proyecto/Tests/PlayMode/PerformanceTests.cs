using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Playtest;
using RescueRanch.View;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;

namespace RescueRanch.Tests
{
    /// RNF-01 y RNF-02: la escena de prueba con 100 animales y al menos 50 visitantes a la vez. Mide el tiempo por cuadro y
    /// cuántas veces se pide memoria nueva en cada cuadro (GC.Alloc), primero sin carga y después con ella. La tabla queda
    /// en Logs/rendimiento.txt. En PC se exige 60 fps; Android (30 fps) se mide en el teléfono.
    public class PerformanceTests
    {
        private const int Frames = 300;
        private const int Animals = 100;
        private const int Visitors = 50;

        [UnityTest]
        public IEnumerator HundredAnimalsAndFiftyVisitors_KeepSixtyFps()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/Prueba.unity");
            for (var i = 0; i < 30; i++) yield return null;
            var scene = Object.FindAnyObjectByType<TestSceneController>();
            var baseline = new Sample();
            yield return Measure(baseline);

            AddAnimals(Object.FindAnyObjectByType<AnimalView>(), scene);
            // A mediodía aparecen los que ya llegaron y siguen de visita. StartDay manda a la casa a los que había, así que no
            // se suman: se prueba con un día cada vez más lleno hasta tener 50 a la vez.
            scene.Session.Tick(scene.Clock.SecondsUntil(12f));
            for (var n = 300; scene.Crowd.Visitors.Count < Visitors && n <= 1500; n += 100)
            {
                scene.Crowd.StartDay(n, new System.Random(n));
                yield return null;
            }

            for (var i = 0; i < 30; i++) yield return null;
            Assert.GreaterOrEqual(Object.FindObjectsByType<AnimalView>(FindObjectsSortMode.None).Length, Animals);
            Assert.GreaterOrEqual(scene.Crowd.Visitors.Count, Visitors);
            var loaded = new Sample();
            yield return Measure(loaded);

            var text = $"Rendimiento: {Frames} cuadros en la escena de prueba (modo batch, este PC)\n\n"
                + "Carga | ms por cuadro (mediana) | ms (peor) | GC.Alloc por cuadro (mediana) | GC.Alloc (peor)\n"
                + baseline.Row("Sin carga") + loaded.Row($"{Animals} animales y {scene.Crowd.Visitors.Count} visitantes");
            File.WriteAllText(Path.Combine(Application.dataPath, "..", "Logs", "rendimiento.txt"), text);
            Debug.Log(text);
            Assert.Less(loaded.MedianMs, 1000f / 60f, "RNF-01: 60 fps en PC");
        }

        // Copias de Copito repartidas por el parque, cada una paseando en su casilla. Se copian sin los hijos que AnimalView
        // arma al despertar (cuerpo, sombra e ícono): si no, cada copia tendría dos cuerpos.
        private static void AddAnimals(AnimalView rabbit, TestSceneController scene)
        {
            rabbit.gameObject.SetActive(false);
            for (var i = 1; i < Animals; i++)
            {
                var copy = Object.Instantiate(rabbit.gameObject);
                for (var c = copy.transform.childCount - 1; c >= 0; c--) Object.Destroy(copy.transform.GetChild(c).gameObject);
                copy.SetActive(true);
                var x = 1f + i % 10 * (scene.Grid.OpenWidth - 2) / 10f;
                var y = 1f + i / 10 * (scene.Grid.OpenHeight - 2) / 10f;
                copy.GetComponent<AnimalView>().SetHome(new Rect(x, y, 1f, 1f));
            }

            rabbit.gameObject.SetActive(true);
        }

        private static IEnumerator Measure(Sample sample)
        {
            var gc = Recorder.Get("GC.Alloc");
            gc.FilterToCurrentThread();
            gc.enabled = true;
            // El primer cuadro todavía no tiene muestras del recorder.
            yield return null;
            for (var i = 0; i < Frames; i++)
            {
                yield return null;
                sample.Ms.Add(Time.unscaledDeltaTime * 1000f);
                sample.Allocs.Add(gc.sampleBlockCount);
            }

            gc.enabled = false;
        }

        private sealed class Sample
        {
            public readonly List<float> Ms = new List<float>();
            public readonly List<int> Allocs = new List<int>();

            public float MedianMs => Ms.OrderBy(v => v).ElementAt(Ms.Count / 2);

            public string Row(string label) =>
                $"{label} | {MedianMs:0.00} | {Ms.Max():0.00} | {Allocs.OrderBy(v => v).ElementAt(Allocs.Count / 2)} | {Allocs.Max()}\n";
        }
    }
}
