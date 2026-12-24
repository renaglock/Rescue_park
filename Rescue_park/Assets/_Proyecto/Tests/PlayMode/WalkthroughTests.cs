using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using RescueRanch.Game;
using RescueRanch.View;
using RescueRanch.UI;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace RescueRanch.Tests
{
    /// El corte completo como lo jugaría alguien, con una captura en cada paso (Logs/capturas/recorrido/): menú, partida
    /// nueva, caminar, dar de comer a Copito, la cama que se niega a las 10:00, las 20:00, dormir, el recuento, volver al
    /// menú y continuar.
    [Category("Capturas")]
    public class WalkthroughTests
    {
        private const string Task = "recorrido";
        private string _savePath;

        private sealed class AutoWalk : MonoBehaviour
        {
            public Vector3 Velocity;

            private void Update() => transform.position += Velocity * Time.deltaTime;
        }

        [SetUp]
        public void SetUp() => _savePath = Path.Combine(Application.temporaryCachePath, $"recorrido-{Guid.NewGuid():N}.json");

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = 0;
            if (GameRoot.Instance != null) Object.Destroy(GameRoot.Instance.gameObject);
            if (File.Exists(_savePath)) File.Delete(_savePath);
        }

        [UnityTest]
        public IEnumerator FullSlice_PlayedAndCaptured()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/Boot.unity");
            yield return GameFlowTests.WaitForScene(GameRoot.MenuScene);
            var root = GameRoot.Instance;
            root.SavePath = _savePath;
            // El menú se armó leyendo la partida del jugador: se vuelve a mostrar con la de la prueba (ninguna).
            Object.FindAnyObjectByType<MenuView>().Show(MenuModel.From(root.ReadSave(), false));
            yield return Captures.Take(Task, "01_menu");

            root.NewGame();
            yield return GameFlowTests.SkipPrologue();
            yield return GameFlowTests.RescueCopito();
            yield return Captures.Take(Task, "02_santuario");
            var scene = Object.FindAnyObjectByType<SanctuaryController>();

            // Caminar hacia el recinto de Copito, con cuadros fijos para que la animación y el polvo se vean como en el juego.
            Time.captureFramerate = 60;
            var player = Object.FindAnyObjectByType<PlayerMover>().gameObject;
            var walk = player.AddComponent<AutoWalk>();
            walk.Velocity = new Vector3(-3f, 1.5f, 0f);
            for (var i = 0; i < 20; i++) yield return null;
            yield return Captures.Take(Task, "03_caminar");
            Object.Destroy(walk);
            Time.captureFramerate = 0;

            scene.Session.Animals[0].food = 10f;
            Assert.AreEqual(CareKind.Food, scene.CareFor(scene.Session.Animals[0]), "Copito come");
            yield return new WaitForSeconds(0.3f);
            yield return Captures.Take(Task, "04_comer");

            scene.Session.Tick(scene.Session.Clock.SecondsUntil(10f));
            Assert.AreEqual(SleepResult.TooEarly, scene.Sleep(), "A las 10:00 la cama se niega");
            yield return null;
            yield return Captures.Take(Task, "05_cama_temprano");

            scene.Session.Tick(scene.Session.Clock.SecondsUntil(scene.Session.Content.Economy.sleepFromHour));
            yield return new WaitForSeconds(0.5f);
            yield return Captures.Take(Task, "06_noche");

            Assert.AreEqual(SleepResult.Slept, scene.Sleep());
            yield return new WaitForSeconds(SummaryView.EntrySeconds + 0.3f);
            yield return Captures.Take(Task, "07_recuento");
            Assert.IsNotNull(root.ReadSave(), "Dormir guardó");

            scene.Session.CloseSummary();
            scene.BackToMenu();
            yield return GameFlowTests.WaitForScene(GameRoot.MenuScene);
            yield return Captures.Take(Task, "08_menu_continuar");

            // Con una partida guardada, "Nueva partida" pide un segundo toque antes de borrarla.
            var menu = Object.FindAnyObjectByType<MenuView>();
            menu.PressNewGame();
            Assert.IsTrue(menu.IsConfirming, "El primer toque solo pide confirmar");
            Assert.AreEqual(GameRoot.MenuScene, UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, "Sigue en el menú");
            yield return Captures.Take(Task, "08_menu_confirmar");

            root.Continue();
            yield return GameFlowTests.WaitForScene(GameRoot.SanctuaryScene);
            yield return new WaitForSeconds(0.3f);
            yield return Captures.Take(Task, "09_continuar");
            Assert.AreEqual(2, Object.FindAnyObjectByType<SanctuaryController>().Session.Clock.Day, "Continúa en el día 2");
        }
    }
}
