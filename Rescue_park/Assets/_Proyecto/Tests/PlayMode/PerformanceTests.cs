using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Animals;
using RescueRanch.Game;
using RescueRanch.View;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;

namespace RescueRanch.Tests
{
    /// RNF-01 y RNF-02: la escena de prueba con 100 animales (en la partida y en pantalla) y al menos 50 visitantes a la vez.
    /// Mide el tiempo por cuadro y cuántas veces se pide memoria nueva en cada cuadro (GC.Alloc), primero sin carga y después
    /// con ella, y deja la tabla en Logs/rendimiento.txt. En PC se exige 60 fps; Android (30 fps) se mide en el teléfono.
    /// Es la única prueba que depende del reloj real (excepción a "pruebas deterministas"): vale en modo batch, y en el
    /// Editor suma lo que cuesta el propio Editor.
    [Category("Rendimiento")]
    public class PerformanceTests
    {
        private const int Frames = 300;
        private const int WarmupFrames = 30;
        private const int Animals = 100;
        private const int Visitors = 50;
        private const float Noon = 12f;
        // Visitantes del día con que se prueba para juntar 50 a la vez: a mediodía está de visita como 1 de cada 8.
        private const int FirstDayVisitors = 300;
        private const int MoreDayVisitors = 100;
        private const int MaxDayVisitors = 1500;

        [UnityTest]
        public IEnumerator Park_HundredAnimalsAndFiftyVisitors_KeepsSixtyFps()
        {
            // Sin VSync ni tope de cuadros: se mide el trabajo del cuadro, no la espera a la pantalla.
            var vSync = QualitySettings.vSyncCount;
            var targetFrameRate = Application.targetFrameRate;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            try
            {
                yield return CaptureTests.Load("Assets/_Proyecto/Escenas/PruebaDiaUno.unity");
                for (var i = 0; i < WarmupFrames; i++) yield return null;
                var scene = Object.FindAnyObjectByType<SanctuaryController>();
                // Es el día 1: si Rosa se pone a hablar, el reloj se detiene y no llegan más visitantes.
                scene.Gate.Muted = true;
                var baseline = new Sample();
                yield return Measure(baseline);

                AddAnimals(scene);
                AddAnimalViews(Object.FindAnyObjectByType<AnimalView>(), scene);
                // A mediodía aparecen los que ya llegaron y siguen de visita. StartDay manda a la casa a los que había, así que
                // no se suman: se prueba con un día cada vez más lleno hasta tener 50 a la vez.
                scene.Session.Tick(scene.Session.Clock.SecondsUntil(Noon));
                for (var n = FirstDayVisitors; scene.Session.Crowd.Visitors.Count < Visitors && n <= MaxDayVisitors; n += MoreDayVisitors)
                {
                    scene.Session.Crowd.StartDay(n, new System.Random(n));
                    yield return null;
                }

                for (var i = 0; i < WarmupFrames; i++) yield return null;
                Assert.AreEqual(Animals, scene.Session.Animals.Count);
                Assert.GreaterOrEqual(Object.FindObjectsByType<AnimalView>(FindObjectsSortMode.None).Length, Animals);
                Assert.GreaterOrEqual(scene.Session.Crowd.Visitors.Count, Visitors);
                var loaded = new Sample();
                yield return Measure(loaded);

                var text = $"Rendimiento: {Frames} cuadros en la escena de prueba, sin VSync\n\n"
                    + "Carga | ms por cuadro (mediana) | ms (peor) | GC.Alloc por cuadro (mediana) | GC.Alloc (peor)\n"
                    + baseline.Row("Sin carga") + loaded.Row($"{Animals} animales y {scene.Session.Crowd.Visitors.Count} visitantes");
                File.WriteAllText(Path.Combine(Application.dataPath, "..", "Logs", "rendimiento.txt"), text);
                Debug.Log(text);
                Assert.Less(loaded.MedianMs, 1000f / 60f, "RNF-01: 60 fps en PC");
            }
            finally
            {
                QualitySettings.vSyncCount = vSync;
                Application.targetFrameRate = targetFrameRate;
            }
        }

        // shortcut: la partida no tiene cómo sumar animales sin rescatarlos, así que la prueba los agrega a su lista interna;
        // cambia si llega una forma de hacerlo (o una partida guardada con 100 animales).
        private static void AddAnimals(SanctuaryController scene)
        {
            var animals = (List<AnimalState>)scene.Session.Animals;
            var json = JsonUtility.ToJson(scene.Session.Animals[0]);
            while (animals.Count < Animals)
            {
                var copy = JsonUtility.FromJson<AnimalState>(json);
                copy.id = animals.Max(a => a.id) + 1;
                animals.Add(copy);
            }
        }

        // Copias de Copito repartidas por el parque, cada una paseando en un recinto de 2×2. Se copian sin los hijos que
        // AnimalView arma al despertar (cuerpo, sombra e ícono): se sueltan antes de borrarlos, que es diferido.
        private static void AddAnimalViews(AnimalView rabbit, SanctuaryController scene)
        {
            rabbit.gameObject.SetActive(false);
            for (var i = 1; i < Animals; i++)
            {
                var copy = Object.Instantiate(rabbit.gameObject);
                for (var c = copy.transform.childCount - 1; c >= 0; c--)
                {
                    var child = copy.transform.GetChild(c);
                    child.SetParent(null, false);
                    Object.Destroy(child.gameObject);
                }

                copy.SetActive(true);
                var x = 1f + i % 10 * (scene.Session.Grid.OpenWidth - 3) / 10f;
                var y = 1f + i / 10 * (scene.Session.Grid.OpenHeight - 3) / 10f;
                // Como en un recinto lleno: elige lugar mirando a sus vecinos y a los objetos.
                var home = new Rect(x, y, 3f, 3f);
                var others = Enumerable.Range(0, 5).Select(n => (home.min + new Vector2(n % 3 + 0.5f, n / 3 + 0.5f), Vector2.one)).ToList();
                var items = Enumerable.Range(0, 5).Select(n => Vector2Int.FloorToInt(home.min) + new Vector2Int(n % 3, 2 - n / 3)).ToList();
                copy.GetComponent<AnimalView>().SetHome(home.center, v => RestingSpots.Pick(home, v.Size, others, items, () => Random.value, v.Spot));
            }

            rabbit.gameObject.SetActive(true);
        }

        private static IEnumerator Measure(Sample sample)
        {
            var gc = Recorder.Get("GC.Alloc");
            Assert.IsTrue(gc.isValid, "El recorder de GC.Alloc no funciona aquí: la columna de memoria saldría en 0");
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
            // Con la capacidad reservada, la propia medición no pide memoria mientras mide.
            public readonly List<float> Ms = new List<float>(Frames);
            public readonly List<int> Allocs = new List<int>(Frames);

            public float MedianMs => Ms.OrderBy(v => v).ElementAt(Ms.Count / 2);

            public string Row(string label) =>
                $"{label} | {MedianMs:0.00} | {Ms.Max():0.00} | {Allocs.OrderBy(v => v).ElementAt(Allocs.Count / 2)} | {Allocs.Max()}\n";
        }
    }
}
