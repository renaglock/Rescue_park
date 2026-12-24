using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RescueRanch.Game;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace RescueRanch.Tests
{
    /// El juego de punta a punta con las escenas de Build Settings: Boot abre el menú, partida nueva, dormir guarda, volver
    /// al menú y "Continuar" carga lo mismo.
    public class GameFlowTests
    {
        private string _savePath;

        [SetUp]
        public void SetUp() => _savePath = Path.Combine(Application.temporaryCachePath, $"prueba-{Guid.NewGuid():N}.json");

        [TearDown]
        public void TearDown()
        {
            if (GameRoot.Instance != null) Object.Destroy(GameRoot.Instance.gameObject);
            if (File.Exists(_savePath)) File.Delete(_savePath);
        }

        /// Espera a que termine el cambio de escena, con un límite para no colgar la corrida.
        public static IEnumerator WaitForScene(string scene)
        {
            // Por tiempo y no por cuadros: en modo batch los cuadros pasan sin esperar a la pantalla.
            for (var start = Time.realtimeSinceStartup; Time.realtimeSinceStartup - start < 30f;)
            {
                if (GameRoot.Instance != null && !GameRoot.Instance.IsLoading && SceneManager.GetActiveScene().name == scene) yield break;
                yield return null;
            }

            Assert.Fail($"No se llegó a la escena {scene}");
        }

        /// Salta el prólogo de una partida nueva y espera el Santuario.
        public static IEnumerator SkipPrologue()
        {
            yield return WaitForScene(GameRoot.PrologueScene);
            Object.FindAnyObjectByType<PrologueController>().Player.Skip();
            yield return WaitForScene(GameRoot.SanctuaryScene);
        }

        /// Deja a Copito en su recinto sin pasar por el bosque (eso lo juega ForestTests).
        public static IEnumerator RescueCopito()
        {
            yield return null;
            yield return ForestTests.SkipDialog();
            var rescues = GameRoot.Instance.Session.Rescues;
            rescues.Work(rescues.In(Animals.Zone.Forest).Single(s => s.mission == 1));
            Assert.IsTrue(rescues.House());
            yield return null;
        }

        [UnityTest]
        public IEnumerator NewGame_SleepSaves_ContinueLoadsTheSameDay()
        {
            yield return CaptureTests.Load("Assets/_Proyecto/Escenas/Boot.unity");
            yield return WaitForScene(GameRoot.MenuScene);
            var root = GameRoot.Instance;
            root.SavePath = _savePath;
            Assert.IsNull(root.ReadSave(), "Sin partida no hay Continuar");

            root.NewGame();
            yield return SkipPrologue();
            var scene = Object.FindAnyObjectByType<SanctuaryController>();
            yield return RescueCopito();
            Assert.AreSame(root.Session, scene.Session, "La escena usa la partida de GameRoot");
            Assert.AreEqual(SleepResult.TooEarly, scene.Sleep());
            scene.Session.Tick(scene.Session.Clock.SecondsUntil(scene.Session.Content.Economy.sleepFromHour));
            Assert.AreEqual(SleepResult.Slept, scene.Sleep());
            var day = scene.Session.Clock.Day;
            var coins = scene.Session.Wallet.Coins;
            var saved = root.ReadSave();
            Assert.IsNotNull(saved, "Dormir guarda");
            Assert.AreEqual(day, saved.day);

            scene.Session.CloseSummary();
            scene.BackToMenu();
            yield return WaitForScene(GameRoot.MenuScene);
            Assert.IsNull(root.Session);

            root.Continue();
            yield return WaitForScene(GameRoot.SanctuaryScene);
            scene = Object.FindAnyObjectByType<SanctuaryController>();
            Assert.AreEqual(day, scene.Session.Clock.Day);
            Assert.AreEqual(coins, scene.Session.Wallet.Coins);
            Assert.AreEqual("Copito", scene.Session.Animals[0].name);
        }
    }
}
